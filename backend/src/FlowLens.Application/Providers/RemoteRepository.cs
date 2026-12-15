namespace FlowLens.Application.Providers;

/// <summary>A repository as described by its provider, converted to FlowLens' common model.</summary>
public sealed record RemoteRepository(
    string ExternalId,
    string FullPath,
    string WebUrl,
    string? DefaultBranch,
    bool IsPrivate,
    bool CanManageWebhooks);
