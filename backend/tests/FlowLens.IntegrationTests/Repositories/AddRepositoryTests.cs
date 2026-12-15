using System.Net;
using System.Net.Http.Json;
using FlowLens.Application.Credentials;
using FlowLens.Application.Projects;
using FlowLens.Application.Repositories;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowLens.IntegrationTests.Repositories;

[Collection(ApiTestGroup.Name)]
public sealed class AddRepositoryTests(FlowLensApiFactory factory)
{
    [Fact]
    public async Task Add_PublicGitHubRepository_Returns202AndStartsTheAnalysis()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);
        var repo = PublicGitHubRepository();

        var response = await client.PostAsJsonAsync(AddUrl(project), new AddRepositoryRequest($"https://github.com/acme/{repo}", null, null));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var added = await response.Content.ReadFromJsonAsync<AddRepositoryResponse>();
        added!.SyncJobId.Should().NotBeEmpty();
        var updated = await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}");
        updated!.Status.Should().Be("Analyzing");
        updated.Provider.Should().Be("GitHub");
        updated.IsPrivate.Should().BeFalse();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = await db.SyncJobs.IgnoreQueryFilters().SingleAsync(j => j.Id == added.SyncJobId);
        job.Status.Should().Be(SyncJobStatus.Pending);
        job.Trigger.Should().Be(SyncTrigger.Initial);
    }

    [Fact]
    public async Task Add_PrivateGitLabRepositoryWithToken_SavesTheTokenEncrypted()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);
        var (path, token) = PrivateGitLabRepository();

        var response = await client.PostAsJsonAsync(AddUrl(project), new AddRepositoryRequest($"https://gitlab.com/{path}", token, null));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var credentials = await client.GetFromJsonAsync<List<CredentialResponse>>("/api/v1/credentials");
        credentials.Should().ContainSingle(c => c.Host == "gitlab.com" && c.ExternalLogin == "omar" && c.Provider == "GitLab");
        (await client.GetStringAsync("/api/v1/credentials")).Should().NotContain(token);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.ProviderCredentials.IgnoreQueryFilters().SingleAsync(c => c.Id == credentials![0].Id);
        stored.EncryptedToken.Should().NotBeNullOrEmpty().And.NotContain(token);
    }

    [Fact]
    public async Task Add_WithSavedCredential_ReusesTheTokenForAnotherRepositoryOfTheSameHost()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (firstPath, token) = PrivateGitLabRepository();
        await client.PostAsJsonAsync(AddUrl(await CreateProjectAsync(client)), new AddRepositoryRequest($"https://gitlab.com/{firstPath}", token, null));
        var credential = (await client.GetFromJsonAsync<List<CredentialResponse>>("/api/v1/credentials"))!.Single();
        var secondPath = $"team/second-{Guid.NewGuid():N}";
        RespondGitLabProject(secondPath, token, id: Random.Shared.Next());

        var response = await client.PostAsJsonAsync(
            AddUrl(await CreateProjectAsync(client)),
            new AddRepositoryRequest($"https://gitlab.com/{secondPath}", null, credential.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Add_PrivateRepositoryWithoutToken_Returns422TokenRequired()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (path, _) = PrivateGitLabRepository();

        var response = await client.PostAsJsonAsync(AddUrl(await CreateProjectAsync(client)), new AddRepositoryRequest($"https://gitlab.com/{path}", null, null));

        await ShouldBeProblemAsync(response, HttpStatusCode.UnprocessableEntity, "token-required");
    }

    [Fact]
    public async Task Add_WithRefusedToken_Returns422InvalidToken()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (path, _) = PrivateGitLabRepository();
        factory.ProviderApi.Respond("https://gitlab.com/api/v4/user", HttpStatusCode.Unauthorized, """{"message":"401 Unauthorized"}""", token: "revoked");

        var response = await client.PostAsJsonAsync(AddUrl(await CreateProjectAsync(client)), new AddRepositoryRequest($"https://gitlab.com/{path}", "revoked", null));

        await ShouldBeProblemAsync(response, HttpStatusCode.UnprocessableEntity, "invalid-token");
    }

    [Fact]
    public async Task Add_WhenTheTokenCannotSeeTheRepository_Returns422NotAccessible()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var token = $"glpat-{Guid.NewGuid():N}";
        factory.ProviderApi.Respond("https://gitlab.com/api/v4/user", HttpStatusCode.OK, """{"username":"omar"}""", token: token);

        var response = await client.PostAsJsonAsync(
            AddUrl(await CreateProjectAsync(client)),
            new AddRepositoryRequest($"https://gitlab.com/team/hidden-{Guid.NewGuid():N}", token, null));

        await ShouldBeProblemAsync(response, HttpStatusCode.UnprocessableEntity, "repository-not-accessible");
    }

    [Fact]
    public async Task Add_SameRepositoryInTwoProjectsOfTheSameUser_Returns409ButAnotherUserCanAddIt()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        var url = $"https://github.com/acme/{PublicGitHubRepository()}";
        await alice.PostAsJsonAsync(AddUrl(await CreateProjectAsync(alice)), new AddRepositoryRequest(url, null, null));

        var again = await alice.PostAsJsonAsync(AddUrl(await CreateProjectAsync(alice)), new AddRepositoryRequest(url, null, null));
        var other = await bob.PostAsJsonAsync(AddUrl(await CreateProjectAsync(bob)), new AddRepositoryRequest(url, null, null));

        await ShouldBeProblemAsync(again, HttpStatusCode.Conflict, "repository-already-added");
        other.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Add_ToAProjectThatAlreadyHasARepository_Returns409()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);
        await client.PostAsJsonAsync(AddUrl(project), new AddRepositoryRequest($"https://github.com/acme/{PublicGitHubRepository()}", null, null));

        var response = await client.PostAsJsonAsync(AddUrl(project), new AddRepositoryRequest($"https://github.com/acme/{PublicGitHubRepository()}", null, null));

        await ShouldBeProblemAsync(response, HttpStatusCode.Conflict, "project-has-repository");
    }

    [Fact]
    public async Task Add_BitbucketRepository_Returns422NotSupportedYet()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = $"repo{Guid.NewGuid():N}";
        factory.ProviderApi.Respond($"https://api.bitbucket.org/2.0/repositories/acme/{repo}", HttpStatusCode.OK, """{"is_private":false}""");

        var response = await client.PostAsJsonAsync(AddUrl(await CreateProjectAsync(client)), new AddRepositoryRequest($"https://bitbucket.org/acme/{repo}", null, null));

        await ShouldBeProblemAsync(response, HttpStatusCode.UnprocessableEntity, "provider-not-supported-yet");
    }

    [Fact]
    public async Task Add_WithBothATokenAndASavedCredential_Returns400()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);

        var response = await client.PostAsJsonAsync(
            AddUrl(await CreateProjectAsync(client)),
            new AddRepositoryRequest("https://gitlab.com/team/app", "glpat-x", Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Add_OnAnotherUsersProject_Returns404()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);

        var response = await bob.PostAsJsonAsync(
            AddUrl(await CreateProjectAsync(alice)),
            new AddRepositoryRequest($"https://github.com/acme/{PublicGitHubRepository()}", null, null));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Add_WhenTheProviderKeepsFailing_RetriesThreeTimesThenReturns503()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = PublicGitHubRepository();
        var apiUrl = $"https://api.github.com/repos/acme/{repo}";
        var project = await CreateProjectAsync(client);
        factory.ProviderApi.Respond(apiUrl, HttpStatusCode.OK, """{"private":false}""");
        var detect = await client.PostAsJsonAsync($"/api/v1/projects/{project}/repository/detect", new DetectRepositoryRequest($"https://github.com/acme/{repo}"));
        detect.EnsureSuccessStatusCode();
        factory.ProviderApi.Respond(apiUrl, HttpStatusCode.BadGateway, """{"message":"Server Error"}""");
        var before = factory.ProviderApi.Requests.Count(u => u.AbsoluteUri == apiUrl);

        var response = await client.PostAsJsonAsync(AddUrl(project), new AddRepositoryRequest($"https://github.com/acme/{repo}", null, null));

        await ShouldBeProblemAsync(response, HttpStatusCode.ServiceUnavailable, "provider-unreachable");
        factory.ProviderApi.Requests.Count(u => u.AbsoluteUri == apiUrl).Should().BeGreaterThanOrEqualTo(before + 4);
    }

    [Fact]
    public async Task DeleteCredential_RemovesItFromTheList()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (path, token) = PrivateGitLabRepository();
        await client.PostAsJsonAsync(AddUrl(await CreateProjectAsync(client)), new AddRepositoryRequest($"https://gitlab.com/{path}", token, null));
        var credential = (await client.GetFromJsonAsync<List<CredentialResponse>>("/api/v1/credentials"))!.Single();

        var response = await client.DeleteAsync($"/api/v1/credentials/{credential.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<List<CredentialResponse>>("/api/v1/credentials")).Should().BeEmpty();
    }

    private string PublicGitHubRepository()
    {
        var repo = $"repo{Guid.NewGuid():N}";
        factory.ProviderApi.Respond(
            $"https://api.github.com/repos/acme/{repo}",
            HttpStatusCode.OK,
            $$"""{"id":{{Random.Shared.Next()}},"full_name":"acme/{{repo}}","html_url":"https://github.com/acme/{{repo}}","private":false,"default_branch":"main"}""");
        return repo;
    }

    /// <summary>A GitLab project that answers 404 without a token and 200 with its own token.</summary>
    private (string Path, string Token) PrivateGitLabRepository()
    {
        var path = $"team/private-{Guid.NewGuid():N}";
        var token = $"glpat-{Guid.NewGuid():N}";
        factory.ProviderApi.Respond("https://gitlab.com/api/v4/user", HttpStatusCode.OK, """{"username":"omar"}""", token: token);
        RespondGitLabProject(path, token, Random.Shared.Next());
        return (path, token);
    }

    private void RespondGitLabProject(string path, string token, int id) =>
        factory.ProviderApi.Respond(
            $"https://gitlab.com/api/v4/projects/{Uri.EscapeDataString(path)}",
            HttpStatusCode.OK,
            $$"""{"id":{{id}},"path_with_namespace":"{{path}}","web_url":"https://gitlab.com/{{path}}","visibility":"private","default_branch":"main"}""",
            token: token);

    private static async Task<Guid> CreateProjectAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest($"Projet {Guid.NewGuid():N}", null));
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!.Id;
    }

    private static string AddUrl(Guid projectId) => $"/api/v1/projects/{projectId}/repository";

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        response.StatusCode.Should().Be(status);
        (await response.Content.ReadAsStringAsync()).Should().Contain(code);
    }
}
