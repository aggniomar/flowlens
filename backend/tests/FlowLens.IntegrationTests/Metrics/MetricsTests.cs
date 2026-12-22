using System.Net;
using System.Net.Http.Json;
using FlowLens.Application.Metrics;
using FlowLens.Application.Projects;
using FlowLens.Domain.Activity;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Persistence;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace FlowLens.IntegrationTests.Metrics;

[Collection(ApiTestGroup.Name)]
public sealed class MetricsTests(FlowLensApiFactory factory)
{
    private const string December = "?from=2026-12-01T00:00:00Z&to=2026-12-31T00:00:00Z";

    [Fact]
    public async Task Activity_ComputesCommitAndContributorKpis()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Commits.AddRange(
            Commit(repo, "omar", At(2, 10), 10, 2),
            Commit(repo, "omar", At(2, 15), 20, 0),
            Commit(repo, "yassir", At(4, 9), 5, 5)));

        var kpis = await GetActivityAsync(client, project, December);

        (kpis.Commits.Total, kpis.Commits.Additions, kpis.Commits.Deletions, kpis.Commits.AverageSize).Should().Be((3, 35, 7, 14.0));
        (kpis.Contributors.Active, kpis.Contributors.TopShare, kpis.Contributors.BusFactor, kpis.Contributors.ActiveDays).Should().Be((2, 66.7, 1, 2));
        kpis.Contributors.Distribution.Select(d => d.Author).Should().Equal("omar", "yassir");
        kpis.Commits.Heatmap.Should().Contain(new HeatmapCell(2, 10, 1), "02/12/2026 is a Wednesday");
    }

    [Fact]
    public async Task Activity_CountsMergeCommitsButNotInTheAverageSize()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            var merge = Commit(repo, "omar", At(3, 10), 0, 0);
            merge.IsMerge = true;
            db.Commits.AddRange(Commit(repo, "omar", At(2, 10), 10, 2), merge);
        });

        var commits = (await GetActivityAsync(client, project, December)).Commits;

        (commits.Total, commits.Additions, commits.AverageSize).Should().Be((2, 10, 12.0));
    }

    [Theory]
    [InlineData("Asia/Tokyo", 3, 8)]
    [InlineData("Nowhere/Unknown", 2, 23)]
    public async Task Activity_ShowsTheHeatmapInTheRequestedTimeZone(string timeZone, int day, int hour)
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Commits.Add(Commit(repo, "omar", At(2, 23), 1, 0)));

        var kpis = await GetActivityAsync(client, project, $"{December}&timeZone={Uri.EscapeDataString(timeZone)}");

        kpis.Commits.Heatmap.Should().Equal(new HeatmapCell(day, hour, 1));
    }

    [Fact]
    public async Task Activity_SplitsThePullRequestsOfThePeriodByOutcome()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.PullRequests.AddRange(
            new PullRequest { RepositoryId = repo, Number = 1, Title = "before the period", State = "Merged", CreatedAt = At(2, 8).AddMonths(-1), MergedAt = At(2, 9) },
            new PullRequest { RepositoryId = repo, Number = 2, Title = "merged", State = "Merged", CreatedAt = At(2, 8), MergedAt = At(3, 8) },
            new PullRequest { RepositoryId = repo, Number = 3, Title = "closed", State = "Closed", CreatedAt = At(2, 8), ClosedAt = At(3, 8) },
            new PullRequest { RepositoryId = repo, Number = 4, Title = "open", State = "Open", CreatedAt = At(2, 8) }));

        var pr = (await GetActivityAsync(client, project, December)).PullRequests;

        pr.Opened.Should().Be(3);
        pr.Outcomes.Should().Be(new PullRequestOutcomes(1, 1, 1), "the parts add up to the total");
        pr.Merged.Should().Be(2, "both were merged in the period");
    }

    [Fact]
    public async Task Activity_ComputesPullRequestTimes()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.PullRequests.AddRange(
            new PullRequest { RepositoryId = repo, Number = 1, Title = "a", State = "Merged", CreatedAt = At(2, 8), FirstReviewAt = At(2, 10), MergedAt = At(2, 12), Additions = 30, Deletions = 4 },
            new PullRequest { RepositoryId = repo, Number = 2, Title = "b", State = "Merged", CreatedAt = At(3, 8), MergedAt = At(3, 16), Additions = 300 },
            new PullRequest { RepositoryId = repo, Number = 3, Title = "c", State = "Open", CreatedAt = At(5, 8) }));

        var pr = (await GetActivityAsync(client, project, December)).PullRequests;

        (pr.Opened, pr.Merged, pr.OpenNow).Should().Be((3, 2, 1));
        (pr.CycleTimeHours, pr.TimeToFirstReviewHours, pr.ReviewToMergeHours).Should().Be((6.0, 2.0, 2.0));
        pr.MergedWithoutReviewRate.Should().Be(50);
        (pr.Sizes.S, pr.Sizes.M, pr.Sizes.L, pr.Sizes.Xl).Should().Be((1, 0, 1, 0));
    }

    [Fact]
    public async Task Activity_ComputesCiIssueReleaseAndBranchKpis()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) =>
        {
            db.PipelineRuns.AddRange(
                new PipelineRun { RepositoryId = repo, ExternalId = "1", Conclusion = "success", StartedAt = At(2, 10), FinishedAt = At(2, 10).AddMinutes(4) },
                new PipelineRun { RepositoryId = repo, ExternalId = "2", Conclusion = "failure", StartedAt = At(3, 10), FinishedAt = At(3, 10).AddMinutes(6) },
                new PipelineRun { RepositoryId = repo, ExternalId = "3", Conclusion = "success", StartedAt = At(4, 10), FinishedAt = At(4, 10).AddMinutes(8) });
            db.Issues.AddRange(
                new Issue { RepositoryId = repo, Number = 1, State = "Closed", CreatedAt = At(2, 0), ClosedAt = At(3, 0) },
                new Issue { RepositoryId = repo, Number = 2, State = "Open", Labels = "Bug,ui", CreatedAt = At(5, 0) });
            db.Releases.AddRange(
                new Release { RepositoryId = repo, TagName = "v1", PublishedAt = At(1, 0) },
                new Release { RepositoryId = repo, TagName = "v2", PublishedAt = At(11, 0) });
            db.Branches.AddRange(
                new Branch { RepositoryId = repo, Name = "main", LastCommitAt = At(20, 0) },
                new Branch { RepositoryId = repo, Name = "old", LastCommitAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc) });
        });

        var kpis = await GetActivityAsync(client, project, December);

        (kpis.Ci.Runs, kpis.Ci.SuccessRate, kpis.Ci.MedianDurationMinutes).Should().Be((3, 66.7, 6.0));
        (kpis.Issues.Opened, kpis.Issues.Closed, kpis.Issues.ResolutionHours, kpis.Issues.OpenBugs).Should().Be((2, 1, 24.0, 1));
        (kpis.Releases.Count, kpis.Releases.MedianIntervalDays).Should().Be((2, 10.0));
        (kpis.Branches.Total, kpis.Branches.Inactive).Should().Be((2, 1));
    }

    [Fact]
    public async Task Activity_IgnoresDataOutsideThePeriod()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Commits.Add(
            Commit(repo, "omar", new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc), 1, 1)));

        (await GetActivityAsync(client, project, December)).Commits.Total.Should().Be(0);
        (await GetActivityAsync(client, project, "")).Commits.Total.Should().Be(1, "no period means everything");
    }

    [Fact]
    public async Task Activity_OfAProjectWithoutRepository_ReturnsZeros()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);

        var kpis = await GetActivityAsync(client, project, December);

        kpis.Commits.Total.Should().Be(0);
        kpis.PullRequests.CycleTimeHours.Should().BeNull();
        kpis.Contributors.TopShare.Should().BeNull();
    }

    [Fact]
    public async Task Activity_WithFromAfterTo_Returns400()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await CreateProjectAsync(client);

        var response = await client.GetAsync($"/api/v1/projects/{project}/metrics/activity?from=2026-12-31T00:00:00Z&to=2026-12-01T00:00:00Z");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("invalid-period");
    }

    [Fact]
    public async Task Metrics_OfAnotherUsersProject_AreNotFound()
    {
        var alice = await TestAuth.CreateLoggedInClientAsync(factory);
        var bob = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(alice, (db, repo) => db.Commits.Add(Commit(repo, "alice", At(2, 10), 1, 1)));

        (await bob.GetAsync($"/api/v1/projects/{project}/metrics/activity")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.GetAsync($"/api/v1/projects/{project}/metrics/timeseries")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Timeseries_HasOnePointPerWeekIncludingEmptyWeeks()
    {
        var client = await TestAuth.CreateLoggedInClientAsync(factory);
        var project = await SeedAsync(client, (db, repo) => db.Commits.AddRange(
            Commit(repo, "omar", At(2, 10), 3, 1),
            Commit(repo, "omar", At(16, 10), 5, 0)));

        var series = await client.GetFromJsonAsync<TimeseriesResponse>(
            $"/api/v1/projects/{project}/metrics/timeseries?from=2026-11-30T00:00:00Z&to=2026-12-21T00:00:00Z");

        series!.Points.Select(p => p.WeekStart.Day).Should().Equal(30, 7, 14, 21);
        series.Points.Select(p => p.Commits).Should().Equal(1, 0, 1, 0);
        series.Points[0].Additions.Should().Be(3);
    }

    private static DateTime At(int day, int hour) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    private static Commit Commit(Guid repositoryId, string author, DateTime at, int additions, int deletions) => new()
    {
        RepositoryId = repositoryId,
        Sha = Guid.NewGuid().ToString("N"),
        AuthorLogin = author,
        AuthoredAt = at,
        Additions = additions,
        Deletions = deletions,
        OnDefaultBranch = true,
    };

    private static async Task<ActivityMetricsResponse> GetActivityAsync(HttpClient client, Guid project, string query) =>
        (await client.GetFromJsonAsync<ActivityMetricsResponse>($"/api/v1/projects/{project}/metrics/activity{query}"))!;

    private static async Task<Guid> CreateProjectAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/v1/projects", new CreateProjectRequest($"Projet {Guid.NewGuid():N}", null));
        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!.Id;
    }

    /// <summary>A project with a repository and activity written straight into the database.</summary>
    private async Task<Guid> SeedAsync(HttpClient client, Action<AppDbContext, Guid> seed)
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
            CreatedAt = DateTime.UtcNow,
        };
        db.Repositories.Add(repository);
        seed(db, repository.Id);
        await db.SaveChangesAsync();
        return project;
    }
}
