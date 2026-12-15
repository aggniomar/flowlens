namespace FlowLens.Domain.Activity;

/// <summary>A ticket. Unique per (repository, number).</summary>
public class Issue
{
    public long Id { get; set; }

    public Guid RepositoryId { get; set; }

    public int Number { get; set; }

    /// <summary>open or closed.</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Comma-separated label names (used to recognise bugs and incidents).</summary>
    public string? Labels { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }
}
