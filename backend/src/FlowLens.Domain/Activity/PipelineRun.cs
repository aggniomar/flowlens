namespace FlowLens.Domain.Activity;

/// <summary>A CI run (GitHub Actions workflow run, GitLab pipeline). Unique per (repository, external id).</summary>
public class PipelineRun
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public string ExternalId { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? Branch { get; set; }

    /// <summary>success, failure, cancelled… (null while running).</summary>
    public string? Conclusion { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }
}
