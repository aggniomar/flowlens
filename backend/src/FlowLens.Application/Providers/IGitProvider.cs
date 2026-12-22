using FlowLens.Domain.Repositories;

namespace FlowLens.Application.Providers;

/// <summary>
/// One Git hosting family (GitHub, GitLab…), cloud or self-hosted. Converts the provider's API into FlowLens'
/// common models. Adding a provider = one new class registered in dependency injection.
/// Collection methods read page by page; <c>since</c> (null = everything) makes the collection incremental.
/// A resource the repository does not have (issues or CI turned off) is simply empty.
/// </summary>
public interface IGitProvider
{
    GitProvider Type { get; }

    /// <summary>The account behind the token; throws <see cref="ProviderException"/> (Unauthorized) if it is refused.</summary>
    Task<ProviderIdentity> ValidateTokenAsync(RepositoryLocator repository, string token, CancellationToken cancellationToken = default);

    /// <summary>The repository, or null if it does not exist or the token (or its absence) gives no access.</summary>
    Task<RemoteRepository?> GetRepositoryAsync(RepositoryLocator repository, string? token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every commit of the default branch, newest first. Never filtered by date: a branch merged today brings commits
    /// written days ago, which a date filter would miss.
    /// </summary>
    IAsyncEnumerable<RemoteCommit> GetCommitsAsync(RepositoryAccess repository, CancellationToken cancellationToken = default);

    /// <summary>Lines added and removed by one commit, for providers whose list does not give them.</summary>
    Task<CommitStats?> GetCommitStatsAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default);

    /// <summary>Date of one commit, for providers whose branch list does not give it.</summary>
    Task<DateTime?> GetCommitDateAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default);

    /// <summary>Pull/merge requests created or updated since the date, most recently updated first.</summary>
    IAsyncEnumerable<RemotePullRequest> GetPullRequestsAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    Task<RemotePullRequestDetails> GetPullRequestDetailsAsync(RepositoryAccess repository, int number, CancellationToken cancellationToken = default);

    IAsyncEnumerable<RemotePipelineRun> GetPipelineRunsAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    IAsyncEnumerable<RemoteDeployment> GetDeploymentsAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    IAsyncEnumerable<RemoteRelease> GetReleasesAsync(RepositoryAccess repository, CancellationToken cancellationToken = default);

    IAsyncEnumerable<RemoteIssue> GetIssuesAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    IAsyncEnumerable<RemoteBranch> GetBranchesAsync(RepositoryAccess repository, CancellationToken cancellationToken = default);
}
