using System.Net;
using System.Net.Http.Json;
using FlowLens.Application.Metrics;
using FlowLens.Application.Projects;
using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FlowLens.IntegrationTests.Metrics;

[Collection(ApiTestGroup.Name)]
public sealed class DoraMetricsTests(FlowLensApiFactory factory)
{
    /// <summary>Exactly 4 weeks, in the past: the period is cut at "now".</summary>
    private const string November = "?from=2026-11-01T00:00:00Z&to=2026-11-29T00:00:00Z";

    [Fact]
    public async Task Dora_WithProductionDeployments_IsDirect()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Commits.AddRange(
                Commit(repo, "c1", At(1, 0), ""),
                Commit(repo, "c2", At(2, 12), "c1"),
                Commit(repo, "c3", At(4, 10), "c2"),
                Commit(repo, "c4", At(6, 10), "c3"));
            db.Deployments.AddRange(
                Deployment(repo, "c1", At(2, 10), "success"),
                Deployment(repo, "c2", At(3, 10), "failure"),
                Deployment(repo, "c2", At(3, 16), "success"),
                Deployment(repo, "c3", At(5, 10), "success"),
                Deployment(repo, "c4", At(6, 20), "success"),
                Deployment(repo, "c4", At(7, 10), "in_progress"),
                Deployment(repo, "c4", At(7, 10), "failure", "staging"));
            db.PullRequests.AddRange(Enumerable.Range(1, 5).Select(i => MergedPullRequest(repo, i, At(i, 8), At(i, 9), i == 1 ? "hotfix/login" : "feat/x")));
        });

        var dora = await GetAsync(client, project, November);

        dora.DeploymentSource.Should().Be("DEPLOYMENTS");
        dora.Metrics.Should().Equal(
            new DoraMetric("deploymentFrequency", 1, "per_week", "DIRECT", "HIGH", 4, 1, null),
            new DoraMetric("changeLeadTime", 24, "hours", "DIRECT", "HIGH", 3, 3, null),
            new DoraMetric("changeFailureRate", 20, "percent", "DIRECT", "LOW", 5, 5, null),
            new DoraMetric("failedDeploymentRecoveryTime", null, "hours", "INSUFFICIENT_DATA", null, 1, 3, null),
            new DoraMetric("deploymentReworkRate", 20, "percent", "PROXY", null, 5, 5, null));
    }

    [Fact]
    public async Task Dora_CountsReplacedDeploymentsAsSuccesses()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Deployments.AddRange(
            Deployment(repo, null, At(2, 10), "inactive"),
            Deployment(repo, null, At(3, 10), "inactive"),
            Deployment(repo, null, At(4, 10), "success")));

        (await GetAsync(client, project, November)).Metrics[0].Events.Should().Be(3);
    }

    [Fact]
    public async Task Dora_FallsBackToReleases()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Commits.Add(Commit(repo, "c1", At(1, 0), ""));
            db.Releases.AddRange(
                new Release { RepositoryId = repo, TagName = "v1", PublishedAt = At(2, 0) },
                new Release { RepositoryId = repo, TagName = "v2-rc", IsPrerelease = true, PublishedAt = At(3, 0) },
                new Release { RepositoryId = repo, TagName = "v2", PublishedAt = At(9, 0) });
            db.Deployments.Add(Deployment(repo, "c1", At(5, 0), "failure"));
            db.PullRequests.AddRange(
                MergedPullRequest(repo, 1, At(2, 0), At(2, 10)),
                MergedPullRequest(repo, 2, At(3, 0), At(3, 20)),
                MergedPullRequest(repo, 3, At(4, 0), At(5, 6)),
                MergedPullRequest(repo, 4, null, At(6, 0)),
                MergedPullRequest(repo, 5, At(4, 0), At(20, 0), target: "develop"));
        });

        var dora = await GetAsync(client, project, November);

        dora.DeploymentSource.Should().Be("RELEASES", "a repository whose deployments all failed has never delivered that way");
        dora.Metrics[0].Should().Be(new DoraMetric("deploymentFrequency", 0.5, "per_week", "PROXY", "MEDIUM", 2, 1, null));
        dora.Metrics[1].Should().Be(new DoraMetric("changeLeadTime", 20, "hours", "PROXY", "ELITE", 3, 3, null));
    }

    [Fact]
    public async Task Dora_FallsBackToDeliveryPipelines()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.PipelineRuns.AddRange(
            Run(repo, "Deploy site", "main", "success", At(2, 0)),
            Run(repo, "Deploy site", "feature", "success", At(3, 0)),
            Run(repo, "CI", "main", "failure", At(4, 0)),
            Run(repo, "CI", "main", "success", At(4, 2)),
            Run(repo, "CI", "main", "failure", At(5, 0)),
            Run(repo, "CI", "main", "success", At(5, 4)),
            Run(repo, "CI", "main", "failure", At(6, 0)),
            Run(repo, "CI", "main", "success", At(6, 6)),
            Run(repo, null, "main", "success", At(7, 0)),
            Run(repo, "CI", "main", "cancelled", At(8, 0))));

        var dora = await GetAsync(client, project, November);

        dora.DeploymentSource.Should().Be("PIPELINES");
        (dora.Metrics[0].Events, dora.Metrics[0].Basis).Should().Be((1, "PROXY"));
        dora.Metrics[2].Should().Be(new DoraMetric("changeFailureRate", 37.5, "percent", "PROXY", "LOW", 8, 5, null));
        dora.Metrics[3].Should().Be(new DoraMetric("failedDeploymentRecoveryTime", 4, "hours", "PROXY", "HIGH", 3, 3, null));
    }

    [Fact]
    public async Task Dora_SourceDoesNotChangeWithThePeriod()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Deployments.Add(Deployment(repo, null, At(2, 0).AddMonths(-3), "success"));
            db.Releases.Add(new Release { RepositoryId = repo, TagName = "v1", PublishedAt = At(2, 0) });
        });

        var dora = await GetAsync(client, project, November);

        dora.DeploymentSource.Should().Be("DEPLOYMENTS");
        dora.Metrics[0].Should().Be(new DoraMetric("deploymentFrequency", null, "per_week", "UNAVAILABLE", null, 0, 1, "Aucun déploiement sur la période"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Dora_WithoutAnyData_IsUnavailableNeverZero(bool withRepository)
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = withRepository ? await SeedAsync(client, (_, _) => { }) : await CreateProjectAsync(client);

        var dora = await GetAsync(client, project, November);

        dora.DeploymentSource.Should().Be("UNAVAILABLE");
        dora.Metrics.Should().HaveCount(5).And.OnlyContain(m => m.Basis == "UNAVAILABLE" && m.Value == null && m.Level == null);
        dora.Metrics.Select(m => m.Reason).Should().Equal(
            "Aucun déploiement, release ni pipeline de livraison trouvé",
            "Aucune PR fusionnée sur la période",
            "Aucun pipeline CI détecté",
            "Aucun pipeline CI détecté",
            "Aucune PR fusionnée sur la période");
    }

    [Fact]
    public async Task Dora_BelowTheMinimum_IsInsufficient()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.PullRequests.AddRange(
            MergedPullRequest(repo, 1, At(2, 0), At(2, 10)),
            MergedPullRequest(repo, 2, At(3, 0), At(3, 10))));

        (await GetAsync(client, project, November)).Metrics[1]
            .Should().Be(new DoraMetric("changeLeadTime", null, "hours", "INSUFFICIENT_DATA", null, 2, 3, null));
    }

    [Theory]
    [InlineData("success", "Aucun échec sur la période")]
    [InlineData("failure", "Aucun échec réparé sur la période")]
    public async Task Dora_SaysWhyThereIsNoRecoveryTime(string lastStatus, string reason)
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Deployments.AddRange(
            Deployment(repo, null, At(2, 0), "success"),
            Deployment(repo, null, At(3, 0), lastStatus)));

        (await GetAsync(client, project, November)).Metrics[3].Reason.Should().Be(reason);
    }

    [Fact]
    public async Task Dora_WithUnknownParents_AsksForANewAnalysis()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Commits.AddRange(Commit(repo, "c1", At(1, 0), null), Commit(repo, "c2", At(2, 0), null));
            db.Deployments.AddRange(Deployment(repo, "c1", At(2, 0), "success"), Deployment(repo, "c2", At(3, 0), "success"));
        });

        (await GetAsync(client, project, November)).Metrics[1]
            .Should().Be(new DoraMetric("changeLeadTime", null, "hours", "UNAVAILABLE", null, 0, 3, "Relancez une analyse pour calculer ce délai"));
    }

    /// <summary>After a forced push, the old commits are never listed again: their parents stay unknown for ever.</summary>
    [Fact]
    public async Task Dora_IgnoresAbandonedCommitsWithUnknownParents()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Commits.AddRange(
                Commit(repo, "gone", At(1, 0), null),
                Commit(repo, "c1", At(1, 0), ""),
                Commit(repo, "c2", At(2, 0), "c1"),
                Commit(repo, "c3", At(2, 0), "c2"),
                Commit(repo, "c4", At(2, 0), "c3"));
            db.Deployments.AddRange(Deployment(repo, "c1", At(2, 0), "success"), Deployment(repo, "c4", At(3, 0), "success"));
        });

        (await GetAsync(client, project, November)).Metrics[1].Value.Should().Be(24);
    }

    [Fact]
    public async Task Dora_WhenNothingNewWasDelivered_SaysSo()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Commits.Add(Commit(repo, "c1", At(1, 0), ""));
            db.Deployments.Add(Deployment(repo, "c1", At(2, 0), "success"));
        });

        (await GetAsync(client, project, November)).Metrics[1].Reason.Should().Be("Aucun commit livré sur la période");
    }

    [Fact]
    public async Task Dora_OfAYoungProject_DividesByItsAge()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var now = DateTime.UtcNow;
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.Commits.Add(Commit(repo, "c1", now.AddDays(-10), ""));
            db.Deployments.AddRange(Deployment(repo, "c1", now.AddDays(-2), "success"), Deployment(repo, "c1", now.AddDays(-1), "success"));
        });

        // The end is in the future: neither the 20 days before the project nor those to come count.
        var dora = await GetAsync(client, project, $"?from={now.AddDays(-30):yyyy-MM-ddTHH:mm:ssZ}&to={now.AddDays(30):yyyy-MM-ddTHH:mm:ssZ}");

        dora.Metrics[0].Value.Should().BeApproximately(1.4, 0.01);
    }

    [Fact]
    public async Task Dora_WithoutAKnownDefaultBranch_CountsEveryPullRequest()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(
            client,
            (db, repo) => db.PullRequests.AddRange(Enumerable.Range(1, 3).Select(i => MergedPullRequest(repo, i, At(i, 0), At(i, 5)))),
            defaultBranch: null);

        (await GetAsync(client, project, November)).Metrics[1].Value.Should().Be(5);
    }

    [Fact]
    public async Task Dora_IsCachedUntilTheNextSync()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Deployments.Add(Deployment(repo, null, At(2, 0), "success")));
        (await GetAsync(client, project, November)).Metrics[0].Events.Should().Be(1);

        await UpdateAsync(project, (db, repository) => db.Deployments.Add(Deployment(repository.Id, null, At(3, 0), "success")));
        (await GetAsync(client, project, November)).Metrics[0].Events.Should().Be(1, "the answer comes from the cache");

        await UpdateAsync(project, (_, repository) => repository.LastSyncedAt = DateTime.UtcNow);
        (await GetAsync(client, project, November)).Metrics[0].Events.Should().Be(2, "an analysis has finished");
    }

    [Fact]
    public async Task Dora_OfAnotherUsersProject_IsNotFoundEvenWhenCached()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(alice, (db, repo) => db.Deployments.Add(Deployment(repo, null, At(2, 0), "success")));
        await GetAsync(alice, project, November);

        (await bob.GetAsync($"/api/v1/projects/{project}/metrics/dora{November}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Dora_WithFromAfterTo_Returns400()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);

        var response = await client.GetAsync($"/api/v1/projects/{project}/metrics/dora?from=2026-11-29T00:00:00Z&to=2026-11-01T00:00:00Z");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("invalid-period");
    }

    private static DateTime At(int day, int hour) => new(2026, 11, day, hour, 0, 0, DateTimeKind.Utc);

    private static Commit Commit(Guid repositoryId, string sha, DateTime at, string? parents) =>
        new() { RepositoryId = repositoryId, Sha = sha, AuthorLogin = "omar", AuthoredAt = at, ParentShas = parents, OnDefaultBranch = true };

    private static Deployment Deployment(Guid repositoryId, string? sha, DateTime at, string status, string environment = "production") =>
        new() { RepositoryId = repositoryId, ExternalId = Guid.NewGuid().ToString("N"), Environment = environment, Status = status, Sha = sha, CreatedAt = at };

    private static PipelineRun Run(Guid repositoryId, string? name, string branch, string conclusion, DateTime at) =>
        new() { RepositoryId = repositoryId, ExternalId = Guid.NewGuid().ToString("N"), Name = name, Branch = branch, Conclusion = conclusion, StartedAt = at, FinishedAt = at.AddMinutes(5) };

    private static PullRequest MergedPullRequest(Guid repositoryId, int number, DateTime? firstCommit, DateTime merged, string branch = "feat/x", string target = "main") =>
        new() { RepositoryId = repositoryId, Number = number, Title = "PR", State = "Merged", SourceBranch = branch, TargetBranch = target, CreatedAt = merged, FirstCommitAt = firstCommit, MergedAt = merged };

    private static async Task<DoraMetricsResponse> GetAsync(HttpClient client, Guid project, string query) =>
        (await client.GetFromJsonAsync<DoraMetricsResponse>($"/api/v1/projects/{project}/metrics/dora{query}"))!;

    private static async Task<Guid> CreateProjectAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest($"Projet {Guid.NewGuid():N}", null));
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!.Id;
    }

    private async Task<Guid> SeedAsync(HttpClient client, Action<AppDbContext, Guid> seed, string? defaultBranch = "main")
    {
        var project = await CreateProjectAsync(client);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repository = new Repository
        {
            ProjectId = project,
            Provider = GitProvider.GitHub,
            Host = "github.com",
            ExternalId = Guid.NewGuid().ToString("N"),
            FullPath = "acme/app",
            WebUrl = "https://github.com/acme/app",
            DefaultBranch = defaultBranch,
            CreatedAt = DateTime.UtcNow,
        };
        db.Repositories.Add(repository);
        seed(db, repository.Id);
        await db.SaveChangesAsync();
        return project;
    }

    private async Task UpdateAsync(Guid project, Action<AppDbContext, Repository> update)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        update(db, await db.Repositories.IgnoreQueryFilters().SingleAsync(r => r.ProjectId == project));
        await db.SaveChangesAsync();
    }
}
