namespace FlowLens.Domain.Activity;

/// <summary>A review (or GitLab approval) of a pull request. Unique per (pull request, external id).</summary>
public class Review
{
    public long Id { get; set; }

    public long PullRequestId { get; set; }

    public string ExternalId { get; set; } = string.Empty;

    public string? ReviewerLogin { get; set; }

    /// <summary>approved, changes_requested or commented.</summary>
    public string State { get; set; } = string.Empty;

    public DateTime SubmittedAt { get; set; }
}
