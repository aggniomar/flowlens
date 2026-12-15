using FlowLens.Application.Common;
using FlowLens.Application.Projects;
using FlowLens.Application.Repositories;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowLens.Infrastructure.Repositories;

/// <summary>The repository of a project. Detection only for now (2.2); adding the repository comes in 2.3.</summary>
public sealed class ProjectRepositoryService(AppDbContext db, IRepositoryLinkDetector detector) : IProjectRepositoryService
{
    public async Task<Result<RepositoryDetectionResponse>> DetectAsync(
        Guid projectId,
        DetectRepositoryRequest request,
        CancellationToken cancellationToken = default)
    {
        // The project query filter limits this to the current user's projects (EF-17).
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        return await detector.DetectAsync(request.Url, cancellationToken);
    }
}
