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

    protected override void Authenticate(HttpRequestMessage request, string token) =>
        request.Headers.Add("PRIVATE-TOKEN", token);

    protected override Uri? NextPage(HttpResponseMessage response, Uri current) =>
        ProviderPaging.NextFromGitLabHeader(response, current);

    private static Uri ApiBase(RepositoryLocator repository) => new($"https://{repository.Host}/api/v4/");

    /// <summary>The user's role on the project, directly or through its group.</summary>
    private static int AccessLevel(System.Text.Json.JsonElement root)
    {
        if (!root.TryGetProperty("permissions", out var permissions))
        {
            return 0;
        }

        var level = 0;
        foreach (var name in new[] { "project_access", "group_access" })
        {
            if (permissions.TryGetProperty(name, out var access)
                && access.ValueKind == System.Text.Json.JsonValueKind.Object
                && access.TryGetProperty("access_level", out var value))
            {
                level = Math.Max(level, value.GetInt32());
            }
        }

        return level;
    }
}
