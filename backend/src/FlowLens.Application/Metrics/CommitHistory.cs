namespace FlowLens.Application.Metrics;

/// <summary>A commit and the commits it follows.</summary>
public sealed record CommitNode(string Sha, IReadOnlyList<string> Parents, DateTime AuthoredAt, bool IsMerge);

/// <summary>
/// Finds which commits each deployment delivered, by following the parents of the deployed commit back to what was
/// already online. Dates alone would be wrong: a branch written before a deployment can be merged after it.
/// </summary>
public static class CommitHistory
{
    /// <summary>
    /// Hours between writing a commit and deploying it, for the commits delivered in [since, until[.
    /// The first deployment is only the starting point: it would count the project's whole past.
    /// </summary>
    public static IReadOnlyList<double> LeadTimes(
        IEnumerable<CommitNode> commits,
        IEnumerable<(string? Sha, DateTime At)> deployments,
        DateTime? since,
        DateTime until)
    {
        var bySha = commits.ToDictionary(c => c.Sha);
        var online = new HashSet<string>();
        var hours = new List<double>();
        var started = false;

        foreach (var (sha, at) in deployments.Where(d => d.At < until).OrderBy(d => d.At))
        {
            // Not on the collected branch: its content is unknown.
            if (sha is null || !bySha.ContainsKey(sha))
            {
                continue;
            }

            var delivered = Deliver(sha, bySha, online);
            if (started && (since is null || at >= since))
            {
                // A computer with a wrong clock can date a commit after its deployment: never a negative delay.
                hours.AddRange(delivered.Where(c => !c.IsMerge).Select(c => Math.Max(0, ActivityFormulas.Hours(c.AuthoredAt, at))));
            }

            started = true;
        }

        return hours;
    }

    /// <summary>The commits reachable from the sha that were not online yet; they are online afterwards.</summary>
    private static List<CommitNode> Deliver(string sha, Dictionary<string, CommitNode> bySha, HashSet<string> online)
    {
        var delivered = new List<CommitNode>();

        // A stack instead of recursion: a long history would overflow the call stack.
        var toVisit = new Stack<string>([sha]);
        while (toVisit.TryPop(out var current))
        {
            if (!bySha.TryGetValue(current, out var commit) || !online.Add(current))
            {
                continue;
            }

            delivered.Add(commit);
            foreach (var parent in commit.Parents)
            {
                toVisit.Push(parent);
            }
        }

        return delivered;
    }
}
