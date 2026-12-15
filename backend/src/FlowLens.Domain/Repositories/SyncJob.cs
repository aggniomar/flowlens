namespace FlowLens.Domain.Repositories;

/// <summary>One synchronisation of a repository, run in the background by <c>SyncOrchestrator</c> (EF-35).</summary>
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

    /// <summary>When a quota stopped the job (Partial): the time it resumes on its own.</summary>
    public DateTime? ResumeAt { get; set; }

    /// <summary>JSON: progress per resource, e.g. <c>{"commits":{"status":"Succeeded","count":120}}</c>.</summary>
    public string? Stats { get; set; }
}
