namespace FlowLens.Application.Sync;

/// <summary>Puts a <c>SyncJob</c> in the background queue (Hangfire).</summary>
public interface ISyncJobScheduler
{
    /// <summary>Runs the job as soon as a worker is free.</summary>
    void Enqueue(Guid syncJobId);

    /// <summary>Runs the job at a given time, e.g. when a provider quota is reset.</summary>
    void Schedule(Guid syncJobId, DateTimeOffset runAt);
}
