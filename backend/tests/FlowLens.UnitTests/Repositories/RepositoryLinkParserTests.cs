using FlowLens.Application.Repositories;
using FlowLens.Domain.Repositories;
using FluentAssertions;

namespace FlowLens.UnitTests.Repositories;

public sealed class RepositoryLinkParserTests
{
    [Theory]
    [InlineData("https://github.com/dotnet/aspnetcore", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://github.com/dotnet/aspnetcore/", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://github.com/dotnet/aspnetcore.git", "github.com", "dotnet/aspnetcore")]
    [InlineData("git@github.com:dotnet/aspnetcore.git", "github.com", "dotnet/aspnetcore")]
    [InlineData("git@github.com:dotnet/aspnetcore", "github.com", "dotnet/aspnetcore")]
    [InlineData("ssh://git@github.com/dotnet/aspnetcore.git", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://github.com/dotnet/aspnetcore/tree/main/src", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://github.com/dotnet/aspnetcore/blob/main/README.md", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://github.com/dotnet/aspnetcore/pull/42", "github.com", "dotnet/aspnetcore")]
    [InlineData("github.com/dotnet/aspnetcore", "github.com", "dotnet/aspnetcore")]
    [InlineData("http://github.com/dotnet/aspnetcore", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://www.github.com/dotnet/aspnetcore", "github.com", "dotnet/aspnetcore")]
    [InlineData("  https://GitHub.com/dotnet/aspnetcore?tab=readme#top  ", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://github.com:443/dotnet/aspnetcore", "github.com", "dotnet/aspnetcore")]
    [InlineData("https://gitlab.com/gitlab-org/gitlab-runner/-/merge_requests", "gitlab.com", "gitlab-org/gitlab-runner")]
    [InlineData("https://gitlab.com/group/sub/project/-/tree/main", "gitlab.com", "group/sub/project")]
    [InlineData("https://gitlab.com/group/sub/project.git", "gitlab.com", "group/sub/project")]
    [InlineData("git@gitlab.com:group/sub/project.git", "gitlab.com", "group/sub/project")]
    [InlineData("https://bitbucket.org/atlassian/python-bitbucket/src/master/", "bitbucket.org", "atlassian/python-bitbucket")]
    [InlineData("git@bitbucket.org:atlassian/python-bitbucket.git", "bitbucket.org", "atlassian/python-bitbucket")]
    [InlineData("https://gitlab.entreprise.ma/equipe/api/backend.git", "gitlab.entreprise.ma", "equipe/api/backend")]
    [InlineData("https://github.entreprise.ma/org/app", "github.entreprise.ma", "org/app")]
    public void Parse_WithSupportedFormat_ReturnsHostAndRepositoryPath(string url, string host, string path)
    {
        var result = RepositoryLinkParser.Parse(url);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Host.Should().Be(host);
        RepositoryPath(result.Value).Should().Be(path);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pas un lien")]
    [InlineData("https://github.com/dotnet")]
    [InlineData("https://github.com/")]
    [InlineData("ftp://github.com/dotnet/aspnetcore")]
    [InlineData("https://github.com/dotnet/asp net")]
    [InlineData("https://github.com/dotnet/%3Cscript%3E")]
    public void Parse_WithInvalidLink_ReturnsInvalidLink(string url)
    {
        RepositoryLinkParser.Parse(url).Error.Should().Be(RepositoryErrors.InvalidLink);
    }

    [Fact]
    public void Parse_WithCredentialsInLink_IsRefused()
    {
        RepositoryLinkParser.Parse("https://omar:ghp_secret@github.com/dotnet/aspnetcore")
            .Error.Should().Be(RepositoryErrors.CredentialsInLink);
    }

    [Fact]
    public void Parse_WithNonStandardHttpsPort_IsRefused()
    {
        RepositoryLinkParser.Parse("https://gitlab.entreprise.ma:8443/equipe/app")
            .Error.Should().Be(RepositoryErrors.PortNotAllowed);
    }

    [Theory]
    [InlineData("github.com", GitProvider.GitHub)]
    [InlineData("gitlab.com", GitProvider.GitLab)]
    [InlineData("bitbucket.org", GitProvider.Bitbucket)]
    [InlineData("gitlab.entreprise.ma", null)]
    public void KnownProvider_RecognisesOnlyTheThreeCloudHosts(string host, GitProvider? expected)
    {
        RepositoryLinkParser.KnownProvider(host).Should().Be(expected);
    }

    /// <summary>Same rule as the detector: GitLab (and unknown hosts, probed later) keep nested groups.</summary>
    private static string RepositoryPath(RepositoryLink link) =>
        RepositoryLinkParser.KnownProvider(link.Host) is GitProvider.GitHub or GitProvider.Bitbucket
        || link.Host.StartsWith("github.", StringComparison.Ordinal)
            ? link.OwnerAndName
            : link.FullPath;
}
