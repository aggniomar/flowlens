namespace FlowLens.Domain.Activity;

/// <summary>A deployment to an environment. Unique per (repository, external id).</summary>
public class Deployment
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string ExternalId { get; set; } = string.Empty;

    public string Environment { get; set; } = string.Empty;

    /// <summary>success, failure, in_progress…</summary>
    public string? Status { get; set; }

    public string? Sha { get; set; }

    public DateTime CreatedAt { get; set; }
}
