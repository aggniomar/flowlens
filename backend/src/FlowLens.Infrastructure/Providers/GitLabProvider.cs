using System.Runtime.CompilerServices;
using System.Text.Json;
using FlowLens.Application.Providers;
using FlowLens.Domain.Repositories;

namespace FlowLens.Infrastructure.Providers;

/// <summary>GitLab.com and self-hosted GitLab (REST API v4). Projects may sit in nested subgroups.</summary>
public sealed class GitLabProvider(IHttpClientFactory httpClientFactory) : GitProviderBase(httpClientFactory)
{
    /// <summary>GitLab access level "Maintainer": needed to create a webhook.</summary>
    private const int MaintainerAccessLevel = 40;

    public override GitProvider Type => GitProvider.GitLab;

    public override async Task<ProviderIdentity> ValidateTokenAsync(RepositoryLocator repository, string token, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new Uri(ApiBase(repository), "user"), token, cancellationToken)
            ?? throw new ProviderException(ProviderErrorKind.Unauthorized, "GitLab refused the token");
        using var json = await ReadJsonAsync(response, cancellationToken);
        return new ProviderIdentity(GetString(json.RootElement, "username") ?? "?");
    }

    public override async Task<RemoteRepository?> GetRepositoryAsync(RepositoryLocator repository, string? token, CancellationToken cancellationToken = default)
    {
        // "group/sub/app" is one URL segment for GitLab: group%2Fsub%2Fapp.
        var url = new Uri(ApiBase(repository), $"projects/{Uri.EscapeDataString(repository.Path)}");
        using var response = await SendAsync(url, token, cancellationToken);
        if (response is null)
        {
            return null;
        }

        using var json = await ReadJsonAsync(response, cancellationToken);
        var root = json.RootElement;

        return new RemoteRepository(
            GetId(root),
            GetString(root, "path_with_namespace") ?? repository.Path,
            GetString(root, "web_url") ?? $"https://{repository.Host}/{repository.Path}",
            GetString(root, "default_branch"),
            GetString(root, "visibility") != "public",
            AccessLevel(root) >= MaintainerAccessLevel);
    }

    public override async IAsyncEnumerable<RemoteCommit> GetCommitsAsync(
        RepositoryAccess repository,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var branch = repository.DefaultBranch is { } b ? $"&ref_name={Uri.EscapeDataString(b)}" : "";
        var url = Url(repository, $"repository/commits?with_stats=true&per_page=100{branch}");
        await foreach (var item in GetAllAsync(url, repository.Token, cancellationToken: cancellationToken))
        {
            // GitLab gives no account name for a commit author, only a name and an e-mail (never stored).
            yield return new RemoteCommit(
                GetText(item, "id") ?? string.Empty,
                AuthorLogin: null,
                GetText(item, "author_name"),
                GetDate(item, "authored_date") ?? GetDate(item, "created_at") ?? DateTime.UnixEpoch,
                Parents: Get(item, "parent_ids") is { ValueKind: System.Text.Json.JsonValueKind.Array } parents
                    ? parents.EnumerateArray().Select(p => p.GetString() ?? string.Empty).ToList()
                    : null,
                GetInt(item, "stats", "additions"),
                GetInt(item, "stats", "deletions"));
        }
    }

    /// <summary>Never needed: the commit list already carries the stats (<c>with_stats=true</c>).</summary>
    public override Task<CommitStats?> GetCommitStatsAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default) =>
        Task.FromResult<CommitStats?>(null);

    /// <summary>Never needed: the branch list already carries the date.</summary>
    public override Task<DateTime?> GetCommitDateAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default) =>
        Task.FromResult<DateTime?>(null);

    public override async IAsyncEnumerable<RemotePullRequest> GetPullRequestsAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var url = Url(repository, $"merge_requests?state=all&scope=all&order_by=updated_at&sort=desc&per_page=100{Since("updated_after", since)}");
        await foreach (var item in GetAllAsync(url, repository.Token, cancellationToken: cancellationToken))
        {
            var updatedAt = GetDate(item, "updated_at") ?? DateTime.UnixEpoch;
            yield return new RemotePullRequest(
                GetInt(item, "iid"),
                GetText(item, "title") ?? string.Empty,
                GetText(item, "state") switch { "merged" => "Merged", "opened" => "Open", _ => "Closed" },
                GetText(item, "source_branch"),
                GetText(item, "target_branch"),
                GetText(item, "author", "username"),
                GetDate(item, "created_at") ?? updatedAt,
                updatedAt,
                GetDate(item, "merged_at"),
                GetDate(item, "closed_at"));
        }
    }

    public override async Task<RemotePullRequestDetails> GetPullRequestDetailsAsync(RepositoryAccess repository, int number, CancellationToken cancellationToken = default)
    {
        var mergeRequest = $"merge_requests/{number}";

        // Commits come newest first: the oldest date is the first commit.
        DateTime? firstCommitAt = null;
        await foreach (var commit in GetAllAsync(Url(repository, $"{mergeRequest}/commits?per_page=100"), repository.Token, cancellationToken: cancellationToken))
        {
            var date = GetDate(commit, "authored_date") ?? GetDate(commit, "created_at");
            if (date < firstCommitAt || firstCommitAt is null)
            {
                firstCommitAt = date;
            }
        }

        // Size: the "+" and "-" lines of the diffs (the merge request itself only gives a number of files).
        int additions = 0, deletions = 0;
        await foreach (var diff in GetAllAsync(Url(repository, $"{mergeRequest}/diffs?per_page=100"), repository.Token, cancellationToken: cancellationToken))
        {
            foreach (var line in (GetText(diff, "diff") ?? string.Empty).Split('\n'))
            {
                if (line.StartsWith('+') && !line.StartsWith("+++", StringComparison.Ordinal))
                {
                    additions++;
                }
                else if (line.StartsWith('-') && !line.StartsWith("---", StringComparison.Ordinal))
                {
                    deletions++;
                }
            }
        }

        // Approvals carry no date in the approvals API; the system note "approved this merge request" does.
        var reviews = new List<RemoteReview>();
        await foreach (var note in GetAllAsync(Url(repository, $"{mergeRequest}/notes?sort=asc&per_page=100"), repository.Token, cancellationToken: cancellationToken))
        {
            if (Get(note, "system")?.GetBoolean() == true
                && GetText(note, "body") == "approved this merge request"
                && GetDate(note, "created_at") is { } approvedAt)
            {
                reviews.Add(new RemoteReview(GetId(note), GetText(note, "author", "username"), "APPROVED", approvedAt));
            }
        }

        return new RemotePullRequestDetails(additions, deletions, firstCommitAt, reviews);
    }

    public override async IAsyncEnumerable<RemotePipelineRun> GetPipelineRunsAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var url = Url(repository, $"pipelines?per_page=100{Since("updated_after", since)}");
        await foreach (var item in GetAllAsync(url, repository.Token, cancellationToken: cancellationToken))
        {
            var conclusion = NormalizeConclusion(GetText(item, "status"));
            yield return new RemotePipelineRun(
                GetId(item),
                GetText(item, "name"),
                GetText(item, "ref"),
                conclusion,
                GetDate(item, "created_at") ?? DateTime.UnixEpoch,
                conclusion is null ? null : GetDate(item, "updated_at"));
        }
    }

    public override async IAsyncEnumerable<RemoteDeployment> GetDeploymentsAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var url = Url(repository, $"deployments?order_by=updated_at&sort=desc&per_page=100{Since("updated_after", since)}");
        await foreach (var item in GetAllAsync(url, repository.Token, cancellationToken: cancellationToken))
        {
            yield return new RemoteDeployment(
                GetId(item),
                GetText(item, "environment", "name") ?? "production",
                GetText(item, "status"),
                GetText(item, "sha"),
                GetDate(item, "created_at") ?? DateTime.UnixEpoch);
        }
    }

    public override async IAsyncEnumerable<RemoteRelease> GetReleasesAsync(
        RepositoryAccess repository,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetAllAsync(Url(repository, "releases?per_page=100"), repository.Token, cancellationToken: cancellationToken))
        {
            if (GetText(item, "tag_name") is { } tag && (GetDate(item, "released_at") ?? GetDate(item, "created_at")) is { } releasedAt)
            {
                yield return new RemoteRelease(tag, Get(item, "upcoming_release")?.GetBoolean() ?? false, releasedAt);
            }
        }
    }

    public override async IAsyncEnumerable<RemoteIssue> GetIssuesAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var url = Url(repository, $"issues?scope=all&per_page=100{Since("updated_after", since)}");
        await foreach (var item in GetAllAsync(url, repository.Token, cancellationToken: cancellationToken))
        {
            var labels = Get(item, "labels") is { ValueKind: JsonValueKind.Array } array
                ? string.Join(',', array.EnumerateArray().Where(l => l.ValueKind == JsonValueKind.String).Select(l => l.GetString()))
                : null;
            yield return new RemoteIssue(
                GetInt(item, "iid"),
                GetText(item, "state") == "opened" ? "Open" : "Closed",
                string.IsNullOrEmpty(labels) ? null : labels,
                GetDate(item, "created_at") ?? DateTime.UnixEpoch,
                GetDate(item, "closed_at"));
        }
    }

    public override async IAsyncEnumerable<RemoteBranch> GetBranchesAsync(
        RepositoryAccess repository,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetAllAsync(Url(repository, "repository/branches?per_page=100"), repository.Token, cancellationToken: cancellationToken))
        {
            yield return new RemoteBranch(GetText(item, "name") ?? string.Empty, GetText(item, "commit", "id"), GetDate(item, "commit", "committed_date"));
        }
    }

    protected override void Authenticate(HttpRequestMessage request, string token) =>
        request.Headers.Add("PRIVATE-TOKEN", token);

    protected override Uri? NextPage(HttpResponseMessage response, Uri current) =>
        ProviderPaging.NextFromGitLabHeader(response, current);

    private static Uri ApiBase(RepositoryLocator repository) => new($"https://{repository.Host}/api/v4/");

    /// <summary>Collection calls use the project id: shorter, and it survives renames.</summary>
    private static Uri Url(RepositoryAccess repository, string relative) =>
        new(ApiBase(repository.Locator), $"projects/{repository.ExternalId}/{relative}");

    private static string Since(string parameter, DateTime? since) => since is { } s ? $"&{parameter}={Iso(s)}" : "";

    /// <summary>The user's role on the project, directly or through its group.</summary>
    private static int AccessLevel(JsonElement root)
    {
        if (!root.TryGetProperty("permissions", out var permissions))
        {
            return 0;
        }

        var level = 0;
        foreach (var name in new[] { "project_access", "group_access" })
        {
            if (permissions.TryGetProperty(name, out var access)
                && access.ValueKind == JsonValueKind.Object
                && access.TryGetProperty("access_level", out var value))
            {
                level = Math.Max(level, value.GetInt32());
            }
        }

        return level;
    }
}
