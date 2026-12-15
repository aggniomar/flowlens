using FlowLens.Application.Common;
using Microsoft.AspNetCore.DataProtection;

namespace FlowLens.Infrastructure.Security;

/// <summary>
/// Encrypts tokens with ASP.NET Core Data Protection (AES-256 + HMAC, keys rotated every 90 days). The keys are kept
/// outside the database (user profile in development, <c>DataProtection:KeysPath</c> in production): a stolen
/// database alone does not reveal any token.
/// </summary>
public sealed class DataProtectionTokenProtector(IDataProtectionProvider provider) : ITokenProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("FlowLens.ProviderTokens.v1");

    public string Protect(string plainText) => _protector.Protect(plainText);

    public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
}
