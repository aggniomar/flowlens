using FlowLens.Domain.Repositories;

namespace FlowLens.Application.Providers;

/// <summary>
/// One Git hosting family (GitHub, GitLab…), cloud or self-hosted. Converts the provider's API into FlowLens'
/// common models. Adding a provider = one new class registered in dependency injection.
/// The collection methods (commits, pull requests, pipelines…) are added with the synchronisation (Phase 2.4).
/// </summary>
public interface IGitProvider
{
    GitProvider Type { get; }

    /// <summary>The account behind the token; throws <see cref="ProviderException"/> (Unauthorized) if it is refused.</summary>
    Task<ProviderIdentity> ValidateTokenAsync(RepositoryLocator repository, string token, CancellationToken cancellationToken = default);

    /// <summary>The repository, or null if it does not exist or the token (or its absence) gives no access.</summary>
    Task<RemoteRepository?> GetRepositoryAsync(RepositoryLocator repository, string? token, CancellationToken cancellationToken = default);
}
