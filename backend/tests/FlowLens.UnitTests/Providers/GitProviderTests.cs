using System.Net;
using System.Text;
using FlowLens.Application.Providers;
using FlowLens.Domain.Repositories;
using FlowLens.Infrastructure.Options;
using FlowLens.Infrastructure.Providers;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace FlowLens.UnitTests.Providers;

public sealed class GitProviderTests
{
    private static readonly RepositoryLocator _gitHubRepo = new(GitProvider.GitHub, "github.com", false, "acme/app");
    private static readonly RepositoryLocator _gitLabRepo = new(GitProvider.GitLab, "gitlab.com", false, "group/sub/app");

    [Fact]
    public async Task GitHub_GetAllAsync_FollowsEveryPage()
    {
        var handler = new StubHandler(request => request.RequestUri!.Query.Contains("page=2", StringComparison.Ordinal)
            ? Json("""[{"sha":"c"}]""")
            : Json("""[{"sha":"a"},{"sha":"b"}]""", "Link", """<https://api.github.com/repos/acme/app/commits?page=2>; rel="next" """));
        var provider = new GitHubProvider(new StubFactory(handler), Microsoft.Extensions.Options.Options.Create(new GitHubOptions()));

        var shas = new List<string>();
        await foreach (var item in provider.GetAllAsync(new Uri("https://api.github.com/repos/acme/app/commits?page=1"), "token"))
        {
            shas.Add(item.GetProperty("sha").GetString()!);
        }

        shas.Should().Equal("a", "b", "c");
        handler.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task GitHub_WhenTheQuotaIsUsedUp_ThrowsRateLimitedWithTheResetTime()
    {
        var reset = DateTimeOffset.UtcNow.AddMinutes(20).ToUnixTimeSeconds();
        var handler = new StubHandler(_ =>
        {
            var response = Json("""{"message":"API rate limit exceeded"}""", "X-RateLimit-Remaining", "0", HttpStatusCode.Forbidden);
            response.Headers.Add("X-RateLimit-Reset", reset.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return response;
        });
        var provider = new GitHubProvider(new StubFactory(handler), Microsoft.Extensions.Options.Options.Create(new GitHubOptions()));

        var call = () => provider.GetRepositoryAsync(_gitHubRepo, null);

        var error = (await call.Should().ThrowAsync<ProviderException>()).Which;
        error.Kind.Should().Be(ProviderErrorKind.RateLimited);
        error.RetryAt.Should().Be(DateTimeOffset.FromUnixTimeSeconds(reset));
    }

    [Fact]
    public async Task GitHub_PublicRepositoryWithoutUserToken_UsesThePlatformToken()
    {
        var handler = new StubHandler(_ => Json("""{"id":7,"full_name":"acme/app","private":false,"default_branch":"main"}"""));
        var options = Microsoft.Extensions.Options.Options.Create(new GitHubOptions { PlatformToken = "platform" });
        var provider = new GitHubProvider(new StubFactory(handler), options);

        var repository = await provider.GetRepositoryAsync(_gitHubRepo, null);

        repository!.ExternalId.Should().Be("7");
        repository.IsPrivate.Should().BeFalse();
        handler.Requests[0].Headers.Authorization!.Parameter.Should().Be("platform");
    }

    [Fact]
    public async Task GitLab_GetRepository_EncodesNestedGroupsAndReadsMaintainerAccess()
    {
        var handler = new StubHandler(_ => Json(
            """{"id":42,"path_with_namespace":"group/sub/app","visibility":"private","permissions":{"project_access":null,"group_access":{"access_level":40}}}"""));
        var provider = new GitLabProvider(new StubFactory(handler));

        var repository = await provider.GetRepositoryAsync(_gitLabRepo, "glpat");

        handler.Requests[0].RequestUri!.AbsoluteUri.Should().Be("https://gitlab.com/api/v4/projects/group%2Fsub%2Fapp");
        handler.Requests[0].Headers.GetValues("PRIVATE-TOKEN").Should().Equal("glpat");
        repository!.IsPrivate.Should().BeTrue();
        repository.CanManageWebhooks.Should().BeTrue();
    }

    [Fact]
    public async Task GitLab_ValidateToken_WithRevokedToken_ThrowsUnauthorized()
    {
        var provider = new GitLabProvider(new StubFactory(new StubHandler(_ => Json("{}", status: HttpStatusCode.Unauthorized))));

        var call = () => provider.ValidateTokenAsync(_gitLabRepo, "revoked");

        (await call.Should().ThrowAsync<ProviderException>()).Which.Kind.Should().Be(ProviderErrorKind.Unauthorized);
    }

    private static HttpResponseMessage Json(string json, string? header = null, string? value = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        if (header is not null)
        {
            response.Headers.TryAddWithoutValidation(header, value);
        }

        return response;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(answer(request));
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
