using System.Text.Json;
using FlowLens.Application.Common;
using FlowLens.Application.Projects;
using FlowLens.Application.Sync;
using FlowLens.Domain.Projects;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowLens.Infrastructure.Sync;

/// <summary>Synchronisations of the current user's projects (the query filters hide everyone else's).</summary>
public sealed class SyncService(AppDbContext db, ISyncJobScheduler scheduler, TimeProvider timeProvider) : ISyncService
{
    private const int HistorySize = 20;

    public async Task<Result<SyncJobResponse>> StartAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        if (project is null)
        {
            return ProjectErrors.NotFound;
        }

        var repository = await db.Repositories.SingleOrDefaultAsync(r => r.ProjectId == projectId, cancellationToken);
        if (repository is null)
        {
            return SyncErrors.NoRepository;
        }

        // One synchronisation at a time per repository: a click while one waits or runs returns that one.
        var current = await db.SyncJobs
            .Where(j => j.RepositoryId == repository.Id
                && (j.Status == SyncJobStatus.Pending || j.Status == SyncJobStatus.Running
                    || (j.Status == SyncJobStatus.Partial && j.ResumeAt != null)))
            .OrderByDescending(j => j.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (current is not null)
        {
            if (current.Status != SyncJobStatus.Running)
            {
                // Waiting for a quota or for a worker: the user asked for it now.
                scheduler.Enqueue(current.Id);
            }

            return ToResponse(current, projectId);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var job = new SyncJob { RepositoryId = repository.Id, Trigger = SyncTrigger.Manual, CreatedAt = now };
        db.SyncJobs.Add(job);
        if (project.Status != ProjectStatus.Ready)
        {
            project.Status = ProjectStatus.Analyzing;
            project.UpdatedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        scheduler.Enqueue(job.Id);
        return ToResponse(job, projectId);
    }

    public async Task<Result<IReadOnlyList<SyncJobResponse>>> ListAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var jobs = await db.SyncJobs.AsNoTracking()
            .Where(j => j.Repository.ProjectId == projectId)
            .OrderByDescending(j => j.CreatedAt)
            .Take(HistorySize)
            .ToListAsync(cancellationToken);
        return jobs.Select(j => ToResponse(j, projectId)).ToList();
    }

    public async Task<Result<SyncJobResponse>> GetAsync(Guid syncJobId, CancellationToken cancellationToken = default)
    {
        var job = await db.SyncJobs.AsNoTracking().Include(j => j.Repository)
            .SingleOrDefaultAsync(j => j.Id == syncJobId, cancellationToken);
        return job is null ? SyncErrors.NotFound : ToResponse(job, job.Repository.ProjectId);
    }

    private static SyncJobResponse ToResponse(SyncJob job, Guid projectId) => new(
        job.Id,
        projectId,
        job.Trigger.ToString(),
        job.Status.ToString(),
        job.CreatedAt,
        job.StartedAt,
        job.FinishedAt,
        job.ResumeAt,
        job.Error,
        Resources(job.Stats));

    /// <summary>Every resource, in collection order, even before the job writes its progress.</summary>
    private static List<SyncResourceProgress> Resources(string? stats)
    {
        var saved = new Dictionary<string, JsonElement>();
        if (!string.IsNullOrEmpty(stats))
        {
            saved = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(stats) ?? saved;
        }

        return SyncResources.All.Select(name => saved.TryGetValue(name, out var item)
                ? new SyncResourceProgress(
                    name,
                    item.TryGetProperty("status", out var status) ? status.GetString() ?? "Pending" : "Pending",
                    item.TryGetProperty("count", out var count) ? count.GetInt32() : 0)
                : new SyncResourceProgress(name, "Pending", 0))
            .ToList();
    }
}
