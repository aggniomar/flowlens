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

    /// <summary>Every item of every page of a list endpoint, one page in memory at a time.</summary>
    public async IAsyncEnumerable<JsonElement> GetAllAsync(
        Uri firstPage,
        string? token,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Uri? next = firstPage;
        while (next is not null)
        {
            using var response = await SendAsync(next, token, cancellationToken)
                ?? throw new ProviderException(ProviderErrorKind.Unavailable, $"Not found: {next}");
            using var page = await ReadJsonAsync(response, cancellationToken);
            foreach (var item in page.RootElement.EnumerateArray())
            {
                yield return item.Clone();
            }

            next = NextPage(response, next);
        }
    }

    protected abstract void Authenticate(HttpRequestMessage request, string token);

    protected abstract Uri? NextPage(HttpResponseMessage response, Uri current);

    /// <summary>The response, or null for 403/404 (no access or does not exist). Throws <see cref="ProviderException"/> otherwise.</summary>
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
