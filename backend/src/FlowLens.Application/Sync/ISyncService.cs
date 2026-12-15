using FlowLens.Application.Common;

namespace FlowLens.Application.Sync;

/// <summary>Synchronisations seen from the API: start one by hand, list them, follow one.</summary>
public interface ISyncService
{
    /// <summary>Queues a manual synchronisation, or returns the one already waiting or running.</summary>
    Task<Result<SyncJobResponse>> StartAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<SyncJobResponse>>> ListAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<Result<SyncJobResponse>> GetAsync(Guid syncJobId, CancellationToken cancellationToken = default);
}
