namespace FlowLens.Domain.Repositories;

/// <summary>
/// A personal access token of one user for one host (EF-21, EF-26). Unique per (user, host): it is reused for every
/// private repository of that user on that host. The token itself is only stored encrypted.
/// </summary>
public class ProviderCredential
{
    public const int HostMaxLength = 253;

    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public GitProvider Provider { get; set; }

    /// <summary>Lower-case host, e.g. <c>github.com</c> or <c>gitlab.entreprise.ma</c>.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>The provider account the token belongs to (shown to the user, never the token).</summary>
    public string ExternalLogin { get; set; } = string.Empty;

    public string EncryptedToken { get; set; } = string.Empty;

    public CredentialStatus Status { get; set; } = CredentialStatus.Active;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
