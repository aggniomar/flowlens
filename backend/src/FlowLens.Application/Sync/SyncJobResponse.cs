namespace FlowLens.Application.Sync;

/// <summary>A synchronisation job as shown to its owner (EF-35), with progress per resource (EF-32).</summary>
public sealed record SyncJobResponse(
    Guid Id,
    Guid ProjectId,
    string Trigger,
    string Status,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? FinishedAt,
    DateTime? ResumeAt,
    string? Error,
    IReadOnlyList<SyncResourceProgress> Resources);
