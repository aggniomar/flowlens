namespace FlowLens.Domain.Activity;

/// <summary>A pull request (GitHub, Bitbucket) or merge request (GitLab). Unique per (repository, number).</summary>
public class PullRequest
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public int Number { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>open, merged or closed.</summary>
    public string State { get; set; } = string.Empty;

    public string? SourceBranch { get; set; }

    public string? TargetBranch { get; set; }

    public string? AuthorLogin { get; set; }

    public int Additions { get; set; }

    public int Deletions { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? FirstCommitAt { get; set; }

    public DateTime? FirstReviewAt { get; set; }

    public DateTime? MergedAt { get; set; }

    public DateTime? ClosedAt { get; set; }
}
