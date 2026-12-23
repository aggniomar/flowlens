using System.Runtime.CompilerServices;
using FlowLens.Application.Providers;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace FlowLens.Infrastructure.Providers;

/// <summary>GitHub.com and GitHub Enterprise Server (REST API v3).</summary>
public sealed class GitHubProvider(IHttpClientFactory httpClientFactory, IOptions<GitHubOptions> options)
    : GitProviderBase(httpClientFactory)
{
    public override GitProvider Type => GitProvider.GitHub;

    public override async Task<ProviderIdentity> ValidateTokenAsync(RepositoryLocator repository, string token, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new Uri(ApiBase(repository), "user"), token, cancellationToken)
            ?? throw new ProviderException(ProviderErrorKind.Unauthorized, "GitHub refused the token");
        using var json = await ReadJsonAsync(response, cancellationToken);
        return new ProviderIdentity(GetString(json.RootElement, "login") ?? "?");
    }

    public override async Task<RemoteRepository?> GetRepositoryAsync(RepositoryLocator repository, string? token, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(new Uri(ApiBase(repository), $"repos/{repository.Path}"), TokenFor(repository, token), cancellationToken);
        if (response is null)
        {
            return null;
        }

        using var json = await ReadJsonAsync(response, cancellationToken);
        var root = json.RootElement;
        var isAdmin = root.TryGetProperty("permissions", out var permissions)
            && permissions.TryGetProperty("admin", out var admin) && admin.GetBoolean();

        return new RemoteRepository(
            GetId(root),
            GetString(root, "full_name") ?? repository.Path,
            GetString(root, "html_url") ?? $"https://{repository.Host}/{repository.Path}",
            GetString(root, "default_branch"),
            !root.TryGetProperty("private", out var isPrivate) || isPrivate.GetBoolean(),
            isAdmin);
    }

    public override async IAsyncEnumerable<RemoteCommit> GetCommitsAsync(
        RepositoryAccess repository,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetAllAsync(Url(repository, $"commits?per_page=100{Branch(repository)}"), Token(repository), cancellationToken: cancellationToken))
        {
            // The list has no line counts: GetCommitStatsAsync reads them for new commits only.
            yield return new RemoteCommit(
                GetText(item, "sha") ?? string.Empty,
                GetText(item, "author", "login"),
                GetText(item, "commit", "author", "name"),
                GetDate(item, "commit", "author", "date") ?? DateTime.UnixEpoch,
                Parents: Get(item, "parents") is { ValueKind: System.Text.Json.JsonValueKind.Array } parents
                    ? parents.EnumerateArray().Select(p => GetText(p, "sha") ?? string.Empty).ToList()
                    : null,
                Additions: null,
                Deletions: null);
        }
    }

    public override async Task<CommitStats?> GetCommitStatsAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(Url(repository, $"commits/{sha}"), Token(repository), cancellationToken);
        if (response is null)
        {
            return null;
        }

        using var json = await ReadJsonAsync(response, cancellationToken);
        return new CommitStats(GetInt(json.RootElement, "stats", "additions"), GetInt(json.RootElement, "stats", "deletions"));
    }

    public override async Task<DateTime?> GetCommitDateAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(Url(repository, $"commits/{sha}"), Token(repository), cancellationToken);
        if (response is null)
        {
            return null;
        }

        using var json = await ReadJsonAsync(response, cancellationToken);
        return GetDate(json.RootElement, "commit", "committer", "date");
    }

    public override async IAsyncEnumerable<RemotePullRequest> GetPullRequestsAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // No "since" filter on this endpoint: sorted by last update, we stop at the first one older than the cursor.
        var url = Url(repository, "pulls?state=all&sort=updated&direction=desc&per_page=100");
        await foreach (var item in GetAllAsync(url, Token(repository), cancellationToken: cancellationToken))
        {
            var updatedAt = GetDate(item, "updated_at") ?? DateTime.UnixEpoch;
            if (since is { } s && updatedAt < s)
            {
                yield break;
            }

            var mergedAt = GetDate(item, "merged_at");
            yield return new RemotePullRequest(
                GetInt(item, "number"),
                GetText(item, "title") ?? string.Empty,
                mergedAt is not null ? "Merged" : GetText(item, "state") == "open" ? "Open" : "Closed",
                GetText(item, "head", "ref"),
                GetText(item, "base", "ref"),
                GetText(item, "user", "login"),
                GetDate(item, "created_at") ?? updatedAt,
                updatedAt,
                mergedAt,
                GetDate(item, "closed_at"));
        }
    }

    public override async Task<RemotePullRequestDetails> GetPullRequestDetailsAsync(RepositoryAccess repository, int number, CancellationToken cancellationToken = default)
    {
        var token = Token(repository);
        int additions = 0, deletions = 0;
        using (var response = await SendAsync(Url(repository, $"pulls/{number}"), token, cancellationToken))
        {
            if (response is not null)
            {
                using var json = await ReadJsonAsync(response, cancellationToken);
                additions = GetInt(json.RootElement, "additions");
                deletions = GetInt(json.RootElement, "deletions");
            }
        }

        // Commits of a pull request come oldest first: the first item is the first commit.
        DateTime? firstCommitAt = null;
        using (var response = await SendAsync(Url(repository, $"pulls/{number}/commits?per_page=1"), token, cancellationToken))
        {
            if (response is not null)
            {
                using var json = await ReadJsonAsync(response, cancellationToken);
                firstCommitAt = json.RootElement.EnumerateArray().Select(c => GetDate(c, "commit", "author", "date")).FirstOrDefault();
            }
        }

        var reviews = new List<RemoteReview>();
        await foreach (var item in GetAllAsync(Url(repository, $"pulls/{number}/reviews?per_page=100"), token, cancellationToken: cancellationToken))
        {
            if (GetDate(item, "submitted_at") is { } submittedAt)
            {
                reviews.Add(new RemoteReview(GetId(item), GetText(item, "user", "login"), GetText(item, "state") ?? string.Empty, submittedAt));
            }
        }

        return new RemotePullRequestDetails(additions, deletions, firstCommitAt, reviews);
    }

    public override async IAsyncEnumerable<RemotePipelineRun> GetPipelineRunsAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // A run created before the cursor can finish after it: one day of overlap catches it.
        var filter = since is { } s ? $"&created=%3E%3D{s.AddDays(-1):yyyy-MM-dd}" : "";
        var url = Url(repository, $"actions/runs?per_page=100{filter}");
        await foreach (var item in GetAllAsync(url, Token(repository), "workflow_runs", cancellationToken))
        {
            var startedAt = GetDate(item, "run_started_at") ?? GetDate(item, "created_at") ?? DateTime.UnixEpoch;
            var completed = GetText(item, "status") == "completed";
            yield return new RemotePipelineRun(
                GetId(item),
                GetText(item, "name"),
                GetText(item, "head_branch"),
                completed ? NormalizeConclusion(GetText(item, "conclusion")) : null,
                startedAt,
                completed ? GetDate(item, "updated_at") : null);
        }
    }

    public override async IAsyncEnumerable<RemoteDeployment> GetDeploymentsAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var token = Token(repository);
        await foreach (var item in GetAllAsync(Url(repository, "deployments?per_page=100"), token, cancellationToken: cancellationToken))
        {
            var createdAt = GetDate(item, "created_at") ?? DateTime.UnixEpoch;
            if (since is { } s && createdAt < s.AddDays(-1))
            {
                yield break;
            }

            // The state lives in the deployment's statuses, newest first.
            string? status = null;
            using (var response = await SendAsync(Url(repository, $"deployments/{GetId(item)}/statuses?per_page=1"), token, cancellationToken))
            {
                if (response is not null)
                {
                    using var json = await ReadJsonAsync(response, cancellationToken);
                    status = json.RootElement.EnumerateArray().Select(st => GetText(st, "state")).FirstOrDefault();
                }
            }

            yield return new RemoteDeployment(GetId(item), GetText(item, "environment") ?? "production", status, GetText(item, "sha"), createdAt);
        }
    }

    public override async IAsyncEnumerable<RemoteRelease> GetReleasesAsync(
        RepositoryAccess repository,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetAllAsync(Url(repository, "releases?per_page=100"), Token(repository), cancellationToken: cancellationToken))
        {
            // Drafts have no publication date: they are not releases yet.
            if (GetDate(item, "published_at") is { } publishedAt && GetText(item, "tag_name") is { } tag)
            {
                yield return new RemoteRelease(tag, Get(item, "prerelease")?.GetBoolean() ?? false, publishedAt);
            }
        }
    }

    public override async IAsyncEnumerable<RemoteIssue> GetIssuesAsync(
        RepositoryAccess repository,
        DateTime? since,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var url = Url(repository, $"issues?state=all&per_page=100{(since is { } s ? $"&since={Iso(s)}" : "")}");
        await foreach (var item in GetAllAsync(url, Token(repository), cancellationToken: cancellationToken))
        {
            // GitHub lists pull requests as issues too: they are skipped here.
            if (item.TryGetProperty("pull_request", out _))
            {
                continue;
            }

            var labels = Get(item, "labels") is { ValueKind: System.Text.Json.JsonValueKind.Array } array
                ? string.Join(',', array.EnumerateArray().Select(l => GetText(l, "name")).OfType<string>())
                : null;
            yield return new RemoteIssue(
                GetInt(item, "number"),
                GetText(item, "state") == "open" ? "Open" : "Closed",
                string.IsNullOrEmpty(labels) ? null : labels,
                GetDate(item, "created_at") ?? DateTime.UnixEpoch,
                GetDate(item, "closed_at"));
        }
    }

    public override async IAsyncEnumerable<RemoteBranch> GetBranchesAsync(
        RepositoryAccess repository,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var item in GetAllAsync(Url(repository, "branches?per_page=100"), Token(repository), cancellationToken: cancellationToken))
        {
            // The list gives the last commit's sha but not its date: GetCommitDateAsync reads it when the branch moved.
            yield return new RemoteBranch(GetText(item, "name") ?? string.Empty, GetText(item, "commit", "sha"), LastCommitAt: null);
        }
    }

    protected override void Authenticate(HttpRequestMessage request, string token)
    {
        request.Headers.Authorization = new("Bearer", token);
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
    }

    protected override Uri? NextPage(HttpResponseMessage response, Uri current) => ProviderPaging.NextFromLinkHeader(response);

    /// <summary>The trailing slash matters: relative paths are appended to it.</summary>
    private Uri ApiBase(RepositoryLocator repository) => repository.IsSelfHosted
        ? new Uri($"https://{repository.Host}/api/v3/")
        : new Uri(options.Value.ApiBaseUrl.ToString().TrimEnd('/') + "/");

    private Uri Url(RepositoryAccess repository, string relative) => new(ApiBase(repository.Locator), $"repos/{repository.Locator.Path}/{relative}");

    private string? Token(RepositoryAccess repository) => TokenFor(repository.Locator, repository.Token);

    private static string Branch(RepositoryAccess repository) =>
        repository.DefaultBranch is { } branch ? $"&sha={Uri.EscapeDataString(branch)}" : "";

    /// <summary>Public github.com repositories are read with the platform token, if one is configured.</summary>
    private string? TokenFor(RepositoryLocator repository, string? token) =>
        token ?? (repository.IsSelfHosted ? null : options.Value.PlatformToken);
}
