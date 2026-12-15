using FlowLens.Infrastructure.Providers;
using FluentAssertions;

namespace FlowLens.UnitTests.Providers;

public sealed class ProviderPagingTests
{
    [Fact]
    public void NextFromLinkHeader_ReturnsTheNextUrl()
    {
        using var response = new HttpResponseMessage();
        response.Headers.TryAddWithoutValidation(
            "Link",
            """<https://api.github.com/repos/a/b/commits?page=3>; rel="next", <https://api.github.com/repos/a/b/commits?page=9>; rel="last" """);

        ProviderPaging.NextFromLinkHeader(response).Should().Be(new Uri("https://api.github.com/repos/a/b/commits?page=3"));
    }

    [Fact]
    public void NextFromLinkHeader_OnLastPage_ReturnsNull()
    {
        using var response = new HttpResponseMessage();
        response.Headers.TryAddWithoutValidation("Link", """<https://api.github.com/x?page=1>; rel="first" """);

        ProviderPaging.NextFromLinkHeader(response).Should().BeNull();
    }

    [Fact]
    public void NextFromGitLabHeader_ReplacesThePageParameter()
    {
        using var response = new HttpResponseMessage();
        response.Headers.TryAddWithoutValidation("X-Next-Page", "3");

        var next = ProviderPaging.NextFromGitLabHeader(response, new Uri("https://gitlab.com/api/v4/projects/1/repository/commits?per_page=100&page=2"));

        next.Should().Be(new Uri("https://gitlab.com/api/v4/projects/1/repository/commits?per_page=100&page=3"));
    }

    [Fact]
    public void NextFromGitLabHeader_OnLastPage_ReturnsNull()
    {
        using var response = new HttpResponseMessage();
        response.Headers.TryAddWithoutValidation("X-Next-Page", "");

        ProviderPaging.NextFromGitLabHeader(response, new Uri("https://gitlab.com/api/v4/x?page=4")).Should().BeNull();
    }
}
