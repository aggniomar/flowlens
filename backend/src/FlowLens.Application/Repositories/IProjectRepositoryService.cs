using FlowLens.Application.Common;

namespace FlowLens.Application.Repositories;

/// <summary>The repository of a project. Phase 2.2: detection only; adding the repository comes in 2.3.</summary>
public interface IProjectRepositoryService
{
    Task<Result<RepositoryDetectionResponse>> DetectAsync(Guid projectId, DetectRepositoryRequest request, CancellationToken cancellationToken = default);
}
