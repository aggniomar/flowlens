using System.Net;
using FlowLens.Infrastructure.Repositories;
using FluentAssertions;

namespace FlowLens.UnitTests.Repositories;

public sealed class SsrfGuardTests
{
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.10")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("::1")]
    [InlineData("::")]
    [InlineData("fe80::1")]
    [InlineData("fd00::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:192.168.0.1")]
    public void IsPublic_WithPrivateOrLocalAddress_IsFalse(string address)
    {
        SsrfGuard.IsPublic(IPAddress.Parse(address)).Should().BeFalse();
    }

    [Theory]
    [InlineData("140.82.112.3")]
    [InlineData("172.32.0.1")]
    [InlineData("8.8.8.8")]
    [InlineData("2606:50c0:8000::153")]
    public void IsPublic_WithPublicAddress_IsTrue(string address)
    {
        SsrfGuard.IsPublic(IPAddress.Parse(address)).Should().BeTrue();
    }

    [Theory]
    [InlineData("https://127.0.0.1/api/v4/version")]
    [InlineData("https://localhost/api/v4/version")]
    [InlineData("https://169.254.169.254/latest/meta-data")]
    public async Task ConnectAsync_ToLocalAddress_IsBlockedBeforeConnecting(string url)
    {
        using var handler = new SocketsHttpHandler { ConnectCallback = SsrfGuard.ConnectAsync };
        using var client = new HttpClient(handler);

        var call = () => client.GetAsync(new Uri(url));

        (await call.Should().ThrowAsync<HttpRequestException>())
            .WithInnerException<BlockedAddressException>();
    }
}
