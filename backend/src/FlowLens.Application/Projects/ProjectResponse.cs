namespace FlowLens.Application.Projects;

/// <summary>
/// A project as shown to its owner. <paramref name="Provider"/>, <paramref name="IsPrivate"/> and <paramref name="LastSyncAt"/>
/// come from the linked repository and stay null until one is added.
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
