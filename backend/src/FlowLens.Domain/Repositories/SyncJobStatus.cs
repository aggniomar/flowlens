namespace FlowLens.Domain.Repositories;

/// <summary>PENDING → RUNNING → SUCCESS / PARTIAL / FAILED (EF-34, EF-35).</summary>
public enum SyncJobStatus
{
    Pending,
    Running,
    Succeeded,
    Partial,
    Failed,
}
