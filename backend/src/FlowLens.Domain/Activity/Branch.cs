namespace FlowLens.Domain.Activity;

/// <summary>A branch and the date of its last commit. Unique per (repository, name).</summary>
public class Branch
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Tip of the branch: its date is read again only when it moves.</summary>
    public string? LastCommitSha { get; set; }

    public DateTime? LastCommitAt { get; set; }
}
