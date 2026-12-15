namespace FlowLens.Infrastructure.Options;

/// <summary>Settings of the GitHub adapter (section "GitHub").</summary>
public sealed class GitHubOptions
{
    public const string SectionName = "GitHub";

    /// <summary>API of github.com. A GitHub Enterprise Server uses <c>https://host/api/v3</c> instead.</summary>
    public Uri ApiBaseUrl { get; set; } = new("https://api.github.com");

    /// <summary>
    /// Optional read-only token of the platform, used for public repositories: 5,000 calls per hour instead of 60.
    /// Set it with <c>dotnet user-secrets set "GitHub:PlatformToken" "…"</c>, never in a file.
    /// </summary>
    public string? PlatformToken { get; set; }
}
