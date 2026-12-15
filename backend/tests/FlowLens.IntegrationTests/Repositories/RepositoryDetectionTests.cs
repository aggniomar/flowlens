using System.Net;
using System.Net.Http.Json;
using FlowLens.Application.Projects;
using FlowLens.Application.Repositories;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace FlowLens.IntegrationTests.Repositories;

[Collection(ApiTestGroup.Name)]
public sealed class RepositoryDetectionTests(FlowLensApiFactory factory)
{
    [Fact]
    public async Task Detect_PublicGitHubRepository_NeedsNoToken()
    {
        var (client, url) = await NewProjectAsync();
        var repo = UniqueName();
        factory.ProviderApi.Respond(
            $"https://api.github.com/repos/acme/{repo}",
            HttpStatusCode.OK,
            $$"""{"full_name":"acme/{{repo}}","private":false,"default_branch":"main"}""");

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"git@github.com:acme/{repo}.git"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var detection = await response.Content.ReadFromJsonAsync<RepositoryDetectionResponse>();
        detection.Should().BeEquivalentTo(new RepositoryDetectionResponse(
            "GitHub", false, "github.com", $"acme/{repo}", $"https://github.com/acme/{repo}", true, false, "main"));
    }

    [Fact]
    public async Task Detect_PrivateOrMissingGitHubRepository_RequiresToken()
    {
        var (client, url) = await NewProjectAsync();

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://github.com/acme/{UniqueName()}/tree/main"));

        var detection = await response.Content.ReadFromJsonAsync<RepositoryDetectionResponse>();
        detection!.Provider.Should().Be("GitHub");
        detection.IsPublic.Should().BeFalse();
        detection.TokenRequired.Should().BeTrue();
    }

    [Fact]
    public async Task Detect_PublicGitLabRepositoryInSubgroup_UsesTheWholePath()
    {
        var (client, url) = await NewProjectAsync();
        var repo = UniqueName();
        factory.ProviderApi.Respond(
            $"https://gitlab.com/api/v4/projects/group%2Fsub%2F{repo}",
            HttpStatusCode.OK,
            $$"""{"path_with_namespace":"group/sub/{{repo}}","visibility":"public","default_branch":"develop"}""");

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://gitlab.com/group/sub/{repo}/-/merge_requests"));

        var detection = await response.Content.ReadFromJsonAsync<RepositoryDetectionResponse>();
        detection!.Provider.Should().Be("GitLab");
        detection.Path.Should().Be($"group/sub/{repo}");
        detection.IsPublic.Should().BeTrue();
        detection.DefaultBranch.Should().Be("develop");
    }

    [Fact]
    public async Task Detect_InternalGitLabRepository_RequiresToken()
    {
        var (client, url) = await NewProjectAsync();
        var repo = UniqueName();
        factory.ProviderApi.Respond(
            $"https://gitlab.com/api/v4/projects/team%2F{repo}",
            HttpStatusCode.OK,
            """{"visibility":"internal"}""");

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://gitlab.com/team/{repo}"));

        (await response.Content.ReadFromJsonAsync<RepositoryDetectionResponse>())!.TokenRequired.Should().BeTrue();
    }

    [Fact]
    public async Task Detect_SelfHostedGitLab_IsRecognisedByProbing()
    {
        var (client, url) = await NewProjectAsync();
        var host = $"gitlab.{UniqueName()}.ma";
        factory.ProviderApi.Respond($"https://{host}/api/v4/version", HttpStatusCode.Unauthorized, """{"message":"401 Unauthorized"}""");

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://{host}/equipe/api/backend.git"));

        var detection = await response.Content.ReadFromJsonAsync<RepositoryDetectionResponse>();
        detection!.Provider.Should().Be("GitLab");
        detection.IsSelfHosted.Should().BeTrue();
        detection.Path.Should().Be("equipe/api/backend");
        detection.TokenRequired.Should().BeTrue();
    }

    [Fact]
    public async Task Detect_GitHubEnterpriseServer_IsRecognisedByProbing()
    {
        var (client, url) = await NewProjectAsync();
        var host = $"github.{UniqueName()}.ma";
        factory.ProviderApi.Respond($"https://{host}/api/v3/meta", HttpStatusCode.OK, """{"installed_version":"3.14.0"}""");
        factory.ProviderApi.Respond(
            $"https://{host}/api/v3/repos/org/app",
            HttpStatusCode.OK,
            """{"full_name":"org/app","private":false,"default_branch":"main"}""");

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://{host}/org/app"));

        var detection = await response.Content.ReadFromJsonAsync<RepositoryDetectionResponse>();
        detection!.Provider.Should().Be("GitHub");
        detection.IsSelfHosted.Should().BeTrue();
        detection.IsPublic.Should().BeTrue();
    }

    [Fact]
    public async Task Detect_UnknownHost_Returns422()
    {
        var (client, url) = await NewProjectAsync();

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://code.{UniqueName()}.ma/team/app"));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.Content.ReadAsStringAsync()).Should().Contain("unsupported-host");
    }

    [Fact]
    public async Task Detect_WhenProviderRateLimits_Returns503()
    {
        var (client, url) = await NewProjectAsync();
        var repo = UniqueName();
        factory.ProviderApi.Respond(
            $"https://api.github.com/repos/acme/{repo}",
            HttpStatusCode.Forbidden,
            """{"message":"API rate limit exceeded"}""",
            "X-RateLimit-Remaining: 0");

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest($"https://github.com/acme/{repo}"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Theory]
    [InlineData("pas un lien")]
    [InlineData("https://omar:secret@github.com/acme/app")]
    public async Task Detect_WithBadLink_Returns400WithoutCallingTheProvider(string link)
    {
        var (client, url) = await NewProjectAsync();
        var before = factory.ProviderApi.Requests.Count;

        var response = await client.PostAsJsonAsync(url, new DetectRepositoryRequest(link));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        factory.ProviderApi.Requests.Count.Should().Be(before);
    }

    [Fact]
    public async Task Detect_OnAnotherUsersProject_Returns404()
    {
        var (_, url) = await NewProjectAsync();
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);

        var response = await bob.PostAsJsonAsync(url, new DetectRepositoryRequest("https://github.com/acme/app"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task<(HttpClient Client, string DetectUrl)> NewProjectAsync()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var created = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest("Projet", null));
        var project = await created.Content.ReadFromJsonAsync<ProjectResponse>();
        return (client, $"/api/v1/projects/{project!.Id}/repository/detect");
    }

    private static string UniqueName() => $"repo{Guid.NewGuid():N}"[..16];
}
