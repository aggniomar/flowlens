using FlowLens.Application.Common;
using FlowLens.Application.Metrics;
using FlowLens.Application.Projects;
using FlowLens.Domain.Activity;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using static FlowLens.Application.Metrics.ActivityFormulas;

namespace FlowLens.Infrastructure.Metrics;

/// <summary>
/// Activity KPIs (EF-38) over a period [since, until[ (EF-39), computed from what the synchronisation collected.
/// The project and its repository are found through the per-user query filters first; the activity tables have no
/// filter of their own, so they are only ever read by the repository id found that way.
/// Rows are loaded with only the needed columns and computed in memory: simple, testable, fast enough for the MVP.
/// </summary>
public sealed class MetricsService(AppDbContext db, TimeProvider timeProvider) : IMetricsService
{
    /// <summary>A branch without a commit for this long is inactive.</summary>
    private static readonly TimeSpan _inactiveBranchAge = TimeSpan.FromDays(30);

    public async Task<Result<ActivityMetricsResponse>> GetActivityAsync(
        Guid projectId,
        DateTime? since,
        DateTime? until,
        string? timeZone = null,
        CancellationToken cancellationToken = default)
    {
        var period = await OpenAsync(projectId, since, until, cancellationToken);
        if (!period.IsSuccess)
        {
            return period.Error!;
        }

        var (repositoryId, end) = period.Value;
        bool InPeriod(DateTime date) => (since is null || date >= since) && date < end;

        var commits = repositoryId is { } r1
            ? (await db.Commits.AsNoTracking().Where(c => c.RepositoryId == r1 && c.AuthoredAt < end && (since == null || c.AuthoredAt >= since)).ToListAsync(cancellationToken))
            : [];
        var pullRequests = repositoryId is { } r2
            ? await db.PullRequests.AsNoTracking().Where(p => p.RepositoryId == r2).ToListAsync(cancellationToken)
            : [];
        var runs = repositoryId is { } r3
            ? await db.PipelineRuns.AsNoTracking().Where(p => p.RepositoryId == r3 && p.StartedAt < end && (since == null || p.StartedAt >= since)).ToListAsync(cancellationToken)
            : [];
        var issues = repositoryId is { } r4
            ? await db.Issues.AsNoTracking().Where(i => i.RepositoryId == r4).ToListAsync(cancellationToken)
            : [];
        var releases = repositoryId is { } r5
            ? await db.Releases.AsNoTracking().Where(x => x.RepositoryId == r5 && x.PublishedAt < end && (since == null || x.PublishedAt >= since)).ToListAsync(cancellationToken)
            : [];
        var branches = repositoryId is { } r6
            ? await db.Branches.AsNoTracking().Where(b => b.RepositoryId == r6).ToListAsync(cancellationToken)
            : [];

        return new ActivityMetricsResponse(
            projectId,
            since,
            end,
            CommitKpis(commits, Zone(timeZone)),
            ContributorKpis(commits),
            PullRequestKpis(pullRequests, InPeriod),
            new BranchMetrics(branches.Count, branches.Count(b => b.LastCommitAt < end - _inactiveBranchAge)),
            CiKpis(runs),
            IssueKpis(issues, InPeriod),
            ReleaseKpis(releases));
    }

