using FlowLens.Application.Common;
using FlowLens.Application.Metrics;
using FlowLens.Application.Projects;
using FlowLens.Domain.Activity;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using static FlowLens.Application.Metrics.ActivityFormulas;
using static FlowLens.Application.Metrics.DoraFormulas;

namespace FlowLens.Infrastructure.Metrics;

/// <summary>
/// DORA metrics (EF-37) over a period [since, until[: reads what the synchronisation collected, chooses how the
/// repository delivers (deployments, else releases, else pipelines), then applies the formulas.
/// The design and its reasons are in docs/07-conception-dora.md.
/// </summary>
public sealed class DoraMetricsService(AppDbContext db, IMemoryCache cache, IOptions<DoraLevels> levels, TimeProvider timeProvider) : IDoraMetricsService
{
    private const string Direct = "DIRECT";
    private const string Proxy = "PROXY";

    /// <summary>RG-14: a median needs 3 events, a rate needs 5.</summary>
    private const int MedianMinimum = 3;
    private const int RateMinimum = 5;

    private const string NoDeployment = "Aucun déploiement sur la période";
    private const string NoPullRequest = "Aucune PR fusionnée sur la période";
    private const string NoPipeline = "Aucun pipeline CI détecté";

    private static readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(5);

    private sealed record CacheKey(Guid RepositoryId, DateTime? LastSyncedAt, DateTime? Since, DateTime End);

    private sealed record Period(DateTime? Since, DateTime End)
    {
        public bool Contains(DateTime date) => (Since is null || date >= Since) && date < End;
    }

    /// <summary>A finished delivery attempt: a production deployment, or a pipeline of the default branch.</summary>
    private sealed record Outcome(string Group, DateTime At, bool Success);

    private sealed record Source(string Name, IReadOnlyList<DateTime> Deliveries);

    public async Task<Result<DoraMetricsResponse>> GetAsync(
        Guid projectId,
        DateTime? since,
        DateTime? until,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (since is not null && since >= (until ?? now))
        {
            return MetricsErrors.InvalidPeriod;
        }

        // The per-user filter runs before the cache is read: a cached answer is never given to someone else.
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        // The site sends the exact time, new on every call: without rounding the cache would never be used.
        // The period only gets wider, so nothing that was just collected is left out.
        var end = until is { } u && u < now ? u : now;
        var period = new Period(since is { } s ? Floor(s) : null, Ceiling(end));

        var repository = await db.Repositories.AsNoTracking()
            .Where(r => r.ProjectId == projectId)
            .Select(r => new { r.Id, r.DefaultBranch, r.LastSyncedAt })
            .SingleOrDefaultAsync(cancellationToken);
        if (repository is null)
        {
            return Compute(projectId, period, new Source("UNAVAILABLE", []), [], [], [], []);
        }

        // A finished sync changes LastSyncedAt, so the answers computed before it are not used any more.
        var key = new CacheKey(repository.Id, repository.LastSyncedAt, period.Since, period.End);
        if (cache.TryGetValue(key, out DoraMetricsResponse? cached) && cached is not null)
        {
            return cached;
        }

        var response = await LoadAsync(projectId, repository.Id, repository.DefaultBranch, period, cancellationToken);
        cache.Set(key, response, _cacheDuration);
        return response;
    }

    private async Task<DoraMetricsResponse> LoadAsync(Guid projectId, Guid repositoryId, string? defaultBranch, Period period, CancellationToken cancellationToken)
    {
        var commits = await db.Commits.AsNoTracking()
            .Where(c => c.RepositoryId == repositoryId)
            .Select(c => new Commit { Sha = c.Sha, ParentShas = c.ParentShas, AuthoredAt = c.AuthoredAt, IsMerge = c.IsMerge })
            .ToListAsync(cancellationToken);
        var deployments = (await db.Deployments.AsNoTracking().Where(d => d.RepositoryId == repositoryId).ToListAsync(cancellationToken))
            .Where(d => IsProduction(d.Environment) && Succeeded(d.Status) is not null)
            .ToList();
        var pullRequests = await db.PullRequests.AsNoTracking()
            .Where(p => p.RepositoryId == repositoryId && p.MergedAt != null && (defaultBranch == null || p.TargetBranch == defaultBranch))
            .ToListAsync(cancellationToken);

        var delivered = deployments.Where(d => Succeeded(d.Status) == true).Select(d => d.CreatedAt).ToList();
        if (delivered.Count > 0)
        {
            return Compute(projectId, period, new Source("DEPLOYMENTS", delivered), commits, deployments, [], pullRequests);
        }

        var pipelines = await db.PipelineRuns.AsNoTracking()
            .Where(p => p.RepositoryId == repositoryId
                && (defaultBranch == null || p.Branch == defaultBranch)
                && (p.Conclusion == "success" || p.Conclusion == "failure"))
            .ToListAsync(cancellationToken);
        var releases = await db.Releases.AsNoTracking()
            .Where(r => r.RepositoryId == repositoryId && !r.IsPrerelease)
            .Select(r => r.PublishedAt)
            .ToListAsync(cancellationToken);
        var deliveryRuns = pipelines.Where(p => p.Conclusion == "success" && IsDelivery(p.Name)).Select(EndOf).ToList();

        var source = releases.Count > 0 ? new Source("RELEASES", releases)
            : deliveryRuns.Count > 0 ? new Source("PIPELINES", deliveryRuns)
            : new Source("UNAVAILABLE", []);
        return Compute(projectId, period, source, commits, [], pipelines, pullRequests);
    }

