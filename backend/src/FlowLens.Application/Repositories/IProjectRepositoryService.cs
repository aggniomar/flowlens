using FlowLens.Application.Common;

namespace FlowLens.Application.Repositories;

/// <summary>The repository of a project: detect a pasted link, then add it (EF-18 to EF-27).</summary>
public interface IProjectRepositoryService
{
    Task<Result<RepositoryDetectionResponse>> DetectAsync(Guid projectId, DetectRepositoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Checks access, saves the repository (and the encrypted token) and queues the first analysis.</summary>
    Task<Result<AddRepositoryResponse>> AddAsync(Guid projectId, AddRepositoryRequest request, CancellationToken cancellationToken = default);
}
