namespace FlowLens.Domain.Activity;

/// <summary>A branch and the date of its last commit. Unique per (repository, name).</summary>
public class Branch
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime? LastCommitAt { get; set; }
}