    private DoraMetricsResponse Compute(
        Guid projectId,
        Period period,
        Source source,
        List<Commit> commits,
        List<Deployment> deployments,
        List<PipelineRun> pipelines,
        List<PullRequest> pullRequests)
    {
        var direct = source.Name == "DEPLOYMENTS";
        var basis = direct ? Direct : Proxy;
        var outcomes = direct
            ? deployments.Select(d => new Outcome(d.Environment, d.CreatedAt, Succeeded(d.Status) == true)).ToList()
            : pipelines.Select(p => new Outcome(p.Name ?? string.Empty, EndOf(p), p.Conclusion == "success")).ToList();
        var merged = pullRequests.Where(p => period.Contains(p.MergedAt!.Value)).ToList();

        return new DoraMetricsResponse(projectId, period.Since, period.End, source.Name,
        [
            Frequency(source, basis, commits, period),
            direct ? DirectLeadTime(commits, deployments, period) : ProxyLeadTime(merged),
            FailureRate(outcomes.Where(o => period.Contains(o.At)).ToList(), basis),
            RecoveryTime(outcomes, basis, period),
            ReworkRate(merged),
        ]);
    }

    private DoraMetric Frequency(Source source, string basis, List<Commit> commits, Period period)
    {
        var count = source.Deliveries.Count(period.Contains);
        var reason = source.Name == "UNAVAILABLE" ? "Aucun déploiement, release ni pipeline de livraison trouvé" : NoDeployment;

        // A repository cannot deliver before it exists: a 10-day-old project is not divided by 30 days.
        var born = commits.Select(c => c.AuthoredAt).Concat(source.Deliveries).DefaultIfEmpty(period.End).Min();
        var start = period.Since is { } since && since > born ? since : born;
        return Measure("deploymentFrequency", "per_week", basis, PerWeek(count, start, period.End), count, 1, reason, levels.Value.Frequency);
    }

    private DoraMetric DirectLeadTime(List<Commit> commits, List<Deployment> deployments, Period period)
    {
        var delivered = deployments.Where(d => Succeeded(d.Status) == true).OrderBy(d => d.CreatedAt).ToList();
        // Collected before the parents were stored. Only the latest known version is looked at: commits abandoned by a
        // forced push are never listed again and would ask for a new analysis for ever.
        var bySha = commits.ToDictionary(c => c.Sha);
        var latest = delivered.Select(d => d.Sha is null ? null : bySha.GetValueOrDefault(d.Sha)).LastOrDefault(c => c is not null);
        if (latest is { ParentShas: null })
        {
            return LeadTime([], Direct, "Relancez une analyse pour calculer ce délai");
        }

        var hours = CommitHistory.LeadTimes(
            commits.Select(c => new CommitNode(c.Sha, c.ParentShas?.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? [], c.AuthoredAt, c.IsMerge)),
            delivered.Select(d => (d.Sha, d.CreatedAt)),
            period.Since,
            period.End);
        return LeadTime(hours, Direct, "Aucun commit livré sur la période");
    }

    private DoraMetric ProxyLeadTime(List<PullRequest> merged) =>
        LeadTime(
            merged.Where(p => p.FirstCommitAt is not null).Select(p => Math.Max(0, Hours(p.FirstCommitAt!.Value, p.MergedAt!.Value))).ToList(),
            Proxy,
            NoPullRequest);

    private DoraMetric LeadTime(IReadOnlyList<double> hours, string basis, string reason) =>
        Measure("changeLeadTime", "hours", basis, Median(hours), hours.Count, MedianMinimum, reason, levels.Value.LeadTime);

    private DoraMetric FailureRate(List<Outcome> finished, string basis) =>
        Measure(
            "changeFailureRate",
            "percent",
            basis,
            finished.Count == 0 ? null : 100.0 * finished.Count(o => !o.Success) / finished.Count,
            finished.Count,
            RateMinimum,
            basis == Direct ? NoDeployment : NoPipeline,
            levels.Value.FailureRate);

    private DoraMetric RecoveryTime(List<Outcome> outcomes, string basis, Period period)
    {
        var hours = RecoveryHours(outcomes.Select(o => (o.Group, o.At, o.Success)), period.Since, period.End);
        var inPeriod = outcomes.Where(o => period.Contains(o.At)).ToList();
        var reason = inPeriod.Count == 0 ? (basis == Direct ? NoDeployment : NoPipeline)
            : inPeriod.All(o => o.Success) ? "Aucun échec sur la période"
            : "Aucun échec réparé sur la période";
        return Measure("failedDeploymentRecoveryTime", "hours", basis, Median(hours), hours.Count, MedianMinimum, reason, levels.Value.Recovery);
    }

    /// <summary>Always a proxy: nothing tells that a deployment was an urgent repair. The specification gives it no level.</summary>
    private static DoraMetric ReworkRate(List<PullRequest> merged) =>
        Measure(
            "deploymentReworkRate",
            "percent",
            Proxy,
            merged.Count == 0 ? null : 100.0 * merged.Count(p => IsRework(p.Title, p.SourceBranch)) / merged.Count,
            merged.Count,
            RateMinimum,
            NoPullRequest,
            level: null);

    private static bool IsDelivery(string? pipeline) =>
        pipeline is not null
        && (pipeline.Contains("deploy", StringComparison.OrdinalIgnoreCase) || pipeline.Contains("release", StringComparison.OrdinalIgnoreCase));

    private static DateTime EndOf(PipelineRun run) => run.FinishedAt ?? run.StartedAt;

    private static DateTime Floor(DateTime date) => new(date.Ticks - (date.Ticks % _cacheDuration.Ticks), DateTimeKind.Utc);

    private static DateTime Ceiling(DateTime date) => Floor(date.AddTicks(_cacheDuration.Ticks - 1));
}
