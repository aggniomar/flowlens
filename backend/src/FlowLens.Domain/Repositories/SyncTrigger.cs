namespace FlowLens.Domain.Repositories;

public enum SyncTrigger
{
    /// <summary>First full analysis, right after the repository is added (EF-27).</summary>
    Initial,

    Manual,

    Webhook,

    Scheduled,
}
