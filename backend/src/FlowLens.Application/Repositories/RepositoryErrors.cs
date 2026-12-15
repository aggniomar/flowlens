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
}
