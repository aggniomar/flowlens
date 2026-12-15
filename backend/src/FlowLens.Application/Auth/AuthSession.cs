namespace FlowLens.Application.Auth;

/// <summary>
/// Tokens issued by a login or a refresh. The API returns the access token in the body and puts
/// the raw refresh token in an HttpOnly cookie.
/// </summary>
public sealed record AuthSession(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserResponse User);
