namespace FlowLens.Application.Projects;

/// <summary>
/// A project as shown to its owner. <paramref name="Provider"/>, <paramref name="IsPrivate"/> and <paramref name="LastSyncAt"/>
/// stay null until a repository is linked (Phase 2.2).
/// </summary>
public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string? Description,
    string Status,
    string? Provider,
    bool? IsPrivate,
    DateTime? LastSyncAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);