    public async Task<Result<TimeseriesResponse>> GetTimeseriesAsync(
        Guid projectId,
        DateTime? since,
        DateTime? until,
        CancellationToken cancellationToken = default)
    {
        var period = await OpenAsync(projectId, since, until, cancellationToken);
        if (!period.IsSuccess)
        {
            return period.Error!;
        }

        var (repositoryId, end) = period.Value;
        if (repositoryId is not { } id)
        {
            return new TimeseriesResponse([]);
        }

        var commits = await db.Commits.AsNoTracking()
            .Where(c => c.RepositoryId == id && c.AuthoredAt < end && (since == null || c.AuthoredAt >= since))
            .Select(c => new { c.AuthoredAt, c.Additions, c.Deletions })
            .ToListAsync(cancellationToken);
        var merges = await db.PullRequests.AsNoTracking()
            .Where(p => p.RepositoryId == id && p.MergedAt != null && p.MergedAt < end && (since == null || p.MergedAt >= since))
            .Select(p => p.MergedAt!.Value)
            .ToListAsync(cancellationToken);
        var runs = await db.PipelineRuns.AsNoTracking()
            .Where(p => p.RepositoryId == id && p.StartedAt < end && (since == null || p.StartedAt >= since))
            .Select(p => p.StartedAt)
            .ToListAsync(cancellationToken);

        var dates = commits.Select(c => c.AuthoredAt).Concat(merges).Concat(runs).ToList();
        if (since is null && dates.Count == 0)
        {
            return new TimeseriesResponse([]);
        }

        // One point per week, empty weeks included, so the charts show the gaps.
        var first = WeekStart(since ?? dates.Min());
        var last = WeekStart(end);
        var commitsByWeek = commits.GroupBy(c => WeekStart(c.AuthoredAt)).ToDictionary(g => g.Key);
        var mergesByWeek = merges.GroupBy(WeekStart).ToDictionary(g => g.Key, g => g.Count());
        var runsByWeek = runs.GroupBy(WeekStart).ToDictionary(g => g.Key, g => g.Count());

        var points = new List<TimeseriesPoint>();
        for (var week = first; week <= last; week = week.AddDays(7))
        {
            var weekCommits = commitsByWeek.GetValueOrDefault(week);
            points.Add(new TimeseriesPoint(
                week,
                weekCommits?.Count() ?? 0,
                weekCommits?.Sum(c => c.Additions) ?? 0,
                weekCommits?.Sum(c => c.Deletions) ?? 0,
                mergesByWeek.GetValueOrDefault(week),
                runsByWeek.GetValueOrDefault(week)));
        }

        return new TimeseriesResponse(points);
    }

    /// <summary>Checks the period and the project; returns its repository id (null when none is linked yet) and the end date.</summary>
    private async Task<Result<(Guid? RepositoryId, DateTime End)>> OpenAsync(
        Guid projectId,
        DateTime? since,
        DateTime? until,
        CancellationToken cancellationToken)
    {
        var end = until ?? timeProvider.GetUtcNow().UtcDateTime;
        if (since is not null && since >= end)
        {
            return MetricsErrors.InvalidPeriod;
        }

        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
        {
            return ProjectErrors.NotFound;
        }

        var repositoryId = await db.Repositories
            .Where(r => r.ProjectId == projectId)
            .Select(r => (Guid?)r.Id)
            .SingleOrDefaultAsync(cancellationToken);
        return (repositoryId, end);
    }

