using FlowLens.Application.Common;
using FlowLens.Application.Projects;
using FlowLens.Domain.Projects;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowLens.Infrastructure.Projects;

/// <summary>
/// Project use cases. Every query on <see cref="AppDbContext.Projects"/> is already limited to the current user by the
/// global query filter, so another user's project is "not found" (EF-17).
/// </summary>
public sealed partial class ProjectService(
    AppDbContext db,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ILogger<ProjectService> logger) : IProjectService
{
    public async Task<IReadOnlyList<ProjectResponse>> ListAsync(CancellationToken cancellationToken = default)
    {
        var projects = await db.Projects
            .AsNoTracking()
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(cancellationToken);

        return projects.Select(ToResponse).ToList();
    }

    public async Task<Result<ProjectResponse>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        return project is null ? ProjectErrors.NotFound : ToResponse(project);
    }

    public async Task<Result<ProjectResponse>> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new InvalidOperationException("No authenticated user.");
        var name = request.Name.Trim();

        if (await NameTakenAsync(name, exceptId: null, cancellationToken))
        {
            return ProjectErrors.NameTaken;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var project = new Project
        {
            UserId = userId,
            Name = name,
            Description = Normalize(request.Description),
            Status = ProjectStatus.Empty,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.Projects.Add(project);
        if (!await TrySaveAsync(cancellationToken))
        {
            return ProjectErrors.NameTaken;
        }

        LogProjectCreated(logger, project.Id, userId);
        return ToResponse(project);
    }

    public async Task<Result<ProjectResponse>> UpdateAsync(Guid id, UpdateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        if (request.Name is not null)
        {
            var name = request.Name.Trim();
            if (name != project.Name && await NameTakenAsync(name, project.Id, cancellationToken))
            {
                return ProjectErrors.NameTaken;
            }

            project.Name = name;
        }

        if (request.Description is not null)
        {
            project.Description = Normalize(request.Description);
        }

        project.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        if (!await TrySaveAsync(cancellationToken))
        {
            return ProjectErrors.NameTaken;
        }

        return ToResponse(project);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        // The provider webhook and the collected data will be removed here too once they exist (EF-15, Phase 2.3+).
        db.Projects.Remove(project);
        await db.SaveChangesAsync(cancellationToken);

        LogProjectDeleted(logger, project.Id, project.UserId);
        return Result.Success();
    }

    private static ProjectResponse ToResponse(Project p) =>
        new(p.Id, p.Name, p.Description, p.Status.ToString(), Provider: null, IsPrivate: null, LastSyncAt: null, p.CreatedAt, p.UpdatedAt);

    private static string? Normalize(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    /// <summary>RG-03, checked among the current user's projects only (the query filter applies).</summary>
    private Task<bool> NameTakenAsync(string name, Guid? exceptId, CancellationToken cancellationToken) =>
        db.Projects.AnyAsync(p => p.Name == name && p.Id != exceptId, cancellationToken);

    /// <summary>The unique index (user_id, name) still protects against two requests racing each other.</summary>
    private async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Project {ProjectId} created by user {UserId}")]
    private static partial void LogProjectCreated(ILogger logger, Guid projectId, Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Project {ProjectId} deleted by user {UserId}")]
    private static partial void LogProjectDeleted(ILogger logger, Guid projectId, Guid userId);
}
