using FlowLens.Application.Common;

namespace FlowLens.Application.Auth;

/// <summary>Errors returned by the authentication use cases (titles are shown to the user, in French).</summary>
public static class AuthErrors
{
    public static readonly AppError InvalidCredentials =
        new("invalid-credentials", "E-mail ou mot de passe incorrect.", ErrorKind.Unauthorized);

    public static readonly AppError EmailNotConfirmed =
        new("email-not-confirmed", "Confirmez votre adresse e-mail avant de vous connecter.", ErrorKind.Forbidden);

    public static readonly AppError AccountLocked =
        new("account-locked", "Trop de tentatives. Réessayez dans 15 minutes.", ErrorKind.Locked);

    public static readonly AppError InvalidLink =
        new("invalid-or-expired-link", "Ce lien est invalide ou a expiré.", ErrorKind.Validation);

    public static readonly AppError InvalidRefreshToken =
        new("invalid-refresh-token", "Votre session a expiré. Reconnectez-vous.", ErrorKind.Unauthorized);

    public static readonly AppError UserNotFound =
        new("user-not-found", "Utilisateur introuvable.", ErrorKind.NotFound);
}
