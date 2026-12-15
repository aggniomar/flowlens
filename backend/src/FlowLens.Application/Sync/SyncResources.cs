namespace FlowLens.Application.Sync;

/// <summary>The resources collected by a synchronisation, in the order they are collected.</summary>
public static class SyncResources
{
    public const string Commits = "commits";
    public const string PullRequests = "pullRequests";
    public const string Pipelines = "pipelines";
    public const string Deployments = "deployments";
    public const string Releases = "releases";
    public const string Issues = "issues";
    public const string Branches = "branches";

    public static IReadOnlyList<string> All { get; } = [Commits, PullRequests, Pipelines, Deployments, Releases, Issues, Branches];
}

/// <summary>Progress of one resource in a job. Status: Pending, Running, Succeeded or Failed.</summary>
public sealed record SyncResourceProgress(string Name, string Status, int Count);
