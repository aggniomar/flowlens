using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using FlowLens.Application.Providers;
using FlowLens.Domain.Repositories;

namespace FlowLens.Infrastructure.Providers;

/// <summary>
/// HTTP plumbing shared by the adapters: authentication header, error mapping (401, quotas, 5xx, timeouts) and
/// pagination. Every call uses the "git-provider" client: SSRF guard, timeout and automatic retries.
/// </summary>
public abstract class GitProviderBase(IHttpClientFactory httpClientFactory) : IGitProvider
{
    public const string HttpClientName = "git-provider";

    public abstract GitProvider Type { get; }

    public abstract Task<ProviderIdentity> ValidateTokenAsync(RepositoryLocator repository, string token, CancellationToken cancellationToken = default);

    public abstract Task<RemoteRepository?> GetRepositoryAsync(RepositoryLocator repository, string? token, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemoteCommit> GetCommitsAsync(RepositoryAccess repository, CancellationToken cancellationToken = default);

    public abstract Task<DateTime?> GetCommitDateAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default);

    public abstract Task<CommitStats?> GetCommitStatsAsync(RepositoryAccess repository, string sha, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemotePullRequest> GetPullRequestsAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    public abstract Task<RemotePullRequestDetails> GetPullRequestDetailsAsync(RepositoryAccess repository, int number, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemotePipelineRun> GetPipelineRunsAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemoteDeployment> GetDeploymentsAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemoteRelease> GetReleasesAsync(RepositoryAccess repository, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemoteIssue> GetIssuesAsync(RepositoryAccess repository, DateTime? since, CancellationToken cancellationToken = default);

    public abstract IAsyncEnumerable<RemoteBranch> GetBranchesAsync(RepositoryAccess repository, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every item of every page of a list endpoint, one page in memory at a time. <paramref name="arrayProperty"/> names
    /// the list when the page is an object (GitHub Actions: <c>workflow_runs</c>). A 403/404 (feature turned off), or a 401
    /// without a token, is an empty list.
    /// </summary>
    public async IAsyncEnumerable<JsonElement> GetAllAsync(
        Uri firstPage,
        string? token,
        string? arrayProperty = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Uri? next = firstPage;
        while (next is not null)
        {
            using var response = await SendAsync(next, token, cancellationToken);
            if (response is null)
            {
                yield break;
            }

            using var page = await ReadJsonAsync(response, cancellationToken);
            var items = arrayProperty is null ? page.RootElement : page.RootElement.GetProperty(arrayProperty);
            foreach (var item in items.EnumerateArray())
            {
                yield return item.Clone();
            }

            next = NextPage(response, next);
        }
    }

    protected abstract void Authenticate(HttpRequestMessage request, string token);

    protected abstract Uri? NextPage(HttpResponseMessage response, Uri current);

    /// <summary>
    /// The response, or null for 403/404 (no access or does not exist). Throws <see cref="ProviderException"/> otherwise.
    /// A 401 without a token is also null: GitLab hides some lists of a public project (merge request notes, deployments)
    /// from anonymous callers, and no token was refused.
    /// </summary>
    protected async Task<HttpResponseMessage?> SendAsync(Uri url, string? token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (!string.IsNullOrEmpty(token))
        {
            Authenticate(request, token);
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClientFactory.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or Polly.ExecutionRejectedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new ProviderException(ProviderErrorKind.Unavailable, $"{Type} did not answer: {exception.Message}", innerException: exception);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            if (RetryAt(response) is { } retryAt)
            {
                throw new ProviderException(ProviderErrorKind.RateLimited, $"{Type} quota used up", retryAt);
            }

            return response.StatusCode switch
            {
                HttpStatusCode.Unauthorized when string.IsNullOrEmpty(token) => null,
                HttpStatusCode.Unauthorized => throw new ProviderException(ProviderErrorKind.Unauthorized, $"{Type} refused the token"),
                HttpStatusCode.Forbidden or HttpStatusCode.NotFound => null,
                _ => throw new ProviderException(ProviderErrorKind.Unavailable, $"{Type} answered {(int)response.StatusCode}"),
            };
        }
    }

    protected static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);

    protected static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    protected static string GetId(JsonElement element) =>
        element.TryGetProperty("id", out var id) ? id.ToString() : string.Empty;

    /// <summary>A nested value, e.g. <c>Get(item, "commit", "author", "date")</c>; null if any step is missing or null.</summary>
    protected static JsonElement? Get(JsonElement element, params string[] path)
    {
        foreach (var name in path)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out element) || element.ValueKind == JsonValueKind.Null)
            {
                return null;
            }
        }

        return element;
    }

    protected static string? GetText(JsonElement element, params string[] path) =>
        Get(element, path) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    protected static int GetInt(JsonElement element, params string[] path) =>
        Get(element, path) is { ValueKind: JsonValueKind.Number } value ? value.GetInt32() : 0;

    /// <summary>A date converted to UTC (EF: every date is stored in UTC).</summary>
    protected static DateTime? GetDate(JsonElement element, params string[] path) =>
        GetText(element, path) is { } text && DateTimeOffset.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var date)
            ? date.UtcDateTime
            : null;

    /// <summary>A date for a query string: <c>2026-12-15T10:00:00Z</c>.</summary>
    protected static string Iso(DateTime date) =>
        Uri.EscapeDataString(date.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Same conclusions for every CI: success, failure, cancelled, skipped; null while it runs.</summary>
    protected static string? NormalizeConclusion(string? value) => value switch
    {
        null or "" or "running" or "pending" or "created" or "queued" or "in_progress" or "waiting_for_resource" or "preparing" or "scheduled" or "manual" => null,
        "success" => "success",
        "failure" or "failed" or "timed_out" or "startup_failure" or "action_required" => "failure",
        "cancelled" or "canceled" => "cancelled",
        "skipped" or "neutral" => "skipped",
        _ => value,
    };

    /// <summary>
    /// When a quota is used up: GitHub sends 403/429 with <c>X-RateLimit-Remaining: 0</c> and <c>X-RateLimit-Reset</c>
    /// (Unix time); GitLab sends 429 with <c>RateLimit-Reset</c> or <c>Retry-After</c>.
    /// </summary>
    private static DateTimeOffset? RetryAt(HttpResponseMessage response)
    {
        var quotaEmpty = response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining) && remaining.FirstOrDefault() == "0";
        if (response.StatusCode != HttpStatusCode.TooManyRequests && !(response.StatusCode == HttpStatusCode.Forbidden && quotaEmpty))
        {
            return null;
        }

        foreach (var header in new[] { "X-RateLimit-Reset", "RateLimit-Reset" })
        {
            if (response.Headers.TryGetValues(header, out var values) && long.TryParse(values.FirstOrDefault(), out var unix))
            {
                return DateTimeOffset.FromUnixTimeSeconds(unix);
            }
        }

        return response.Headers.RetryAfter?.Delta is { } delay
            ? DateTimeOffset.UtcNow + delay
            : DateTimeOffset.UtcNow.AddMinutes(1);
    }
}
