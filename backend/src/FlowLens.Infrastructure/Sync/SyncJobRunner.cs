using FlowLens.Application.Sync;
using Hangfire;

namespace FlowLens.Infrastructure.Sync;

/// <summary>
/// The method Hangfire calls in the background, in its own dependency-injection scope. Hangfire's own retries are
/// turned off: the orchestrator already retries HTTP calls and handles quotas and errors itself.
/// Hangfire replaces the token by one that is cancelled when the server shuts down.
/// </summary>
public sealed class SyncJobRunner(ISyncOrchestrator orchestrator)
{
    [AutomaticRetry(Attempts = 0)]
    [JobDisplayName("Synchronisation {0}")]
    public Task RunAsync(Guid syncJobId, CancellationToken cancellationToken) =>
        orchestrator.RunAsync(syncJobId, cancellationToken);
}
