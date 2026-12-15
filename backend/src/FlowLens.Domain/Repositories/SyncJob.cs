namespace FlowLens.Domain.Repositories;

/// <summary>One synchronisation of a repository. Run by the background worker (Phase 2.4).</summary>
public class SyncJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RepositoryId { get; set; }

    public Repository Repository { get; set; } = null!;

    public SyncTrigger Trigger { get; set; }

    public SyncJobStatus Status { get; set; } = SyncJobStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    public string? Error { get; set; }

    /// <summary>JSON: number of items collected per resource, e.g. <c>{"commits":120,"pullRequests":14}</c>.</summary>
    public string? Stats { get; set; }
}
