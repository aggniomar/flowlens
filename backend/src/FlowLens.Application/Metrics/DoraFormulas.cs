using System.Text.RegularExpressions;

namespace FlowLens.Application.Metrics;

/// <summary>Formulas of the DORA metrics (specification, section 10.3). Pure functions, unit-tested.</summary>
public static partial class DoraFormulas
{
    /// <summary>"production" or "prod", alone or followed by a separator ("production/web"), in any case.</summary>
    public static bool IsProduction(string? environment) => environment is not null && ProductionName().IsMatch(environment);

    /// <summary>
    /// True = deployed, false = failed, null = to ignore (still running, or cancelled).
    /// GitHub turns a successful deployment into "inactive" when a newer one replaces it: it did succeed.
    /// </summary>
    public static bool? Succeeded(string? status) => status switch
    {
        "success" or "inactive" => true,
        "failure" or "failed" or "error" => false,
        _ => null,
    };

    /// <summary>Events per week; a period shorter than a day counts as one day.</summary>
    public static double PerWeek(int count, DateTime start, DateTime end) =>
        count * 7 / Math.Max(1, (end - start).TotalDays);

    /// <summary>
    /// Hours from a failure to the next success of the same group (environment or workflow), for the incidents started
    /// in [since, until[. Failures in a row are one incident, from the first one; an incident still open is not measured.
    /// </summary>
    public static IReadOnlyList<double> RecoveryHours(
        IEnumerable<(string Group, DateTime At, bool Success)> outcomes,
        DateTime? since,
        DateTime until)
    {
        var hours = new List<double>();
        foreach (var group in outcomes.GroupBy(o => o.Group))
        {
            DateTime? failedAt = null;
            foreach (var (_, at, success) in group.OrderBy(o => o.At))
            {
                if (!success)
                {
                    failedAt ??= at;
                }
                else if (failedAt is { } start)
                {
                    if ((since is null || start >= since) && start < until)
                    {
                        hours.Add(ActivityFormulas.Hours(start, at));
                    }

                    failedAt = null;
                }
            }
        }

        return hours;
    }

    /// <summary>A pull request that repairs what was delivered: a revert, a hotfix or a breaking fix ("fix!").</summary>
    public static bool IsRework(string title, string? branch) =>
        Rework().IsMatch(title) || (branch is not null && Rework().IsMatch(branch));

    /// <summary>
    /// Applies the minimum number of events (RG-14): none = UNAVAILABLE with its reason, too few = INSUFFICIENT_DATA,
    /// else the value with its level. A missing value is never shown as 0 (RG-15).
    /// </summary>
    public static DoraMetric Measure(
        string key,
        string unit,
        string basis,
        double? value,
        int events,
        int required,
        string noDataReason,
        Func<double, string>? level)
    {
        if (events == 0 || value is not { } known)
        {
            return new DoraMetric(key, null, unit, "UNAVAILABLE", null, events, required, noDataReason);
        }

        if (events < required)
        {
            return new DoraMetric(key, null, unit, "INSUFFICIENT_DATA", null, events, required, null);
        }

        // One deployment in six months is 0.038 a week: one decimal would show 0.
        var rounded = Math.Round(known, unit == "per_week" ? 3 : 1);
        return new DoraMetric(key, rounded, unit, basis, level?.Invoke(known), events, required, null);
    }

    [GeneratedRegex("^prod(uction)?($|[^a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ProductionName();

    [GeneratedRegex(@"\b(revert|hotfix)|\bfix(\([^)]*\))?!", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Rework();
}
