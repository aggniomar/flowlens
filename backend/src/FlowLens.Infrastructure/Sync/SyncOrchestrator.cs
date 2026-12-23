using System.Text.Json;
using FlowLens.Application.Common;
using FlowLens.Application.Providers;
using FlowLens.Application.Sync;
using FlowLens.Domain.Activity;
using FlowLens.Domain.Projects;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowLens.Infrastructure.Sync;

/// <summary>
/// Runs one <see cref="SyncJob"/> (EF-34 to EF-36): collects every resource of the repository page by page from its
/// cursor, stores it idempotently (the unique keys make a second run update rows instead of duplicating them), and
/// keeps the job and the project states up to date.
/// Runs in the background, without a logged-in user: every query ignores the per-user filters on purpose.
/// </summary>
public sealed partial class SyncOrchestrator(
    AppDbContext db,
    IGitProviderFactory providers,
    ITokenProtector tokenProtector,
    ISyncJobScheduler scheduler,
    TimeProvider timeProvider,
    ILogger<SyncOrchestrator> logger) : ISyncOrchestrator
{
    /// <summary>Changes made during the previous run, just before its start, are read again.</summary>
    private static readonly TimeSpan _cursorOverlap = TimeSpan.FromMinutes(5);

    private const int BatchSize = 100;

    public async Task RunAsync(Guid syncJobId, CancellationToken cancellationToken = default)
    {
        var job = await db.SyncJobs.IgnoreQueryFilters()
            .Include(j => j.Repository).ThenInclude(r => r.Project)
            .SingleOrDefaultAsync(j => j.Id == syncJobId, cancellationToken);

        // Only a waiting job runs (or one stopped by a quota, when it resumes): a job queued twice, or already
        // finished, is left alone.
        if (job is null || !(job.Status == SyncJobStatus.Pending || (job.Status == SyncJobStatus.Partial && job.ResumeAt is not null)))
        {
            return;
        }

        var repository = job.Repository;
        var startedAt = Now();
        var progress = SyncResources.All.ToDictionary(r => r, r => new SyncResourceProgress(r, "Pending", 0));
        job.Status = SyncJobStatus.Running;
        job.StartedAt = startedAt;
        job.ResumeAt = null;
        job.Error = null;
        job.Stats = Serialize(progress);
        await db.SaveChangesAsync(cancellationToken);
        LogStarted(logger, job.Id, repository.Id, job.Trigger);

        try
        {
            var provider = providers.Find(repository.Provider)
                ?? throw new ProviderException(ProviderErrorKind.Unavailable, $"{repository.Provider} is not supported yet.");
            var access = await OpenAsync(repository, provider, cancellationToken);
            if (access is null)
            {
                await FailAsync(job, ProjectStatus.AccessLost, "Dépôt introuvable ou accès retiré : vérifiez le jeton et les droits.", cancellationToken);
                return;
            }

            var cursors = await db.SyncCursors
                .Where(c => c.RepositoryId == repository.Id)
                .ToDictionaryAsync(c => c.Resource, cancellationToken);

            foreach (var resource in SyncResources.All)
            {
                progress[resource] = progress[resource] with { Status = "Running" };
                job.Stats = Serialize(progress);
                await db.SaveChangesAsync(cancellationToken);

                var since = cursors.TryGetValue(resource, out var cursor) ? cursor.LastSyncedAt - _cursorOverlap : (DateTime?)null;
                try
                {
                    var count = await CollectAsync(resource, provider, access, repository.Id, since, (n) =>
                    {
                        progress[resource] = progress[resource] with { Count = n };
                        job.Stats = Serialize(progress);
                    }, cancellationToken);

                    progress[resource] = new SyncResourceProgress(resource, "Succeeded", count);
                    SaveCursor(cursors, repository.Id, resource, startedAt);
                }
                catch (ProviderException exception) when (exception.Kind == ProviderErrorKind.Unavailable)
                {
                    // One resource failing (a timeout after the retries, an odd answer) does not stop the others.
                    progress[resource] = progress[resource] with { Status = "Failed" };
                    LogResourceFailed(logger, exception, job.Id, resource);
                }

                job.Stats = Serialize(progress);
                await db.SaveChangesAsync(cancellationToken);
            }

            var failed = progress.Values.Count(p => p.Status == "Failed");
            if (failed == progress.Count)
            {
                await FailAsync(job, ProjectStatus.Failed, $"{repository.Provider} ne répond pas. Réessayez plus tard.", cancellationToken);
                return;
            }

            job.Status = failed == 0 ? SyncJobStatus.Succeeded : SyncJobStatus.Partial;
            job.Error = failed == 0 ? null : "Certaines données n'ont pas pu être récupérées : elles le seront à la prochaine synchronisation.";
            job.FinishedAt = Now();
            repository.LastSyncedAt = job.FinishedAt;
            repository.Project.Status = ProjectStatus.Ready;
            repository.Project.UpdatedAt = job.FinishedAt.Value;
            await db.SaveChangesAsync(cancellationToken);
            LogFinished(logger, job.Id, job.Status);
        }
        catch (ProviderException exception) when (exception.Kind == ProviderErrorKind.RateLimited)
        {
            // Quota used up: what was collected stays; the same job starts again when the quota is reset.
            db.ChangeTracker.Clear();
            var resumeAt = (exception.RetryAt ?? timeProvider.GetUtcNow().AddMinutes(15)).AddSeconds(30);
            var saved = await db.SyncJobs.IgnoreQueryFilters().SingleAsync(j => j.Id == syncJobId, cancellationToken);
            saved.Status = SyncJobStatus.Partial;
            saved.ResumeAt = resumeAt.UtcDateTime;
            saved.Error = $"Quota de l'API {repository.Provider} atteint : reprise automatique à {resumeAt.UtcDateTime:HH:mm} UTC.";
            saved.Stats = Serialize(progress.Values
                .Select(p => p.Status == "Running" ? p with { Status = "Pending" } : p)
                .ToDictionary(p => p.Name));
            await db.SaveChangesAsync(cancellationToken);
            scheduler.Schedule(syncJobId, resumeAt);
            LogRateLimited(logger, job.Id, resumeAt);
        }
        catch (ProviderException exception) when (exception.Kind == ProviderErrorKind.Unauthorized)
        {
            db.ChangeTracker.Clear();
            if (repository.CredentialId is { } credentialId)
            {
                var credential = await db.ProviderCredentials.IgnoreQueryFilters().SingleOrDefaultAsync(c => c.Id == credentialId, cancellationToken);
                if (credential is not null)
                {
                    credential.Status = CredentialStatus.Invalid;
                }
            }

            await FailAsync(syncJobId, ProjectStatus.AccessLost, "Le jeton a été refusé (révoqué ou expiré) : remplacez-le.", progress, cancellationToken);
        }
        catch (ProviderException exception)
        {
            db.ChangeTracker.Clear();
            LogFailed(logger, exception, job.Id);
            await FailAsync(syncJobId, ProjectStatus.Failed, $"{repository.Provider} ne répond pas. Réessayez plus tard.", progress, cancellationToken);
        }
    }

    /// <summary>Checks the repository is still reachable and returns what the provider calls need.</summary>
    private async Task<RepositoryAccess?> OpenAsync(Repository repository, IGitProvider provider, CancellationToken cancellationToken)
    {
        string? token = null;
        if (repository.CredentialId is { } credentialId)
        {
            var credential = await db.ProviderCredentials.IgnoreQueryFilters().SingleOrDefaultAsync(c => c.Id == credentialId, cancellationToken);
            token = credential is null ? null : tokenProtector.Unprotect(credential.EncryptedToken);
        }

        var locator = new RepositoryLocator(repository.Provider, repository.Host, repository.IsSelfHosted, repository.FullPath);
        var remote = await provider.GetRepositoryAsync(locator, token, cancellationToken);
        if (remote is null)
        {
            return null;
        }

        // Renames and a new default branch are picked up on every run.
        repository.FullPath = remote.FullPath;
        repository.WebUrl = remote.WebUrl;
        repository.DefaultBranch = remote.DefaultBranch;
        repository.IsPrivate = remote.IsPrivate;
        return new RepositoryAccess(locator with { Path = remote.FullPath }, repository.ExternalId, remote.DefaultBranch, token);
    }

    private Task<int> CollectAsync(
        string resource,
        IGitProvider provider,
        RepositoryAccess access,
        Guid repositoryId,
        DateTime? since,
        Action<int> onProgress,
        CancellationToken cancellationToken) => resource switch
        {
            SyncResources.Commits => InBatchesAsync(provider.GetCommitsAsync(access, cancellationToken), batch => UpsertCommitsAsync(provider, access, repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            SyncResources.PullRequests => InBatchesAsync(provider.GetPullRequestsAsync(access, since, cancellationToken), batch => UpsertPullRequestsAsync(provider, access, repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            SyncResources.Pipelines => InBatchesAsync(provider.GetPipelineRunsAsync(access, since, cancellationToken), batch => UpsertPipelinesAsync(repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            SyncResources.Deployments => InBatchesAsync(provider.GetDeploymentsAsync(access, since, cancellationToken), batch => UpsertDeploymentsAsync(repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            SyncResources.Releases => InBatchesAsync(provider.GetReleasesAsync(access, cancellationToken), batch => UpsertReleasesAsync(repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            SyncResources.Issues => InBatchesAsync(provider.GetIssuesAsync(access, since, cancellationToken), batch => UpsertIssuesAsync(repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            SyncResources.Branches => InBatchesAsync(provider.GetBranchesAsync(access, cancellationToken), batch => UpsertBranchesAsync(provider, access, repositoryId, batch, cancellationToken), onProgress, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(resource), resource, null),
        };

    /// <summary>Stores the items 100 at a time, so a quota or an error mid-way keeps everything before it.</summary>
    private async Task<int> InBatchesAsync<T>(
        IAsyncEnumerable<T> items,
        Func<IReadOnlyList<T>, Task> upsert,
        Action<int> onProgress,
        CancellationToken cancellationToken)
    {
        var count = 0;
        var batch = new List<T>(BatchSize);
        await foreach (var item in items.WithCancellation(cancellationToken))
        {
            batch.Add(item);
            if (batch.Count == BatchSize)
            {
                count += await FlushAsync(batch);
            }
        }

        return count + await FlushAsync(batch);

        async Task<int> FlushAsync(List<T> pending)
        {
            if (pending.Count == 0)
            {
                return 0;
            }

            var size = pending.Count;
            await upsert(pending.ToList());
            pending.Clear();
            onProgress(count + size);
            await db.SaveChangesAsync(cancellationToken);
            return size;
        }
    }

    private async Task UpsertCommitsAsync(IGitProvider provider, RepositoryAccess access, Guid repositoryId, IReadOnlyList<RemoteCommit> batch, CancellationToken cancellationToken)
    {
        var shas = batch.Select(c => c.Sha).ToList();
        var known = await db.Commits.Where(c => c.RepositoryId == repositoryId && shas.Contains(c.Sha)).ToDictionaryAsync(c => c.Sha, cancellationToken);
        foreach (var remote in batch.DistinctBy(c => c.Sha))
        {
            var parents = remote.Parents is null ? null : string.Join(',', remote.Parents);
            if (known.TryGetValue(remote.Sha, out var stored))
            {
                // Rows collected before merges were recognised still carry the merged branch's lines.
                if (remote.IsMerge && !stored.IsMerge)
                {
                    stored.IsMerge = true;
                    stored.Additions = 0;
                    stored.Deletions = 0;
                }

                // Same for rows collected before the parents were stored.
                stored.ParentShas = parents ?? stored.ParentShas;
                continue;
            }

            // A commit never changes: only new ones are stored, and only they cost a stats call on GitHub.
            // The lines of a merge commit are those of the branch it merges: counting them would double the totals.
            var stats = remote.Additions is null && !remote.IsMerge ? await provider.GetCommitStatsAsync(access, remote.Sha, cancellationToken) : null;
            db.Commits.Add(new Commit
            {
                RepositoryId = repositoryId,
                Sha = remote.Sha,
                AuthorLogin = remote.AuthorLogin,
                AuthorName = remote.AuthorName,
                AuthoredAt = remote.AuthoredAt,
                IsMerge = remote.IsMerge,
                ParentShas = parents,
                Additions = remote.IsMerge ? 0 : remote.Additions ?? stats?.Additions ?? 0,
                Deletions = remote.IsMerge ? 0 : remote.Deletions ?? stats?.Deletions ?? 0,
                OnDefaultBranch = true,
            });
        }
    }

    private async Task UpsertPullRequestsAsync(IGitProvider provider, RepositoryAccess access, Guid repositoryId, IReadOnlyList<RemotePullRequest> batch, CancellationToken cancellationToken)
    {
        var numbers = batch.Select(p => p.Number).ToList();
        var existing = await db.PullRequests.Where(p => p.RepositoryId == repositoryId && numbers.Contains(p.Number)).ToDictionaryAsync(p => p.Number, cancellationToken);
        foreach (var remote in batch.DistinctBy(p => p.Number))
        {
            var details = await provider.GetPullRequestDetailsAsync(access, remote.Number, cancellationToken);
            if (!existing.TryGetValue(remote.Number, out var pullRequest))
            {
                pullRequest = new PullRequest { RepositoryId = repositoryId, Number = remote.Number };
                db.PullRequests.Add(pullRequest);
            }

            pullRequest.Title = remote.Title;
            pullRequest.State = remote.State;
            pullRequest.SourceBranch = remote.SourceBranch;
            pullRequest.TargetBranch = remote.TargetBranch;
            pullRequest.AuthorLogin = remote.AuthorLogin;
            pullRequest.Additions = details.Additions;
            pullRequest.Deletions = details.Deletions;
            pullRequest.CreatedAt = remote.CreatedAt;
            pullRequest.FirstCommitAt = details.FirstCommitAt;
            pullRequest.FirstReviewAt = details.Reviews.Count == 0 ? null : details.Reviews.Min(r => r.SubmittedAt);
            pullRequest.MergedAt = remote.MergedAt;
            pullRequest.ClosedAt = remote.ClosedAt;

            // Reviews need the pull request's id: it is saved first.
            await db.SaveChangesAsync(cancellationToken);
            var reviewIds = details.Reviews.Select(r => r.ExternalId).ToList();
            var knownReviews = await db.Reviews.Where(r => r.PullRequestId == pullRequest.Id && reviewIds.Contains(r.ExternalId)).ToDictionaryAsync(r => r.ExternalId, cancellationToken);
            foreach (var remoteReview in details.Reviews.DistinctBy(r => r.ExternalId))
            {
                if (!knownReviews.TryGetValue(remoteReview.ExternalId, out var review))
                {
                    review = new Review { PullRequestId = pullRequest.Id, ExternalId = remoteReview.ExternalId };
                    db.Reviews.Add(review);
                }

                review.ReviewerLogin = remoteReview.ReviewerLogin;
                review.State = remoteReview.State;
                review.SubmittedAt = remoteReview.SubmittedAt;
            }
        }
    }

    private async Task UpsertPipelinesAsync(Guid repositoryId, IReadOnlyList<RemotePipelineRun> batch, CancellationToken cancellationToken)
    {
        var ids = batch.Select(p => p.ExternalId).ToList();
        var existing = await db.PipelineRuns.Where(p => p.RepositoryId == repositoryId && ids.Contains(p.ExternalId)).ToDictionaryAsync(p => p.ExternalId, cancellationToken);
        foreach (var remote in batch.DistinctBy(p => p.ExternalId))
        {
            if (!existing.TryGetValue(remote.ExternalId, out var run))
            {
                run = new PipelineRun { RepositoryId = repositoryId, ExternalId = remote.ExternalId };
                db.PipelineRuns.Add(run);
            }

            run.Name = remote.Name;
            run.Branch = remote.Branch;
            run.Conclusion = remote.Conclusion;
            run.StartedAt = remote.StartedAt;
            run.FinishedAt = remote.FinishedAt;
        }
    }

    private async Task UpsertDeploymentsAsync(Guid repositoryId, IReadOnlyList<RemoteDeployment> batch, CancellationToken cancellationToken)
    {
        var ids = batch.Select(d => d.ExternalId).ToList();
        var existing = await db.Deployments.Where(d => d.RepositoryId == repositoryId && ids.Contains(d.ExternalId)).ToDictionaryAsync(d => d.ExternalId, cancellationToken);
        foreach (var remote in batch.DistinctBy(d => d.ExternalId))
        {
            if (!existing.TryGetValue(remote.ExternalId, out var deployment))
            {
                deployment = new Deployment { RepositoryId = repositoryId, ExternalId = remote.ExternalId };
                db.Deployments.Add(deployment);
            }

            deployment.Environment = remote.Environment;
            deployment.Status = remote.Status;
            deployment.Sha = remote.Sha;
            deployment.CreatedAt = remote.CreatedAt;
        }
    }

    private async Task UpsertReleasesAsync(Guid repositoryId, IReadOnlyList<RemoteRelease> batch, CancellationToken cancellationToken)
    {
        var tags = batch.Select(r => r.TagName).ToList();
        var existing = await db.Releases.Where(r => r.RepositoryId == repositoryId && tags.Contains(r.TagName)).ToDictionaryAsync(r => r.TagName, cancellationToken);
        foreach (var remote in batch.DistinctBy(r => r.TagName))
        {
            if (!existing.TryGetValue(remote.TagName, out var release))
            {
                release = new Release { RepositoryId = repositoryId, TagName = remote.TagName };
                db.Releases.Add(release);
            }

            release.IsPrerelease = remote.IsPrerelease;
            release.PublishedAt = remote.PublishedAt;
        }
    }

    private async Task UpsertIssuesAsync(Guid repositoryId, IReadOnlyList<RemoteIssue> batch, CancellationToken cancellationToken)
    {
        var numbers = batch.Select(i => i.Number).ToList();
        var existing = await db.Issues.Where(i => i.RepositoryId == repositoryId && numbers.Contains(i.Number)).ToDictionaryAsync(i => i.Number, cancellationToken);
        foreach (var remote in batch.DistinctBy(i => i.Number))
        {
            if (!existing.TryGetValue(remote.Number, out var issue))
            {
                issue = new Issue { RepositoryId = repositoryId, Number = remote.Number };
                db.Issues.Add(issue);
            }

            issue.State = remote.State;
            issue.Labels = remote.Labels;
            issue.CreatedAt = remote.CreatedAt;
            issue.ClosedAt = remote.ClosedAt;
        }
    }

    private async Task UpsertBranchesAsync(IGitProvider provider, RepositoryAccess access, Guid repositoryId, IReadOnlyList<RemoteBranch> batch, CancellationToken cancellationToken)
    {
        var names = batch.Select(b => b.Name).ToList();
        var existing = await db.Branches.Where(b => b.RepositoryId == repositoryId && names.Contains(b.Name)).ToDictionaryAsync(b => b.Name, cancellationToken);

        // The tip of a merged branch is a commit already collected: its date is known without another call.
        var tips = batch.Where(b => b.LastCommitAt is null).Select(b => b.LastCommitSha).OfType<string>().ToList();
        var knownDates = await db.Commits
            .Where(c => c.RepositoryId == repositoryId && tips.Contains(c.Sha))
            .ToDictionaryAsync(c => c.Sha, c => c.AuthoredAt, cancellationToken);
        foreach (var remote in batch.DistinctBy(b => b.Name))
        {
            if (!existing.TryGetValue(remote.Name, out var branch))
            {
                branch = new Branch { RepositoryId = repositoryId, Name = remote.Name };
                db.Branches.Add(branch);
            }

            if (remote.LastCommitAt is { } date)
            {
                branch.LastCommitAt = date;
            }
            else if (remote.LastCommitSha is { } sha && (sha != branch.LastCommitSha || branch.LastCommitAt is null))
            {
                branch.LastCommitAt = knownDates.TryGetValue(sha, out var known) ? known : await provider.GetCommitDateAsync(access, sha, cancellationToken);
            }

            branch.LastCommitSha = remote.LastCommitSha;
        }
    }

    private void SaveCursor(Dictionary<string, SyncCursor> cursors, Guid repositoryId, string resource, DateTime startedAt)
    {
        if (!cursors.TryGetValue(resource, out var cursor))
        {
            cursor = new SyncCursor { RepositoryId = repositoryId, Resource = resource };
            db.SyncCursors.Add(cursor);
            cursors[resource] = cursor;
        }

        cursor.LastSyncedAt = startedAt;
    }

    private async Task FailAsync(SyncJob job, ProjectStatus projectStatus, string error, CancellationToken cancellationToken)
    {
        job.Status = SyncJobStatus.Failed;
        job.Error = error;
        job.FinishedAt = Now();
        job.Repository.Project.Status = projectStatus;
        job.Repository.Project.UpdatedAt = job.FinishedAt.Value;
        await db.SaveChangesAsync(cancellationToken);
        LogFinished(logger, job.Id, job.Status);
    }

    /// <summary>After an exception the tracked state is dropped: the job is loaded again before it is marked failed.</summary>
    private async Task FailAsync(Guid syncJobId, ProjectStatus projectStatus, string error, Dictionary<string, SyncResourceProgress> progress, CancellationToken cancellationToken)
    {
        var job = await db.SyncJobs.IgnoreQueryFilters()
            .Include(j => j.Repository).ThenInclude(r => r.Project)
            .SingleAsync(j => j.Id == syncJobId, cancellationToken);
        job.Stats = Serialize(progress);
        await FailAsync(job, projectStatus, error, cancellationToken);
    }

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static string Serialize(Dictionary<string, SyncResourceProgress> progress) =>
        JsonSerializer.Serialize(progress.Values.ToDictionary(p => p.Name, p => new { status = p.Status, count = p.Count }));

    [LoggerMessage(Level = LogLevel.Information, Message = "Sync job {JobId} started for repository {RepositoryId} ({Trigger})")]
    private static partial void LogStarted(ILogger logger, Guid jobId, Guid repositoryId, SyncTrigger trigger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Sync job {JobId} finished: {Status}")]
    private static partial void LogFinished(ILogger logger, Guid jobId, SyncJobStatus status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sync job {JobId}: resource {Resource} failed")]
    private static partial void LogResourceFailed(ILogger logger, Exception exception, Guid jobId, string resource);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sync job {JobId} hit the API quota; resumes at {ResumeAt}")]
    private static partial void LogRateLimited(ILogger logger, Guid jobId, DateTimeOffset resumeAt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Sync job {JobId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid jobId);
}
