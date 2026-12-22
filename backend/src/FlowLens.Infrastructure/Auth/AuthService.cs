using System.Text;
using FlowLens.Application.Auth;
using FlowLens.Application.Common;
using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Email;
using FlowLens.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowLens.Infrastructure.Auth;

/// <summary>Account use cases built on ASP.NET Core Identity.</summary>
public sealed partial class AuthService(
    UserManager<User> userManager,
    AppDbContext db,
    TokenService tokenService,
    AccountEmails accountEmails,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<Result> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            // EF-03: same answer as a successful registration, so the API does not reveal which e-mails exist.
            LogDuplicateRegistration(logger);
            return Result.Success();
        }

        var user = new User
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.Phone.Trim(),
            JobTitle = request.JobTitle.Trim(),
            Company = request.Company.ToCompanyInfo(),
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
        };

        IdentityResult created;
        try
        {
            created = await userManager.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException)
        {
            // Two registrations with the same e-mail at the same moment: both pass the check above, and the unique
            // index of the database refuses the second one. Any other database error is not ours to hide.
            db.ChangeTracker.Clear();
            if (await userManager.FindByEmailAsync(email) is null)
            {
                throw;
            }

            LogDuplicateRegistration(logger);
            return Result.Success();
        }

        if (created.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            LogDuplicateRegistration(logger);
            return Result.Success();
        }

        if (!created.Succeeded)
        {
            return new AppError(
                "registration-failed",
                string.Join(" ", created.Errors.Select(e => e.Description)),
                ErrorKind.Validation);
        }

        LogUserRegistered(logger, user.Id);
        await SendConfirmationAsync(user, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || DecodeToken(request.Token) is not { } token)
        {
            return AuthErrors.InvalidLink;
        }

        if (user.EmailConfirmed)
        {
            return Result.Success();
        }

        var result = await userManager.ConfirmEmailAsync(user, token);
        return result.Succeeded ? Result.Success() : AuthErrors.InvalidLink;
    }

    public async Task ResendConfirmationAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is { EmailConfirmed: false })
        {
            await SendConfirmationAsync(user, cancellationToken);
        }
    }

    public async Task<Result<AuthSession>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return AuthErrors.InvalidCredentials;
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return AuthErrors.AccountLocked;
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            // EF-08: 5 consecutive failures lock the account for 15 minutes.
            await userManager.AccessFailedAsync(user);
            return await userManager.IsLockedOutAsync(user) ? AuthErrors.AccountLocked : AuthErrors.InvalidCredentials;
        }

        // Checked after the password so an attacker cannot learn which e-mails are registered (EF-06).
        if (!user.EmailConfirmed)
        {
            return AuthErrors.EmailNotConfirmed;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return await IssueSessionAsync(user, previous: null, cancellationToken);
    }

    public async Task<Result<AuthSession>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = TokenService.Hash(refreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null)
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (stored.RevokedAt is not null)
        {
            // A revoked token is being reused: it may have been stolen. Close every session of this user.
            LogRefreshTokenReuse(logger, stored.UserId);
            await RevokeAllAsync(stored.UserId, now, cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (!stored.IsActive(now))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        var user = await userManager.FindByIdAsync(stored.UserId.ToString());
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return AuthErrors.InvalidRefreshToken;
        }

        return await IssueSessionAsync(user, stored, cancellationToken);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return;
        }

        var hash = TokenService.Hash(refreshToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is { RevokedAt: null })
        {
            stored.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is not { EmailConfirmed: true })
        {
            return;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        await accountEmails.SendPasswordResetAsync(user, EncodeToken(token), cancellationToken);
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || DecodeToken(request.Token) is not { } token)
        {
            return AuthErrors.InvalidLink;
        }

        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded)
        {
            return AuthErrors.InvalidLink;
        }

        // A new password closes every open session.
        await RevokeAllAsync(user.Id, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await userManager.ResetAccessFailedCountAsync(user);
        await userManager.SetLockoutEndDateAsync(user, null);
        return Result.Success();
    }

    private async Task<AuthSession> IssueSessionAsync(User user, RefreshToken? previous, CancellationToken cancellationToken)
    {
        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user);
        var (refreshToken, refreshExpiresAt) = tokenService.CreateRefreshToken();
        var refreshHash = TokenService.Hash(refreshToken);

        if (previous is not null)
        {
            previous.RevokedAt = timeProvider.GetUtcNow().UtcDateTime;
            previous.ReplacedByTokenHash = refreshHash;
        }

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
            ExpiresAt = refreshExpiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);

        return new AuthSession(accessToken, accessExpiresAt, refreshToken, refreshExpiresAt, user.ToResponse());
    }

    private async Task RevokeAllAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.RevokedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SendConfirmationAsync(User user, CancellationToken cancellationToken)
    {
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await accountEmails.SendConfirmationAsync(user, EncodeToken(token), cancellationToken);
    }

    /// <summary>Identity tokens contain '+', '/' and '='; they travel in URLs as Base64Url.</summary>
    private static string EncodeToken(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? DecodeToken(string encoded)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encoded));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Registration attempted with an e-mail that already has an account")]
    private static partial void LogDuplicateRegistration(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} registered")]
    private static partial void LogUserRegistered(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reuse of a revoked refresh token for user {UserId}; revoking all sessions")]
    private static partial void LogRefreshTokenReuse(ILogger logger, Guid userId);
}
