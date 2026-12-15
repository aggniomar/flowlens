using FlowLens.Infrastructure.Security;
using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;

namespace FlowLens.UnitTests.Security;

public sealed class TokenProtectorTests
{
    [Fact]
    public void Protect_ThenUnprotect_GivesBackTheTokenAndNeverStoresItInClear()
    {
        var protector = new DataProtectionTokenProtector(new EphemeralDataProtectionProvider());

        var encrypted = protector.Protect("ghp_secret");

        encrypted.Should().NotContain("ghp_secret");
        protector.Unprotect(encrypted).Should().Be("ghp_secret");
    }
}
