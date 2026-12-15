using FlowLens.Application.Sync;
using Hangfire;

namespace FlowLens.Infrastructure.Sync;

/// <summary>Queues synchronisations in Hangfire. The queue lives in PostgreSQL: a restart loses nothing.</summary>
public sealed class HangfireSyncJobScheduler(IBackgroundJobClient jobs) : ISyncJobScheduler
{
    public void Enqueue(Guid syncJobId) =>
        jobs.Enqueue<SyncJobRunner>(runner => runner.RunAsync(syncJobId, CancellationToken.None));

    public void Schedule(Guid syncJobId, DateTimeOffset runAt) =>
        jobs.Schedule<SyncJobRunner>(runner => runner.RunAsync(syncJobId, CancellationToken.None), runAt);
}
