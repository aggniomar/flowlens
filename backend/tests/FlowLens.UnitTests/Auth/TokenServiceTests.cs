using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Auth;
using FlowLens.Infrastructure.Options;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FlowLens.UnitTests.Auth;

public class TokenServiceTests
{
    private readonly TokenService _service = new(
        Options.Create(new JwtOptions { SigningKey = "unit-tests-" + new string('k', 40) }),
        TimeProvider.System);

    [Fact]
    public void CreateAccessToken_ContainsUserIdAndExpiresIn15Minutes()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "a@b.c", FirstName = "Omar" };

        var (token, expiresAt) = _service.CreateAccessToken(user);

        new JsonWebToken(token).Subject.Should().Be(user.Id.ToString());
        expiresAt.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void CreateRefreshToken_IsRandomAndExpiresIn7Days()
    {
        var (first, expiresAt) = _service.CreateRefreshToken();
        var (second, _) = _service.CreateRefreshToken();

        first.Should().NotBe(second);
        expiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(7), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Hash_IsStableHexSha256() =>
        TokenService.Hash("abc").Should().Be("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
}
