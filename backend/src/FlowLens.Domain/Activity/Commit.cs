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

    public int Additions { get; set; }

    public int Deletions { get; set; }

    public bool OnDefaultBranch { get; set; }
}
