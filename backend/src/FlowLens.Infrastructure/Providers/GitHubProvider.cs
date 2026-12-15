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

    /// <summary>Public github.com repositories are read with the platform token, if one is configured.</summary>
    private string? TokenFor(RepositoryLocator repository, string? token) =>
        token ?? (repository.IsSelfHosted ? null : options.Value.PlatformToken);
}
