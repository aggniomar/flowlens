using FlowLens.Application.Auth;

namespace FlowLens.Api.Auth;

/// <summary>Body of a successful login or refresh. The refresh token is only in the HttpOnly cookie.</summary>
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserResponse User);
