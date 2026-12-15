namespace FlowLens.Domain.Activity;

/// <summary>A published release. Unique per (repository, tag).</summary>
public class Release
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string TagName { get; set; } = string.Empty;

    public bool IsPrerelease { get; set; }

    public DateTime PublishedAt { get; set; }
}
