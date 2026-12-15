namespace FlowLens.Domain.Repositories;

public enum CredentialStatus
{
    /// <summary>Accepted by the provider at the last check.</summary>
    Active,

    /// <summary>Rejected by the provider (revoked or expired): the user must replace it.</summary>
    Invalid,
}
