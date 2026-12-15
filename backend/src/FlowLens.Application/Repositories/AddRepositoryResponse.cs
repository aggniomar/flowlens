namespace FlowLens.Application.Repositories;

/// <summary>Answer of HTTP 202: the repository is saved and its first analysis is queued (EF-27).</summary>
public sealed record AddRepositoryResponse(Guid RepositoryId, Guid SyncJobId);
