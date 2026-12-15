namespace FlowLens.Application.Repositories;

/// <summary>
/// EF-21 to EF-24. <paramref name="Token"/>: a new token for a private repository (saved encrypted for its host).
/// <paramref name="CredentialId"/>: reuse a token already saved for this host. Neither: public repository.
/// </summary>
public sealed record AddRepositoryRequest(string Url, string? Token, Guid? CredentialId);
