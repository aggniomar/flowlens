namespace FlowLens.Domain.Activity;

/// <summary>A collected commit. Unique per (repository, sha): collecting twice updates instead of duplicating.</summary>
public class Commit
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string Sha { get; set; } = string.Empty;

    public string? AuthorLogin { get; set; }

    public string? AuthorName { get; set; }

    public DateTime AuthoredAt { get; set; }

    /// <summary>A merge commit has several parents. It counts as a commit, but its lines are those of the merged branch.</summary>
    public bool IsMerge { get; set; }

    /// <summary>Lines added; always 0 for a merge commit, whose lines are already counted in the merged commits.</summary>
    public int Additions { get; set; }

    public int Deletions { get; set; }

    /// <summary>
    /// Shas of the parents, comma-separated: they link each deployment to the commits it contains (DORA lead time).
    /// Empty = the first commit of the repository; null = collected before parents were stored, filled by the next sync.
    /// </summary>
    public string? ParentShas { get; set; }

    public bool OnDefaultBranch { get; set; }
}
