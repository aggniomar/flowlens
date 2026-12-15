using FlowLens.Application.Common;

namespace FlowLens.Application.Repositories;

/// <summary>Errors of the repository link use cases (titles are shown to the user, in French).</summary>
public static class RepositoryErrors
{
    public static readonly AppError InvalidLink = new(
        "invalid-repository-link",
        "Ce lien n'est pas un lien de dépôt valide. Exemple : https://github.com/organisation/depot",
        ErrorKind.Validation);

    public static readonly AppError CredentialsInLink = new(
        "credentials-in-link",
        "Le lien ne doit pas contenir d'identifiant ni de mot de passe. Collez le jeton à l'étape suivante.",
        ErrorKind.Validation);

    public static readonly AppError PortNotAllowed = new(
        "port-not-allowed",
        "Seuls les liens HTTPS sur le port standard (443) sont acceptés.",
        ErrorKind.Validation);

    public static readonly AppError UnsupportedHost = new(
        "unsupported-host",
        "Hébergeur non reconnu. FlowLens prend en charge GitHub, GitLab et Bitbucket (y compris auto-hébergés).",
        ErrorKind.Unprocessable);

    public static readonly AppError HostNotAllowed = new(
        "host-not-allowed",
        "Cette adresse n'est pas autorisée (adresse privée ou locale).",
        ErrorKind.Unprocessable);

    public static readonly AppError ProviderUnreachable = new(
        "provider-unreachable",
        "L'hébergeur ne répond pas. Réessayez dans un instant.",
        ErrorKind.Unavailable);

    public static readonly AppError ProviderRateLimited = new(
        "provider-rate-limited",
        "L'hébergeur limite temporairement les requêtes. Réessayez dans quelques minutes.",
        ErrorKind.Unavailable);

    public static readonly AppError ProviderNotSupportedYet = new(
        "provider-not-supported-yet",
        "Ce fournisseur est reconnu mais pas encore pris en charge pour l'analyse (Bitbucket : bientôt).",
        ErrorKind.Unprocessable);

    public static readonly AppError ProjectHasRepository = new(
        "project-has-repository",
        "Ce projet a déjà un dépôt.",
        ErrorKind.Conflict);

    public static readonly AppError AlreadyAdded = new(
        "repository-already-added",
        "Ce dépôt est déjà dans l'un de vos projets.",
        ErrorKind.Conflict);

    public static readonly AppError TokenRequired = new(
        "token-required",
        "Ce dépôt est privé (ou introuvable) : fournissez un jeton d'accès.",
        ErrorKind.Unprocessable);

    public static readonly AppError InvalidToken = new(
        "invalid-token",
        "Le fournisseur refuse ce jeton (invalide, expiré ou révoqué).",
        ErrorKind.Unprocessable);

    public static readonly AppError CredentialHostMismatch = new(
        "credential-host-mismatch",
        "Ce jeton enregistré appartient à un autre hébergeur.",
        ErrorKind.Unprocessable);

    public static readonly AppError NotAccessible = new(
        "repository-not-accessible",
        "Dépôt introuvable ou droits insuffisants.",
        ErrorKind.Unprocessable);
}
