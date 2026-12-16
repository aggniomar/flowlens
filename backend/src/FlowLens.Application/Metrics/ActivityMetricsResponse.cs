namespace FlowLens.Application.Metrics;

/// <summary>KPI d'activité d'un projet sur une période (EF-38, EF-39). Les durées médianes sont null quand il n'y a aucune donnée.</summary>
public sealed record ActivityMetricsResponse(
    Guid ProjectId,
    DateTime? From,
    DateTime To,
    CommitMetrics Commits,
    ContributorMetrics Contributors,
    PullRequestMetrics PullRequests,
    BranchMetrics Branches,
    CiMetrics Ci,
    IssueMetrics Issues,
    ReleaseMetrics Releases);

public sealed record CommitMetrics(int Total, double AverageSize, int Additions, int Deletions, IReadOnlyList<HeatmapCell> Heatmap);

/// <summary>DayOfWeek : 0 = lundi … 6 = dimanche. Hour : 0 à 23, en UTC.</summary>
public sealed record HeatmapCell(int DayOfWeek, int Hour, int Count);

public sealed record ContributorMetrics(int Active, IReadOnlyList<ContributorShare> Distribution, double? TopShare, int BusFactor, int ActiveDays);

public sealed record ContributorShare(string Author, int Commits, double Share);

public sealed record PullRequestMetrics(
    int Opened,
    int Merged,
    int ClosedWithoutMerge,
    int OpenNow,
    double? CycleTimeHours,
    double? TimeToFirstReviewHours,
    double? ReviewToMergeHours,
    double? MedianSize,
    SizeBuckets Sizes,
    double? MergedWithoutReviewRate);

public sealed record SizeBuckets(int S, int M, int L, int Xl);

public sealed record BranchMetrics(int Total, int Inactive);

public sealed record CiMetrics(int Runs, double? SuccessRate, double? MedianDurationMinutes);

public sealed record IssueMetrics(int Opened, int Closed, double? ResolutionHours, int OpenBugs);

public sealed record ReleaseMetrics(int Count, double? MedianIntervalDays);
