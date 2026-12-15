using System.Collections.Concurrent;
using FlowLens.Application.Sync;

namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>Records queued jobs instead of running them: tests run a job when they choose, with <c>RunSyncAsync</c>.</summary>
public sealed class FakeSyncScheduler : ISyncJobScheduler
{
    public ConcurrentQueue<Guid> Enqueued { get; } = new();

    public ConcurrentDictionary<Guid, DateTimeOffset> Scheduled { get; } = new();

    public void Enqueue(Guid syncJobId) => Enqueued.Enqueue(syncJobId);

    public void Schedule(Guid syncJobId, DateTimeOffset runAt) => Scheduled[syncJobId] = runAt;
}
