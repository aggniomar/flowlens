namespace FlowLens.Application.Repositories;

/// <summary>
/// A pasted repository link after normalisation: lower-case host and the path segments that name the repository
/// (branch, file, merge request… parts already removed). Example: <c>gitlab.com</c> + <c>[group, sub, app]</c>.
/// </summary>
public sealed record RepositoryLink(string Host, IReadOnlyList<string> Segments)
{
    /// <summary>GitHub and Bitbucket name a repository with exactly two segments: owner (or workspace) and name.</summary>
    public string OwnerAndName => $"{Segments[0]}/{Segments[1]}";

    /// <summary>GitLab accepts nested groups, so every segment belongs to the path.</summary>
    public string FullPath => string.Join('/', Segments);
}
