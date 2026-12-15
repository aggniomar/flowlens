using System.Net;
using System.Text.Json;
using FlowLens.Application.Common;
using FlowLens.Application.Repositories;
using FlowLens.Domain.Repositories;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FlowLens.Infrastructure.Repositories;

/// <summary>
/// EF-18 to EF-20. 1) normalise the link (<see cref="RepositoryLinkParser"/>); 2) identify the provider: known host,
/// otherwise probe the host as a self-hosted GitLab, then as a GitHub Enterprise Server; 3) call the provider API
/// without a token: an answer means public, anything else means private or missing (a token is required).
/// Every call goes through the "repository-probe" HTTP client, protected against SSRF (<see cref="SsrfGuard"/>).
/// </summary>
public sealed partial class RepositoryLinkDetector(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    ILogger<RepositoryLinkDetector> logger) : IRepositoryLinkDetector
{
    public const string HttpClientName = "repository-probe";

    private static readonly TimeSpan _probeCacheDuration = TimeSpan.FromHours(1);

    public async Task<Result<RepositoryDetectionResponse>> DetectAsync(string rawUrl, CancellationToken cancellationToken = default)
    {
        var parsed = RepositoryLinkParser.Parse(rawUrl);
        if (!parsed.IsSuccess)
        {
            return parsed.Error!;
        }

        var link = parsed.Value!;
        var client = httpClientFactory.CreateClient(HttpClientName);

        try
        {
            var known = RepositoryLinkParser.KnownProvider(link.Host);
            var provider = known ?? await ProbeSelfHostedAsync(client, link.Host, cancellationToken);
            if (provider is null)
            {
                return RepositoryErrors.UnsupportedHost;
            }

            return await CheckVisibilityAsync(client, link, provider.Value, isSelfHosted: known is null, cancellationToken);
        }
        catch (HttpRequestException exception) when (IsBlocked(exception))
        {
            LogBlockedHost(logger, link.Host);
            return RepositoryErrors.HostNotAllowed;
        }
        catch (Exception exception) when (exception is HttpRequestException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogProviderUnreachable(logger, link.Host, exception.Message);
            return RepositoryErrors.ProviderUnreachable;
        }
    }

    /// <summary>Recognises a self-hosted GitLab or GitHub Enterprise Server; the answer is cached per host.</summary>
    private async Task<GitProvider?> ProbeSelfHostedAsync(HttpClient client, string host, CancellationToken cancellationToken)
    {
        var cacheKey = $"repository-probe:{host}";
        if (cache.TryGetValue(cacheKey, out GitProvider? cached))
        {
            return cached;
        }

        GitProvider? provider = null;

        // GitLab answers /api/v4/version with 401 JSON when anonymous, and tags its API answers with X-Gitlab-Meta.
        using (var gitLab = await client.GetAsync(new Uri($"https://{host}/api/v4/version"), cancellationToken))
        {
            if (gitLab.Headers.Contains("X-Gitlab-Meta")
                || (gitLab.StatusCode is HttpStatusCode.OK or HttpStatusCode.Unauthorized
                    && await HasJsonPropertyAsync(gitLab, gitLab.StatusCode == HttpStatusCode.OK ? "version" : "message", cancellationToken)))
            {
                provider = GitProvider.GitLab;
            }
        }

        if (provider is null)
        {
            // GitHub Enterprise Server publishes /api/v3/meta with its version.
            using var gitHub = await client.GetAsync(new Uri($"https://{host}/api/v3/meta"), cancellationToken);
            if (gitHub.IsSuccessStatusCode && await HasJsonPropertyAsync(gitHub, "installed_version", cancellationToken))
            {
                provider = GitProvider.GitHub;
            }
        }

        cache.Set(cacheKey, provider, _probeCacheDuration);
        return provider;
    }

    private static async Task<Result<RepositoryDetectionResponse>> CheckVisibilityAsync(
        HttpClient client,
        RepositoryLink link,
        GitProvider provider,
        bool isSelfHosted,
        CancellationToken cancellationToken)
    {
        // GitHub and Bitbucket: owner/name. GitLab: the whole path (nested groups).
        var path = provider == GitProvider.GitLab ? link.FullPath : link.OwnerAndName;
        var apiUrl = provider switch
        {
            GitProvider.GitHub when isSelfHosted => $"https://{link.Host}/api/v3/repos/{path}",
            GitProvider.GitHub => $"https://api.github.com/repos/{path}",
            GitProvider.GitLab => $"https://{link.Host}/api/v4/projects/{Uri.EscapeDataString(path)}",
            _ => $"https://api.bitbucket.org/2.0/repositories/{path}",
        };

        using var response = await client.GetAsync(new Uri(apiUrl), cancellationToken);

        if (IsRateLimited(response))
        {
            return RepositoryErrors.ProviderRateLimited;
        }

        if ((int)response.StatusCode >= 500)
        {
            return RepositoryErrors.ProviderUnreachable;
        }

        string? defaultBranch = null;
        var isPublic = false;
        if (response.StatusCode == HttpStatusCode.OK)
        {
            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            var root = json.RootElement;

            (isPublic, defaultBranch, var canonicalPath) = provider switch
            {
                GitProvider.GitHub => (
                    !GetBool(root, "private", fallback: true),
                    GetString(root, "default_branch"),
                    GetString(root, "full_name")),
                GitProvider.GitLab => (
                    GetString(root, "visibility") == "public",
                    GetString(root, "default_branch"),
                    GetString(root, "path_with_namespace")),
                _ => (
                    !GetBool(root, "is_private", fallback: true),
                    root.TryGetProperty("mainbranch", out var main) ? GetString(main, "name") : null,
                    GetString(root, "full_name")),
            };

            path = canonicalPath ?? path;
        }

        // 401, 403 and 404 all mean the same thing without a token: private, or does not exist (EF-20).
        return new RepositoryDetectionResponse(
            provider.ToString(),
            isSelfHosted,
            link.Host,
            path,
            $"https://{link.Host}/{path}",
            isPublic,
            TokenRequired: !isPublic,
            isPublic ? defaultBranch : null);
    }

    private static bool IsRateLimited(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.TooManyRequests
        || (response.StatusCode == HttpStatusCode.Forbidden
            && response.Headers.TryGetValues("X-RateLimit-Remaining", out var remaining)
            && remaining.FirstOrDefault() == "0");

    private static bool IsBlocked(Exception exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is BlockedAddressException)
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<bool> HasJsonPropertyAsync(HttpResponseMessage response, string property, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) != true)
        {
            return false;
        }

        try
        {
            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            return json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty(property, out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool GetBool(JsonElement element, string property, bool fallback) =>
        element.TryGetProperty(property, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : fallback;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Repository probe refused for host {Host}: private or local address")]
    private static partial void LogBlockedHost(ILogger logger, string host);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Repository probe failed for host {Host}: {Reason}")]
    private static partial void LogProviderUnreachable(ILogger logger, string host, string reason);
}
