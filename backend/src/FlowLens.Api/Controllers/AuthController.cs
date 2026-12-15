using FlowLens.Api.Auth;
using FlowLens.Api.Common;
using FlowLens.Application.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FlowLens.Api.Controllers;

/// <summary>Registration, e-mail confirmation, login, refresh, logout and password reset (EF-01 to EF-10).</summary>
[Route("api/v1/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(IAuthService auth) : ApiControllerBase
{
    private const string CheckInboxMessage =
        "Si cette adresse peut être utilisée, un e-mail de confirmation vient d'être envoyé. Vérifiez votre boîte mail.";

    [HttpPost("register")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.RegisterAsync(request, cancellationToken);
        return result.IsSuccess ? Accepted(new MessageResponse(CheckInboxMessage)) : ProblemFrom(result.Error!);
    }

    [HttpPost("confirm-email")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.ConfirmEmailAsync(request, cancellationToken);
        return result.IsSuccess
            ? Ok(new MessageResponse("Votre compte est activé. Vous pouvez vous connecter."))
            : ProblemFrom(result.Error!);
    }

    [HttpPost("resend-confirmation")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendConfirmation(EmailRequest request, CancellationToken cancellationToken)
    {
        await auth.ResendConfirmationAsync(request.Email, cancellationToken);
        return Accepted(new MessageResponse(CheckInboxMessage));
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.LoginAsync(request, cancellationToken);
        return result.IsSuccess ? StartSession(result.Value!) : ProblemFrom(result.Error!);
    }

    [HttpPost("refresh")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var token = RefreshTokenCookie.Read(Request);
        if (string.IsNullOrEmpty(token))
        {
            return ProblemFrom(AuthErrors.InvalidRefreshToken);
        }

        var result = await auth.RefreshAsync(token, cancellationToken);
        if (!result.IsSuccess)
        {
            RefreshTokenCookie.Delete(Response);
            return ProblemFrom(result.Error!);
        }

        return StartSession(result.Value!);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await auth.LogoutAsync(RefreshTokenCookie.Read(Request), cancellationToken);
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken cancellationToken)
    {
        await auth.ForgotPasswordAsync(request.Email, cancellationToken);
        return Accepted(new MessageResponse(
            "Si un compte confirmé existe pour cette adresse, un lien de réinitialisation vient d'être envoyé."));
    }

    [HttpPost("reset-password")]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.ResetPasswordAsync(request, cancellationToken);
        return result.IsSuccess
            ? Ok(new MessageResponse("Votre mot de passe a été modifié. Vous pouvez vous connecter."))
            : ProblemFrom(result.Error!);
    }

    private OkObjectResult StartSession(AuthSession session)
    {
        RefreshTokenCookie.Append(Response, session.RefreshToken, session.RefreshTokenExpiresAt);
        return Ok(new AuthResponse(session.AccessToken, session.AccessTokenExpiresAt, session.User));
    }
}
