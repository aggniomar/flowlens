namespace FlowLens.Application.Metrics;

/// <summary>
/// The five DORA metrics of a project for a period.
/// DeploymentSource: DEPLOYMENTS, RELEASES, PIPELINES or UNAVAILABLE.
/// </summary>
public sealed record DoraMetricsResponse(Guid ProjectId, DateTime? From, DateTime To, string DeploymentSource, IReadOnlyList<DoraMetric> Metrics);

/// <summary>
/// One metric. Basis (RG-16): DIRECT, PROXY, INSUFFICIENT_DATA or UNAVAILABLE; Value is null for the last two, never 0 (RG-15).
/// Events out of Required tells how much data there is (RG-14); Reason explains an UNAVAILABLE metric.
/// </summary>
public sealed record DoraMetric(string Key, double? Value, string Unit, string Basis, string? Level, int Events, int Required, string? Reason);
