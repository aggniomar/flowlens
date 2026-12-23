namespace FlowLens.Application.Providers;

/// <summary>What a synchronisation needs to read a repository: where it is, its provider id, and the token (if any).</summary>
public sealed record RepositoryAccess(RepositoryLocator Locator, string ExternalId, string? DefaultBranch, string? Token);

/// <summary>
/// A commit of the default branch. Additions and deletions are null when the list does not give them (GitHub).
/// Parents: the shas it follows, empty for the first commit, null when the provider did not send them.
/// </summary>
public sealed record RemoteCommit(string Sha, string? AuthorLogin, string? AuthorName, DateTime AuthoredAt, IReadOnlyList<string>? Parents, int? Additions, int? Deletions)
{
    public bool IsMerge => Parents?.Count > 1;
}

public sealed record CommitStats(int Additions, int Deletions);

/// <summary>A pull request (GitHub) or merge request (GitLab). State: Open, Merged or Closed.</summary>
public sealed record RemotePullRequest(
    int Number,
    string Title,
    string State,
    string? SourceBranch,
    string? TargetBranch,
    string? AuthorLogin,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? MergedAt,
    DateTime? ClosedAt);

/// <summary>The extra calls made for each changed pull request: size, first commit and reviews.</summary>
public sealed record RemotePullRequestDetails(int Additions, int Deletions, DateTime? FirstCommitAt, IReadOnlyList<RemoteReview> Reviews);

/// <summary>A review (GitHub) or an approval (GitLab).</summary>
public sealed record RemoteReview(string ExternalId, string? ReviewerLogin, string State, DateTime SubmittedAt);

/// <summary>A CI run. Conclusion: success, failure, cancelled, skipped, or null while it runs.</summary>
public sealed record RemotePipelineRun(string ExternalId, string? Name, string? Branch, string? Conclusion, DateTime StartedAt, DateTime? FinishedAt);

/// <summary>A deployment and its latest status (success, failure, in_progress…).</summary>
public sealed record RemoteDeployment(string ExternalId, string Environment, string? Status, string? Sha, DateTime CreatedAt);

public sealed record RemoteRelease(string TagName, bool IsPrerelease, DateTime PublishedAt);

/// <summary>An issue. State: Open or Closed. Labels: comma-separated.</summary>
public sealed record RemoteIssue(int Number, string State, string? Labels, DateTime CreatedAt, DateTime? ClosedAt);

/// <summary>A branch and its last commit. The date is null when the list does not give it (GitHub).</summary>
public sealed record RemoteBranch(string Name, string? LastCommitSha, DateTime? LastCommitAt);
