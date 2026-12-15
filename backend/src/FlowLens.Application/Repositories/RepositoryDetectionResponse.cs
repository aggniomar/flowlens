namespace FlowLens.Application.Repositories;

/// <summary>
/// What FlowLens understood from a pasted link (EF-18 to EF-20). <paramref name="TokenRequired"/> is true when the
/// provider's API did not answer without a token: the repository is private, or does not exist.
/// </summary>
public sealed record RepositoryDetectionResponse(
    string Provider,
    bool IsSelfHosted,
    string Host,
    string Path,
    string Url,
    bool IsPublic,
    bool TokenRequired,
    string? DefaultBranch);
