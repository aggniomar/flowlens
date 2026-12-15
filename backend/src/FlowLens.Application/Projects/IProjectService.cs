using FlowLens.Application.Common;

namespace FlowLens.Application.Projects;

/// <summary>Projects of the current user (EF-13 to EF-17). Other users' projects are never visible.</summary>
public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>> ListAsync(CancellationToken cancellationToken = default);

    Task<Result<ProjectResponse>> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Result<ProjectResponse>> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);

    Task<Result<ProjectResponse>> UpdateAsync(Guid id, UpdateProjectRequest request, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
