namespace FlowLens.Domain.Repositories;

public enum SyncMode
{
    /// <summary>Hourly resynchronisation (no webhook installed).</summary>
    Scheduled,

    /// <summary>Real-time updates through a provider webhook (Phase 3).</summary>
    Webhook,
}
