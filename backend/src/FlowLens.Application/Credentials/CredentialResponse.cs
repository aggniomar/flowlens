namespace FlowLens.Application.Credentials;

/// <summary>A saved token as shown to its owner (EF-26). The token itself is never sent back (EF-21).</summary>
public sealed record CredentialResponse(
    Guid Id,
    string Provider,
    string Host,
    string ExternalLogin,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);
