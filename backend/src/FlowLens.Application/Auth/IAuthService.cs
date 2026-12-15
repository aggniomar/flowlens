using FlowLens.Application.Common;

namespace FlowLens.Application.Auth;

/// <summary>Account use cases: registration, e-mail confirmation, login, token refresh, password reset.</summary>
public interface IAuthService
{
    /// <summary>Creates an unconfirmed account and sends the confirmation e-mail. An existing e-mail is not revealed (EF-03).</summary>
    Task<Result> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends a new confirmation link if the account exists and is not confirmed yet. Never reveals whether it exists.</summary>
    Task ResendConfirmationAsync(string email, CancellationToken cancellationToken = default);

    Task<Result<AuthSession>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>Rotates a refresh token: revokes it and issues a new session.</summary>
    Task<Result<AuthSession>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>Revokes the refresh token (EF-09). Unknown tokens are ignored.</summary>
    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);

    /// <summary>Sends a password reset link if a confirmed account exists (EF-10). Never reveals whether it exists.</summary>
    Task ForgotPasswordAsync(string email, CancellationToken cancellationToken = default);

    Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
