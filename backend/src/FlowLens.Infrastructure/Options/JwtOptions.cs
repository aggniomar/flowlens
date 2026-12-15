namespace FlowLens.Infrastructure.Options;

/// <summary>JWT settings (section <c>Jwt</c>). The signing key comes from user-secrets or an environment variable, never from Git.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "flowlens";

    public string Audience { get; set; } = "flowlens";

    /// <summary>HMAC-SHA256 key, at least 32 bytes.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 7;
}
