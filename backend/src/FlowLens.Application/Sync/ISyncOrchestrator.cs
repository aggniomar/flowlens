namespace FlowLens.Application.Sync;

/// <summary>Runs one synchronisation job: collects every resource of the repository and stores it.</summary>
public interface ISyncOrchestrator
{
    Task RunAsync(Guid syncJobId, CancellationToken cancellationToken = default);
}
