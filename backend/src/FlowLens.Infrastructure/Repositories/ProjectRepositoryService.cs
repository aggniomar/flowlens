using FlowLens.Application.Common;
using FlowLens.Application.Credentials;
using FlowLens.Application.Projects;
using FlowLens.Application.Providers;
using FlowLens.Application.Repositories;
using FlowLens.Application.Sync;
using FlowLens.Domain.Projects;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowLens.Infrastructure.Repositories;

/// <summary>
/// The repository of a project: detect a pasted link (2.2), then add it (2.3, EF-21 to EF-27). Every query is limited to
/// the current user's data by the global query filters.
/// </summary>
public sealed partial class ProjectRepositoryService(
    AppDbContext db,
    IRepositoryLinkDetector detector,
    IGitProviderFactory providers,
    ITokenProtector tokenProtector,
    ICurrentUser currentUser,
    ISyncJobScheduler scheduler,
    TimeProvider timeProvider,
    ILogger<ProjectRepositoryService> logger) : IProjectRepositoryService
{
    public async Task<Result<RepositoryDetectionResponse>> DetectAsync(
        Guid projectId,
        DetectRepositoryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        return await detector.DetectAsync(request.Url, cancellationToken);
    }

    public async Task<Result<AddRepositoryResponse>> AddAsync(
        Guid projectId,
        AddRepositoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (await db.Repositories.AnyAsync(r => r.ProjectId == projectId, cancellationToken))
        {
            return RepositoryErrors.ProjectHasRepository;
        }

        // 1. Same detection as step 2 of the wizard: normalised link, provider, public or not.
        var detection = await detector.DetectAsync(request.Url, cancellationToken);
        if (!detection.IsSuccess)
        {
            return detection.Error!;
        }

        var detected = detection.Value!;
        var providerType = Enum.Parse<GitProvider>(detected.Provider);
        var provider = providers.Find(providerType);
        if (provider is null)
        {
            return RepositoryErrors.ProviderNotSupportedYet;
        }

        var locator = new RepositoryLocator(providerType, detected.Host, detected.IsSelfHosted, detected.Path);

        try
        {
            // 2. Which token: a new one (checked, then saved encrypted), a saved one, or none for a public repository.
            var access = await ResolveTokenAsync(request, locator, provider, detected.TokenRequired, cancellationToken);
            if (!access.IsSuccess)
            {
                return access.Error!;
            }

            var (token, credential) = access.Value;

            // 3. The provider must show the repository with that token (EF-22).
            var remote = await provider.GetRepositoryAsync(locator, token, cancellationToken);
            if (remote is null)
            {
                return token is null ? RepositoryErrors.TokenRequired : RepositoryErrors.NotAccessible;
            }

            // 4. Not twice in the user's projects (EF-24). The provider id survives renames of the repository.
            if (await db.Repositories.AnyAsync(r => r.Host == locator.Host && r.ExternalId == remote.ExternalId, cancellationToken))
            {
                return RepositoryErrors.AlreadyAdded;
            }

            // 5. Save the repository and queue its first full analysis (EF-27).
            var now = timeProvider.GetUtcNow().UtcDateTime;
            var repository = new Repository
            {
                ProjectId = project.Id,
                CredentialId = credential?.Id,
                Provider = providerType,
                Host = locator.Host,
                IsSelfHosted = locator.IsSelfHosted,
                ExternalId = remote.ExternalId,
                FullPath = remote.FullPath,
                WebUrl = remote.WebUrl,
                DefaultBranch = remote.DefaultBranch,
                IsPrivate = remote.IsPrivate,
                SyncMode = SyncMode.Scheduled,
                CreatedAt = now,
            };
            var job = new SyncJob { Repository = repository, Trigger = SyncTrigger.Initial, CreatedAt = now };

            db.Repositories.Add(repository);
            db.SyncJobs.Add(job);
            project.Status = ProjectStatus.Analyzing;
            project.UpdatedAt = now;

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                return RepositoryErrors.ProjectHasRepository;
            }

            scheduler.Enqueue(job.Id);
            LogRepositoryAdded(logger, repository.Id, project.Id, locator.Provider, locator.Path);
            return new AddRepositoryResponse(repository.Id, job.Id);
        }
        catch (ProviderException exception)
        {
            return exception.Kind switch
            {
                ProviderErrorKind.Unauthorized => RepositoryErrors.InvalidToken,
                ProviderErrorKind.RateLimited => RepositoryErrors.ProviderRateLimited,
                _ => RepositoryErrors.ProviderUnreachable,
            };
        }
    }

    private async Task<Result<(string? Token, ProviderCredential? Credential)>> ResolveTokenAsync(
        AddRepositoryRequest request,
        RepositoryLocator locator,
        IGitProvider provider,
        bool tokenRequired,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Token))
        {
            var token = request.Token.Trim();
            ProviderIdentity identity;
            try
            {
                identity = await provider.ValidateTokenAsync(locator, token, cancellationToken);
            }
            catch (ProviderException exception) when (exception.Kind == ProviderErrorKind.Unauthorized)
            {
                return RepositoryErrors.InvalidToken;
            }

            // One saved token per host (EF-21): a new token for the same host replaces the old one.
            var credential = await db.ProviderCredentials.SingleOrDefaultAsync(c => c.Host == locator.Host, cancellationToken);
            var now = timeProvider.GetUtcNow().UtcDateTime;
            if (credential is null)
            {
                credential = new ProviderCredential
                {
                    UserId = currentUser.UserId ?? throw new InvalidOperationException("No authenticated user."),
                    Host = locator.Host,
                    CreatedAt = now,
                };
                db.ProviderCredentials.Add(credential);
            }

            credential.Provider = locator.Provider;
            credential.ExternalLogin = identity.Login;
            credential.EncryptedToken = tokenProtector.Protect(token);
            credential.Status = CredentialStatus.Active;
            credential.UpdatedAt = now;
            return (token, credential);
        }

        if (request.CredentialId is { } credentialId)
        {
            var saved = await db.ProviderCredentials.SingleOrDefaultAsync(c => c.Id == credentialId, cancellationToken);
            if (saved is null)
            {
                return CredentialErrors.NotFound;
            }

            if (saved.Host != locator.Host)
            {
                return RepositoryErrors.CredentialHostMismatch;
            }

            return (tokenProtector.Unprotect(saved.EncryptedToken), saved);
        }

        if (tokenRequired)
        {
            return RepositoryErrors.TokenRequired;
        }

        return ((string?)null, (ProviderCredential?)null);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Repository {RepositoryId} ({Provider} {Path}) added to project {ProjectId}")]
    private static partial void LogRepositoryAdded(ILogger logger, Guid repositoryId, Guid projectId, GitProvider provider, string path);
}