    private static TimeZoneInfo Zone(string? id) =>
        !string.IsNullOrWhiteSpace(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.Utc;

    /// <summary>Merge commits count as commits, but carry no lines: they are left out of the average size.</summary>
    private static CommitMetrics CommitKpis(List<Commit> commits, TimeZoneInfo zone) => new(
        commits.Count,
        Math.Round(commits.Where(c => !c.IsMerge).Select(c => (double)(c.Additions + c.Deletions)).DefaultIfEmpty(0).Average(), 1),
        commits.Sum(c => c.Additions),
        commits.Sum(c => c.Deletions),
        commits
            .Select(c => TimeZoneInfo.ConvertTimeFromUtc(c.AuthoredAt, zone))
            .GroupBy(at => (Day: MondayBasedDay(at.DayOfWeek), at.Hour))
            .Select(g => new HeatmapCell(g.Key.Day, g.Key.Hour, g.Count()))
            .OrderBy(c => c.DayOfWeek).ThenBy(c => c.Hour)
            .ToList());

    /// <summary>An author is the provider account when known (GitHub), else the name written in the commit (GitLab).</summary>
    private static ContributorMetrics ContributorKpis(List<Commit> commits)
    {
        var perAuthor = commits
            .GroupBy(c => c.AuthorLogin ?? c.AuthorName ?? "inconnu")
            .Select(g => (Author: g.Key, Commits: g.Count()))
            .OrderByDescending(a => a.Commits).ThenBy(a => a.Author, StringComparer.Ordinal)
            .ToList();
        var counts = perAuthor.Select(a => a.Commits).ToList();

        return new ContributorMetrics(
            perAuthor.Count,
            perAuthor.Select(a => new ContributorShare(a.Author, a.Commits, Percent(a.Commits, commits.Count))).ToList(),
            TopShare(counts),
            BusFactor(counts),
            commits.Select(c => c.AuthoredAt.Date).Distinct().Count());
    }

    private static PullRequestMetrics PullRequestKpis(List<PullRequest> pullRequests, Func<DateTime, bool> inPeriod)
    {
        var opened = pullRequests.Where(p => inPeriod(p.CreatedAt)).ToList();
        var merged = pullRequests.Where(p => p.MergedAt is { } m && inPeriod(m)).ToList();
        var reviewed = merged.Where(p => p.FirstReviewAt is not null).ToList();
        var sizes = merged.Select(p => SizeBucket(p.Additions + p.Deletions)).ToList();

        return new PullRequestMetrics(
            opened.Count,
            new PullRequestOutcomes(opened.Count(p => p.State == "Merged"), opened.Count(p => p.State == "Closed"), opened.Count(p => p.State == "Open")),
            merged.Count,
            pullRequests.Count(p => p.MergedAt is null && p.ClosedAt is { } c && inPeriod(c)),
            pullRequests.Count(p => p.State == "Open"),
            Round(Median(merged.Select(p => Hours(p.CreatedAt, p.MergedAt!.Value)))),
            Round(Median(opened
                .Where(p => p.FirstReviewAt is not null)
                .Select(p => Hours(p.CreatedAt, p.FirstReviewAt!.Value)))),
            Round(Median(reviewed.Select(p => Hours(p.FirstReviewAt!.Value, p.MergedAt!.Value)))),
            Round(Median(merged.Select(p => (double)(p.Additions + p.Deletions)))),
            new SizeBuckets(sizes.Count(s => s == "S"), sizes.Count(s => s == "M"), sizes.Count(s => s == "L"), sizes.Count(s => s == "XL")),
            merged.Count == 0 ? null : Percent(merged.Count - reviewed.Count, merged.Count));
    }

    private static CiMetrics CiKpis(List<PipelineRun> runs)
    {
        var successes = runs.Count(r => r.Conclusion == "success");
        var failures = runs.Count(r => r.Conclusion == "failure");
        return new CiMetrics(
            runs.Count,
            successes + failures == 0 ? null : Percent(successes, successes + failures),
            Round(Median(runs.Where(r => r.FinishedAt is not null).Select(r => (r.FinishedAt!.Value - r.StartedAt).TotalMinutes))));
    }

    private static IssueMetrics IssueKpis(List<Issue> issues, Func<DateTime, bool> inPeriod)
    {
        var closed = issues.Where(i => i.ClosedAt is { } c && inPeriod(c)).ToList();
        return new IssueMetrics(
            issues.Count(i => inPeriod(i.CreatedAt)),
            closed.Count,
            Round(Median(closed.Select(i => Hours(i.CreatedAt, i.ClosedAt!.Value)))),
            issues.Count(i => i.State == "Open" && IsBug(i.Labels)));
    }

    private static bool IsBug(string? labels) =>
        labels?.Split(',').Any(l => l.Trim().Equals("bug", StringComparison.OrdinalIgnoreCase)) == true;

    private static ReleaseMetrics ReleaseKpis(List<Release> releases)
    {
        var dates = releases.Select(r => r.PublishedAt).Order().ToList();
        var intervals = dates.Zip(dates.Skip(1), (a, b) => (b - a).TotalDays);
        return new ReleaseMetrics(dates.Count, Round(Median(intervals)));
    }
}
