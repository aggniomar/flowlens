using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FlowLens.Application.Projects;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace FlowLens.IntegrationTests.Projects;

[Collection(ApiTestGroup.Name)]
public sealed class ProjectsEndpointsTests(FlowLensApiFactory factory)
{
    private const string Url = "/api/v1/projects";

    [Fact]
    public async Task Create_WithValidName_Returns201WithEmptyStatus()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);

        var response = await client.PostAsJsonAsync(Url, new CreateProjectRequest("  Mon projet  ", "Une description"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        project!.Name.Should().Be("Mon projet");
        project.Description.Should().Be("Une description");
        project.Status.Should().Be("Empty");
        response.Headers.Location!.ToString().Should().EndWith($"{Url}/{project.Id}");
    }

    [Fact]
    public async Task Create_WithEmptyName_Returns400()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);

        var response = await client.PostAsJsonAsync(Url, new CreateProjectRequest("", null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadErrorsAsync(response)).Should().ContainKey("name");
    }

    [Fact]
    public async Task Create_WithNameAlreadyUsedByTheSameUser_Returns409()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        await CreateAsync(client, "Doublon");

        var response = await client.PostAsJsonAsync(Url, new CreateProjectRequest("Doublon", null));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().Contain("project-name-taken");
    }

    [Fact]
    public async Task Create_WithNameUsedByAnotherUser_Returns201()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        await CreateAsync(alice, "Partagé");

        var response = await bob.PostAsJsonAsync(Url, new CreateProjectRequest("Partagé", null));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task List_ReturnsOnlyTheCurrentUsersProjects()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        await CreateAsync(alice, "Projet A1");
        await CreateAsync(alice, "Projet A2");
        await CreateAsync(bob, "Projet B1");

        var projects = await alice.GetFromJsonAsync<List<ProjectResponse>>(Url);

        projects!.Select(p => p.Name).Should().BeEquivalentTo("Projet A1", "Projet A2");
    }

    [Fact]
    public async Task Get_WithOwnProject_Returns200()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var created = await CreateAsync(client, "Lecture");

        var project = await client.GetFromJsonAsync<ProjectResponse>($"{Url}/{created.Id}");

        project!.Name.Should().Be("Lecture");
    }

    [Fact]
    public async Task Update_WithNewNameAndDescription_Returns200()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var created = await CreateAsync(client, "Ancien nom");

        var response = await client.PatchAsJsonAsync($"{Url}/{created.Id}", new UpdateProjectRequest("Nouveau nom", "Nouvelle description"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        project!.Name.Should().Be("Nouveau nom");
        project.Description.Should().Be("Nouvelle description");
    }

    [Fact]
    public async Task Update_WithOnlyDescription_KeepsTheName()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var created = await CreateAsync(client, "Garde son nom");

        var response = await client.PatchAsJsonAsync($"{Url}/{created.Id}", new UpdateProjectRequest(null, "Autre"));

        (await response.Content.ReadFromJsonAsync<ProjectResponse>())!.Name.Should().Be("Garde son nom");
    }

    [Fact]
    public async Task Update_WithNameOfAnotherOwnProject_Returns409()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        await CreateAsync(client, "Premier");
        var second = await CreateAsync(client, "Second");

        var response = await client.PatchAsJsonAsync($"{Url}/{second.Id}", new UpdateProjectRequest("Premier", null));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Delete_WithOwnProject_Returns204ThenNotFound()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var created = await CreateAsync(client, "À supprimer");

        var response = await client.DeleteAsync($"{Url}/{created.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetAsync($"{Url}/{created.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnotherUsersProject_Returns404ForGetPatchAndDelete()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateAsync(alice, "Privé");
        var url = $"{Url}/{project.Id}";

        var get = await bob.GetAsync(url);
        var patch = await bob.PatchAsJsonAsync(url, new UpdateProjectRequest("Volé", null));
        var delete = await bob.DeleteAsync(url);

        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
        patch.StatusCode.Should().Be(HttpStatusCode.NotFound);
        delete.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await alice.GetFromJsonAsync<ProjectResponse>(url))!.Name.Should().Be("Privé");
    }

    [Fact]
    public async Task List_WithoutToken_Returns401()
    {
        var response = await factory.CreateHttpsClient().GetAsync(Url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static async Task<ProjectResponse> CreateAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(Url, new CreateProjectRequest(name, null));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!;
    }

    private static async Task<Dictionary<string, string[]>> ReadErrorsAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }
}
