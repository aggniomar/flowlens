namespace FlowLens.Api.Auth;

/// <summary>The refresh token cookie: HttpOnly, Secure, SameSite=Strict, only sent to the auth endpoints.</summary>
public static class RefreshTokenCookie
{
    public const string Name = "flowlens_refresh";
    public const string Path = "/api/v1/auth";

    public static void Append(HttpResponse response, string token, DateTime expiresAt) =>
        response.Cookies.Append(Name, token, CreateOptions(expiresAt));

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, CreateOptions(null));

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    private static CookieOptions CreateOptions(DateTime? expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresAt,
        IsEssential = true,
    };
}
