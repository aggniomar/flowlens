using System.Net;
using System.Net.Http.Json;
using FlowLens.Application.Projects;
using FlowLens.Application.Repositories;
using FlowLens.Application.Sync;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowLens.IntegrationTests.Sync;

[Collection(ApiTestGroup.Name)]
public sealed class SyncTests(FlowLensApiFactory factory)
{
    [Fact]
    public async Task FullSync_OfAGitHubRepository_StoresEveryResourceAndMarksTheProjectReady()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var (project, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");

        await factory.RunSyncAsync(jobId);

        var job = await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}");
        job!.Status.Should().Be("Succeeded");
        job.Resources.Should().OnlyContain(r => r.Status == "Succeeded");
        job.Resources.Select(r => (r.Name, r.Count)).Should().Equal(
            ("commits", 2), ("pullRequests", 1), ("pipelines", 1), ("deployments", 1), ("releases", 1), ("issues", 1), ("branches", 2));
        var updated = await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}");
        updated!.Status.Should().Be("Ready");
        updated.LastSyncAt.Should().NotBeNull();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, jobId);
        var commit = await db.Commits.SingleAsync(c => c.RepositoryId == repositoryId && c.Sha == $"a1{repo}");
        (commit.AuthorLogin, commit.Additions, commit.Deletions).Should().Be(("omar", 10, 2));
        var pullRequest = await db.PullRequests.SingleAsync(p => p.RepositoryId == repositoryId);
        pullRequest.State.Should().Be("Merged");
        pullRequest.Additions.Should().Be(30);
        pullRequest.FirstCommitAt.Should().Be(new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc));
        pullRequest.FirstReviewAt.Should().Be(new DateTime(2026, 12, 2, 15, 0, 0, DateTimeKind.Utc));
        (await db.Reviews.CountAsync(r => r.PullRequestId == pullRequest.Id)).Should().Be(1);
        (await db.Deployments.SingleAsync(d => d.RepositoryId == repositoryId)).Status.Should().Be("success");
        (await db.PipelineRuns.SingleAsync(p => p.RepositoryId == repositoryId)).Conclusion.Should().Be("success");
        (await db.Issues.SingleAsync(i => i.RepositoryId == repositoryId)).Labels.Should().Be("bug");
    }

    [Fact]
    public async Task Sync_FindsCommitsWrittenBeforeTheLastSyncButMergedAfterIt()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var (project, firstJob) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");
        await factory.RunSyncAsync(firstJob);

        // A branch written on 1 December is merged now: its commit keeps its old date.
        var api = $"https://api.github.com/repos/acme/{repo}";
        factory.ProviderApi.Respond($"{api}/commits?per_page=100&sha=main", HttpStatusCode.OK, $$$$"""
            [{"sha":"m3{{{{repo}}}}","parents":[{"sha":"b2"},{"sha":"c3"}],"author":{"login":"omar"},"commit":{"author":{"name":"Omar","date":"2026-12-20T10:00:00Z"}}},
             {"sha":"c3{{{{repo}}}}","parents":[{"sha":"a1"}],"author":{"login":"omar"},"commit":{"author":{"name":"Omar","date":"2026-12-01T11:00:00Z"}}},
             {"sha":"b2{{{{repo}}}}","parents":[{"sha":"a1"}],"author":null,"commit":{"author":{"name":"Yassir","date":"2026-12-02T10:00:00+01:00"}}},
             {"sha":"a1{{{{repo}}}}","parents":[],"author":{"login":"omar"},"commit":{"author":{"name":"Omar","date":"2026-12-01T10:00:00Z"}}}]
            """);
        factory.ProviderApi.Respond($"{api}/commits/c3{repo}", HttpStatusCode.OK, """{"stats":{"additions":40,"deletions":0}}""");
        factory.ProviderApi.Respond($"{api}/commits/m3{repo}", HttpStatusCode.OK, """{"stats":{"additions":40,"deletions":0}}""");
        var second = (await (await client.PostAsync($"/api/v1/projects/{project}/sync", null)).Content.ReadFromJsonAsync<SyncJobResponse>())!;
        await factory.RunSyncAsync(second.Id);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, firstJob);
        var commits = await db.Commits.Where(c => c.RepositoryId == repositoryId).ToListAsync();
        commits.Should().HaveCount(4);
        commits.Sum(c => c.Additions).Should().Be(55, "the 40 lines of the merged branch count once, not again in the merge commit");
        commits.Should().ContainSingle(c => c.IsMerge).Which.Sha.Should().StartWith("m3");
    }

    [Fact]
    public async Task Sync_RepairsMergeCommitsCollectedBeforeTheyWereRecognised()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var (project, firstJob) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");
        await factory.RunSyncAsync(firstJob);
        factory.ProviderApi.Respond($"https://api.github.com/repos/acme/{repo}/commits?per_page=100&sha=main", HttpStatusCode.OK, $$$$"""
            [{"sha":"a1{{{{repo}}}}","parents":[{"sha":"x"},{"sha":"y"}],"commit":{"author":{"name":"Omar","date":"2026-12-01T10:00:00Z"}}}]
            """);

        var second = (await (await client.PostAsync($"/api/v1/projects/{project}/sync", null)).Content.ReadFromJsonAsync<SyncJobResponse>())!;
        await factory.RunSyncAsync(second.Id);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, firstJob);
        var commit = await db.Commits.SingleAsync(c => c.RepositoryId == repositoryId && c.Sha == $"a1{repo}");
        (commit.IsMerge, commit.Additions, commit.Deletions).Should().Be((true, 0, 0));
    }

    [Fact]
    public async Task Sync_StoresTheParentsOfGitHubCommits()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        RespondWithAMergedBranch(repo);
        var (_, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");

        await factory.RunSyncAsync(jobId);

        (await ParentsAsync(jobId)).Should().BeEquivalentTo(new Dictionary<string, string?>
        {
            [$"m3{repo}"] = "b2,c3",
            [$"c3{repo}"] = "a1",
            [$"b2{repo}"] = "a1",
            [$"a1{repo}"] = "",
        });
    }

    [Fact]
    public async Task Sync_StoresTheParentsOfGitLabCommits()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (path, token, _) = GitLabRepository("""
            [{"id":"c3","parent_ids":["c1","c2"],"author_name":"Omar","authored_date":"2026-12-02T09:00:00Z"},
             {"id":"c2","parent_ids":["c1"],"author_name":"Omar","authored_date":"2026-12-01T09:00:00Z"},
             {"id":"c1","parent_ids":[],"author_name":"Omar","authored_date":"2026-11-30T09:00:00Z"}]
            """);
        var (_, jobId) = await AddRepositoryAsync(client, $"https://gitlab.com/{path}", token);

        await factory.RunSyncAsync(jobId);

        (await ParentsAsync(jobId)).Should().BeEquivalentTo(new Dictionary<string, string?> { ["c3"] = "c1,c2", ["c2"] = "c1", ["c1"] = "" });
    }

    [Fact]
    public async Task Sync_FillsTheParentsOfCommitsCollectedBefore()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var (project, firstJob) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");
        await factory.RunSyncAsync(firstJob);
        (await ParentsAsync(firstJob)).Values.Should().OnlyContain(p => p == null, "the first answer gave no parents");
        RespondWithAMergedBranch(repo);

        var second = (await (await client.PostAsync($"/api/v1/projects/{project}/sync", null)).Content.ReadFromJsonAsync<SyncJobResponse>())!;
        await factory.RunSyncAsync(second.Id);

        var parents = await ParentsAsync(firstJob);
        (parents[$"a1{repo}"], parents[$"b2{repo}"]).Should().Be(("", "a1"));
        factory.ProviderApi.Requests.Count(u => u.AbsolutePath == $"/repos/acme/{repo}/commits/a1{repo}").Should().Be(1, "its lines are already known");
    }

    [Fact]
    public async Task Sync_ReadsTheDateOfGitHubBranchesOnlyWhenTheyMove()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var api = $"https://api.github.com/repos/acme/{repo}";
        factory.ProviderApi.Respond($"{api}/branches?per_page=100", HttpStatusCode.OK, $$$$"""[{"name":"main","commit":{"sha":"a1{{{{repo}}}}"}},{"name":"old","commit":{"sha":"z9{{{{repo}}}}"}}]""");
        factory.ProviderApi.Respond($"{api}/commits/z9{repo}", HttpStatusCode.OK, """{"commit":{"committer":{"date":"2026-09-01T10:00:00Z"}}}""");
        var (project, firstJob) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");
        await factory.RunSyncAsync(firstJob);
        var second = (await (await client.PostAsync($"/api/v1/projects/{project}/sync", null)).Content.ReadFromJsonAsync<SyncJobResponse>())!;
        await factory.RunSyncAsync(second.Id);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, firstJob);
        var dates = await db.Branches.Where(b => b.RepositoryId == repositoryId).ToDictionaryAsync(b => b.Name, b => b.LastCommitAt);
        dates["main"].Should().Be(new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc), "its tip is a collected commit");
        dates["old"].Should().Be(new DateTime(2026, 9, 1, 10, 0, 0, DateTimeKind.Utc));
        factory.ProviderApi.Requests.Count(u => u.AbsolutePath == $"/repos/acme/{repo}/commits/z9{repo}").Should().Be(1, "the branch did not move");
    }

    [Fact]
    public async Task SecondSync_IsIncrementalAndCreatesNoDuplicates()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var (project, firstJob) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");
        await factory.RunSyncAsync(firstJob);

        var response = await client.PostAsync($"/api/v1/projects/{project}/sync", null);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var second = (await response.Content.ReadFromJsonAsync<SyncJobResponse>())!;
        second.Id.Should().NotBe(firstJob);
        second.Trigger.Should().Be("Manual");
        await factory.RunSyncAsync(second.Id);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, firstJob);
        (await db.Commits.CountAsync(c => c.RepositoryId == repositoryId)).Should().Be(2);
        (await db.PullRequests.CountAsync(p => p.RepositoryId == repositoryId)).Should().Be(1);
        (await db.Branches.CountAsync(b => b.RepositoryId == repositoryId)).Should().Be(2);
        (await db.SyncJobs.IgnoreQueryFilters().SingleAsync(j => j.Id == second.Id)).Status.Should().Be(SyncJobStatus.Succeeded);
        factory.ProviderApi.Requests.Should().Contain(u => u.AbsoluteUri.Contains($"/repos/acme/{repo}/issues?", StringComparison.Ordinal)
            && u.Query.Contains("since=", StringComparison.Ordinal));
        factory.ProviderApi.Requests.Count(u => u.AbsolutePath == $"/repos/acme/{repo}/commits/a1{repo}").Should().Be(1, "a known commit costs no second stats call");
    }

    [Fact]
    public async Task Sync_WhenTheQuotaRunsOut_IsPartialAndResumesWhenTheQuotaIsReset()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var reset = DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds();
        factory.ProviderApi.Respond($"https://api.github.com/repos/acme/{repo}/releases?per_page=100", HttpStatusCode.TooManyRequests, "{}", $"X-RateLimit-Reset: {reset}");
        var (project, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");

        await factory.RunSyncAsync(jobId);

        var job = await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}");
        job!.Status.Should().Be("Partial");
        job.ResumeAt.Should().BeCloseTo(DateTimeOffset.FromUnixTimeSeconds(reset).UtcDateTime, TimeSpan.FromMinutes(1));
        job.Resources.Single(r => r.Name == "commits").Status.Should().Be("Succeeded");
        factory.SyncScheduler.Scheduled.Should().ContainKey(jobId);
        (await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}"))!.Status.Should().Be("Analyzing");

        // The quota is back: the same job resumes and finishes.
        factory.ProviderApi.Respond($"https://api.github.com/repos/acme/{repo}/releases?per_page=100", HttpStatusCode.OK, "[]");
        await factory.RunSyncAsync(jobId);
        (await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}"))!.Status.Should().Be("Succeeded");
    }

    [Fact]
    public async Task Sync_WhenOneResourceKeepsFailing_IsPartialButTheProjectIsReady()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        factory.ProviderApi.Respond($"https://api.github.com/repos/acme/{repo}/branches?per_page=100", HttpStatusCode.InternalServerError);
        var (project, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");

        await factory.RunSyncAsync(jobId);

        var job = await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}");
        job!.Status.Should().Be("Partial");
        job.Resources.Single(r => r.Name == "branches").Status.Should().Be("Failed");
        job.Error.Should().NotBeNullOrEmpty();
        (await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}"))!.Status.Should().Be("Ready");
    }

    [Fact]
    public async Task Sync_WithARevokedToken_FailsAndMarksTheProjectAccessLost()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (path, token, projectApi) = GitLabRepository();
        var (project, jobId) = await AddRepositoryAsync(client, $"https://gitlab.com/{path}", token);
        factory.ProviderApi.Respond(projectApi, HttpStatusCode.Unauthorized, """{"message":"401 Unauthorized"}""", token: token);

        await factory.RunSyncAsync(jobId);

        var job = await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}");
        job!.Status.Should().Be("Failed");
        job.Error.Should().Contain("jeton");
        (await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}"))!.Status.Should().Be("AccessLost");
        var credentials = await client.GetFromJsonAsync<List<FlowLens.Application.Credentials.CredentialResponse>>("/api/v1/credentials");
        credentials!.Single(c => c.Host == "gitlab.com").Status.Should().Be("Invalid");
    }

    [Fact]
    public async Task Sync_WhenTheRepositoryWasDeleted_FailsWithAccessLost()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var repo = GitHubRepository();
        var (project, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{repo}");
        factory.ProviderApi.Respond($"https://api.github.com/repos/acme/{repo}", HttpStatusCode.NotFound);

        await factory.RunSyncAsync(jobId);

        (await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}"))!.Status.Should().Be("Failed");
        (await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}"))!.Status.Should().Be("AccessLost");
    }

    [Fact]
    public async Task FullSync_OfAGitLabProject_ReadsMergeRequestsApprovalsAndSizes()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (path, token, _) = GitLabRepository();
        var (_, jobId) = await AddRepositoryAsync(client, $"https://gitlab.com/{path}", token);

        await factory.RunSyncAsync(jobId);

        var job = await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}");
        job!.Status.Should().Be("Succeeded");
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, jobId);
        var commit = await db.Commits.SingleAsync(c => c.RepositoryId == repositoryId);
        (commit.AuthorName, commit.Additions, commit.Deletions).Should().Be(("Omar", 7, 3));
        var mergeRequest = await db.PullRequests.SingleAsync(p => p.RepositoryId == repositoryId);
        (mergeRequest.State, mergeRequest.Additions, mergeRequest.Deletions).Should().Be(("Merged", 2, 1));
        mergeRequest.FirstCommitAt.Should().Be(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        mergeRequest.FirstReviewAt.Should().Be(new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc));
        (await db.PipelineRuns.SingleAsync(p => p.RepositoryId == repositoryId)).Conclusion.Should().Be("failure");
        (await db.Branches.SingleAsync(b => b.RepositoryId == repositoryId)).LastCommitAt.Should().NotBeNull();
    }

    /// <summary>GitLab answers 401 without a token to some lists of a public project: notes, deployments.</summary>
    [Fact]
    public async Task FullSync_OfAPublicGitLabProjectWithoutToken_SkipsWhatGitLabHides()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var path = $"team/public-{Guid.NewGuid():N}";
        var id = Random.Shared.Next();
        var api = $"https://gitlab.com/api/v4/projects/{id}";
        void Json(string url, string json) => factory.ProviderApi.Respond(url, HttpStatusCode.OK, json);
        void Hidden(string url) => factory.ProviderApi.Respond(url, HttpStatusCode.Unauthorized, """{"message":"401 Unauthorized"}""");
        Json($"https://gitlab.com/api/v4/projects/{Uri.EscapeDataString(path)}", $$"""{"id":{{id}},"path_with_namespace":"{{path}}","web_url":"https://gitlab.com/{{path}}","visibility":"public","default_branch":"main"}""");
        Json($"{api}/repository/commits?with_stats=true&per_page=100&ref_name=main*", """
            [{"id":"c1","author_name":"Omar","authored_date":"2026-12-01T09:00:00Z","stats":{"additions":7,"deletions":3}}]
            """);
        Json($"{api}/merge_requests?state=all&scope=all&order_by=updated_at&sort=desc&per_page=100*", """
            [{"iid":3,"title":"Fix","state":"merged","source_branch":"fix","target_branch":"main","author":{"username":"omar"},
              "created_at":"2026-12-01T10:00:00Z","updated_at":"2026-12-02T13:00:00Z","merged_at":"2026-12-02T13:00:00Z","closed_at":null}]
            """);
        Json($"{api}/merge_requests/3/commits?per_page=100", """[{"authored_date":"2026-12-01T08:00:00Z"}]""");
        Hidden($"{api}/merge_requests/3/notes?sort=asc&per_page=100");
        Json($"{api}/pipelines?per_page=100*", """[{"id":51,"ref":"main","status":"success","created_at":"2026-12-02T13:01:00Z","updated_at":"2026-12-02T13:06:00Z"}]""");
        Hidden($"{api}/deployments?order_by=updated_at&sort=desc&per_page=100*");
        var (project, jobId) = await AddRepositoryAsync(client, $"https://gitlab.com/{path}");

        await factory.RunSyncAsync(jobId);

        var job = await client.GetFromJsonAsync<SyncJobResponse>($"/api/v1/sync-jobs/{jobId}");
        job!.Error.Should().BeNull();
        job.Status.Should().Be("Succeeded");
        job.Resources.Where(r => r.Count > 0).Select(r => (r.Name, r.Count)).Should().Equal(("commits", 1), ("pullRequests", 1), ("pipelines", 1));
        (await client.GetFromJsonAsync<ProjectResponse>($"/api/v1/projects/{project}"))!.Status.Should().Be("Ready");
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, jobId);
        var mergeRequest = await db.PullRequests.SingleAsync(p => p.RepositoryId == repositoryId);
        mergeRequest.FirstCommitAt.Should().Be(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        mergeRequest.FirstReviewAt.Should().BeNull();
    }

    /// <summary>
    /// The repository, jobs, cursors and activity go with the project through ON DELETE CASCADE in PostgreSQL (the
    /// in-memory test database does not run it, so only the API side is checked here).
    /// </summary>
    [Fact]
    public async Task DeletingAnAnalysedProject_Returns204AndHidesItsSyncJobs()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (project, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{GitHubRepository()}");
        await factory.RunSyncAsync(jobId);

        var response = await client.DeleteAsync($"/api/v1/projects/{project}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/v1/projects/{project}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.GetAsync($"/api/v1/sync-jobs/{jobId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StartSync_WhileOneIsWaiting_ReturnsTheSameJob()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var (project, jobId) = await AddRepositoryAsync(client, $"https://github.com/acme/{GitHubRepository()}");

        var response = await client.PostAsync($"/api/v1/projects/{project}/sync", null);

        (await response.Content.ReadFromJsonAsync<SyncJobResponse>())!.Id.Should().Be(jobId);
        var history = await client.GetFromJsonAsync<List<SyncJobResponse>>($"/api/v1/projects/{project}/sync-jobs");
        history.Should().ContainSingle().Which.Trigger.Should().Be("Initial");
    }

    [Fact]
    public async Task StartSync_OnAProjectWithoutRepository_Returns422()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);

        var response = await client.PostAsync($"/api/v1/projects/{project}/sync", null);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.Content.ReadAsStringAsync()).Should().Contain("project-without-repository");
    }

    [Fact]
    public async Task SyncJobs_OfAnotherUser_AreNotFound()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        var (project, jobId) = await AddRepositoryAsync(alice, $"https://github.com/acme/{GitHubRepository()}");

        (await bob.GetAsync($"/api/v1/sync-jobs/{jobId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.GetAsync($"/api/v1/projects/{project}/sync-jobs")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.PostAsync($"/api/v1/projects/{project}/sync", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>A public GitHub repository with one of everything (and an issue that is really a pull request).</summary>
    private string GitHubRepository()
    {
        var repo = $"repo{Guid.NewGuid():N}";
        var api = $"https://api.github.com/repos/acme/{repo}";
        void Json(string url, string json) => factory.ProviderApi.Respond(url, HttpStatusCode.OK, json);

        Json(api, $$"""{"id":{{Random.Shared.Next()}},"full_name":"acme/{{repo}}","html_url":"https://github.com/acme/{{repo}}","private":false,"default_branch":"main"}""");
        Json($"{api}/commits?per_page=100&sha=main*", $$$$"""
            [{"sha":"a1{{{{repo}}}}","author":{"login":"omar"},"commit":{"author":{"name":"Omar","date":"2026-12-01T10:00:00Z"}}},
             {"sha":"b2{{{{repo}}}}","author":null,"commit":{"author":{"name":"Yassir","date":"2026-12-02T10:00:00+01:00"}}}]
            """);
        Json($"{api}/commits/a1{repo}", """{"stats":{"additions":10,"deletions":2}}""");
        Json($"{api}/commits/b2{repo}", """{"stats":{"additions":5,"deletions":1}}""");
        Json($"{api}/pulls?state=all&sort=updated&direction=desc&per_page=100", """
            [{"number":1,"title":"Add login","state":"closed","head":{"ref":"feature"},"base":{"ref":"main"},"user":{"login":"omar"},
              "created_at":"2026-12-02T08:00:00Z","updated_at":"2026-12-03T10:00:00Z","merged_at":"2026-12-03T10:00:00Z","closed_at":"2026-12-03T10:00:00Z"}]
            """);
        Json($"{api}/pulls/1", """{"additions":30,"deletions":4}""");
        Json($"{api}/pulls/1/commits?per_page=1", """[{"commit":{"author":{"date":"2026-12-02T09:00:00Z"}}}]""");
        Json($"{api}/pulls/1/reviews?per_page=100", """[{"id":11,"user":{"login":"yassir"},"state":"APPROVED","submitted_at":"2026-12-02T15:00:00Z"}]""");
        Json($"{api}/actions/runs?per_page=100*", """
            {"workflow_runs":[{"id":21,"name":"CI","head_branch":"main","status":"completed","conclusion":"success",
              "run_started_at":"2026-12-03T10:05:00Z","updated_at":"2026-12-03T10:09:00Z"}]}
            """);
        Json($"{api}/deployments?per_page=100", $$"""[{"id":31,"environment":"production","sha":"a1{{repo}}","created_at":"2026-12-03T11:00:00Z"}]""");
        Json($"{api}/deployments/31/statuses?per_page=1", """[{"state":"success"}]""");
        Json($"{api}/releases?per_page=100", """
            [{"tag_name":"v1.0.0","prerelease":false,"published_at":"2026-12-03T12:00:00Z"},{"tag_name":"v1.1.0","prerelease":false,"published_at":null}]
            """);
        Json($"{api}/issues?state=all&per_page=100*", """
            [{"number":5,"state":"closed","labels":[{"name":"bug"}],"created_at":"2026-12-01T10:00:00Z","closed_at":"2026-12-02T10:00:00Z"},
             {"number":1,"state":"closed","pull_request":{},"labels":[],"created_at":"2026-12-02T08:00:00Z"}]
            """);
        Json($"{api}/branches?per_page=100", """[{"name":"main"},{"name":"feature"}]""");
        return repo;
    }

    /// <summary>A private GitLab project readable with its own token.</summary>
    private (string Path, string Token, string ProjectApi) GitLabRepository(string? commits = null)
    {
        var path = $"team/app-{Guid.NewGuid():N}";
        var token = $"glpat-{Guid.NewGuid():N}";
        var id = Random.Shared.Next();
        var projectApi = $"https://gitlab.com/api/v4/projects/{Uri.EscapeDataString(path)}";
        var api = $"https://gitlab.com/api/v4/projects/{id}";
        void Json(string url, string json) => factory.ProviderApi.Respond(url, HttpStatusCode.OK, json, token: token);

        Json("https://gitlab.com/api/v4/user", """{"username":"omar"}""");
        Json(projectApi, $$"""{"id":{{id}},"path_with_namespace":"{{path}}","web_url":"https://gitlab.com/{{path}}","visibility":"private","default_branch":"main"}""");
        Json($"{api}/repository/commits?with_stats=true&per_page=100&ref_name=main*", commits ?? """
            [{"id":"c1","author_name":"Omar","author_email":"omar@example.com","authored_date":"2026-12-01T09:00:00+01:00","stats":{"additions":7,"deletions":3}}]
            """);
        Json($"{api}/merge_requests?state=all&scope=all&order_by=updated_at&sort=desc&per_page=100*", """
            [{"iid":3,"title":"Fix","state":"merged","source_branch":"fix","target_branch":"main","author":{"username":"omar"},
              "created_at":"2026-12-01T10:00:00Z","updated_at":"2026-12-02T13:00:00Z","merged_at":"2026-12-02T13:00:00Z","closed_at":null}]
            """);
        Json($"{api}/merge_requests/3/commits?per_page=100", """[{"authored_date":"2026-12-01T09:30:00Z"},{"authored_date":"2026-12-01T08:00:00Z"}]""");
        Json($"{api}/merge_requests/3/diffs?per_page=100", """[{"diff":"--- a/x\n+++ b/x\n@@ -1 +1,2 @@\n-old\n+new\n+more\n"}]""");
        Json($"{api}/merge_requests/3/notes?sort=asc&per_page=100", """
            [{"id":41,"system":false,"body":"LGTM","created_at":"2026-12-02T11:00:00Z","author":{"username":"yassir"}},
             {"id":42,"system":true,"body":"approved this merge request","created_at":"2026-12-02T12:00:00Z","author":{"username":"yassir"}}]
            """);
        Json($"{api}/pipelines?per_page=100*", """[{"id":51,"ref":"main","status":"failed","created_at":"2026-12-02T13:01:00Z","updated_at":"2026-12-02T13:06:00Z"}]""");
        Json($"{api}/repository/branches?per_page=100", """[{"name":"main","commit":{"committed_date":"2026-12-02T13:00:00Z"}}]""");
        return (path, token, projectApi);
    }

    private static async Task<(Guid Project, Guid JobId)> AddRepositoryAsync(HttpClient client, string url, string? token = null)
    {
        var project = await CreateProjectAsync(client);
        var response = await client.PostAsJsonAsync($"/api/v1/projects/{project}/repository", new AddRepositoryRequest(url, token, null));
        response.StatusCode.Should().Be(HttpStatusCode.Accepted, await response.Content.ReadAsStringAsync());
        return (project, (await response.Content.ReadFromJsonAsync<AddRepositoryResponse>())!.SyncJobId);
    }

    private static async Task<Guid> CreateProjectAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest($"Projet {Guid.NewGuid():N}", null));
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!.Id;
    }

    /// <summary>a1 is the first commit, b2 and c3 follow it on two branches, m3 merges them.</summary>
    private void RespondWithAMergedBranch(string repo) =>
        factory.ProviderApi.Respond($"https://api.github.com/repos/acme/{repo}/commits?per_page=100&sha=main", HttpStatusCode.OK, $$$$"""
            [{"sha":"m3{{{{repo}}}}","parents":[{"sha":"b2"},{"sha":"c3"}],"commit":{"author":{"name":"Omar","date":"2026-12-20T10:00:00Z"}}},
             {"sha":"c3{{{{repo}}}}","parents":[{"sha":"a1"}],"commit":{"author":{"name":"Omar","date":"2026-12-01T11:00:00Z"}}},
             {"sha":"b2{{{{repo}}}}","parents":[{"sha":"a1"}],"commit":{"author":{"name":"Yassir","date":"2026-12-02T10:00:00+01:00"}}},
             {"sha":"a1{{{{repo}}}}","parents":[],"commit":{"author":{"name":"Omar","date":"2026-12-01T10:00:00Z"}}}]
            """);

    private async Task<Dictionary<string, string?>> ParentsAsync(Guid jobId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repositoryId = await RepositoryIdAsync(db, jobId);
        return await db.Commits.Where(c => c.RepositoryId == repositoryId).ToDictionaryAsync(c => c.Sha, c => c.ParentShas);
    }

    private static Task<Guid> RepositoryIdAsync(AppDbContext db, Guid jobId) =>
        db.SyncJobs.IgnoreQueryFilters().Where(j => j.Id == jobId).Select(j => j.RepositoryId).SingleAsync();
}
