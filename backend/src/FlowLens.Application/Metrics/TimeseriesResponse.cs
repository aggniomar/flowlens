namespace FlowLens.Application.Metrics;

/// <summary>Séries hebdomadaires pour les graphiques. WeekStart = lundi 00:00 UTC.</summary>
public sealed record TimeseriesResponse(IReadOnlyList<TimeseriesPoint> Points);

public sealed record TimeseriesPoint(DateTime WeekStart, int Commits, int Additions, int Deletions, int MergedPullRequests, int Pipelines);
