namespace FlowLens.Domain.Repositories;

/// <summary>
/// Where the next synchronisation of one resource (commits, pull requests…) of a repository starts: only what changed
/// since <see cref="LastSyncedAt"/> is asked again (incremental collection, EF-34).
/// </summary>
public class SyncCursor
{
    public const int ResourceMaxLength = 30;

    public Guid RepositoryId { get; set; }

    public string Resource { get; set; } = string.Empty;

    /// <summary>Start time of the last run that collected this resource completely.</summary>
    public DateTime LastSyncedAt { get; set; }
}
