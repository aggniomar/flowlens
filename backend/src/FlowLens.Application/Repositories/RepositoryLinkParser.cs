using System.Text.RegularExpressions;
using FlowLens.Application.Common;
using FlowLens.Domain.Repositories;

namespace FlowLens.Application.Repositories;

/// <summary>
/// Turns any link a user may paste (web page, HTTPS clone URL, SSH URL, link to a branch or a file) into a
/// <see cref="RepositoryLink"/> (EF-18). Pure code: no network access, so it is fully unit-tested.
/// </summary>
public static partial class RepositoryLinkParser
{
    private const int MaxLength = 2048;

    /// <summary>Hosts recognised without probing (EF-19).</summary>
    private static readonly Dictionary<string, GitProvider> _knownHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["github.com"] = GitProvider.GitHub,
        ["gitlab.com"] = GitProvider.GitLab,
        ["bitbucket.org"] = GitProvider.Bitbucket,
    };

    /// <summary>The provider of a well-known host, or null for any other host (it must be probed).</summary>
    public static GitProvider? KnownProvider(string host) =>
        _knownHosts.TryGetValue(host, out var provider) ? provider : null;

    public static Result<RepositoryLink> Parse(string? rawUrl)
    {
        var text = rawUrl?.Trim() ?? string.Empty;
        if (text.Length == 0 || text.Length > MaxLength || text.Any(char.IsWhiteSpace))
        {
            return RepositoryErrors.InvalidLink;
        }

        // SSH "scp" form: git@host:owner/repo.git → https://host/owner/repo.git
        var scp = ScpLikeSsh().Match(text);
        if (scp.Success)
        {
            text = $"https://{scp.Groups["host"].Value}/{scp.Groups["path"].Value}";
        }
        else if (!text.Contains("://", StringComparison.Ordinal))
        {
            // "github.com/owner/repo" without a scheme.
            text = "https://" + text;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.HostNameType is UriHostNameType.Unknown)
        {
            return RepositoryErrors.InvalidLink;
        }

        var isSsh = uri.Scheme == "ssh";
        if (uri.Scheme is not ("https" or "http") && !isSsh)
        {
            return RepositoryErrors.InvalidLink;
        }

        // A password or a token pasted inside the link must never be stored or sent anywhere.
        if (uri.UserInfo.Length > 0 && !(isSsh && uri.UserInfo == "git"))
        {
            return RepositoryErrors.CredentialsInLink;
        }

        // ssh://git@host:22/… is fine (the API is reached over HTTPS 443 anyway); an HTTPS link must use port 443.
        if (!isSsh && !uri.IsDefaultPort && uri.Port != 443)
        {
            return RepositoryErrors.PortNotAllowed;
        }

        var host = uri.IdnHost.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal))
        {
            host = host[4..];
        }

        var segments = RepositorySegments(uri.AbsolutePath);
        if (segments.Count < 2 || segments.Any(s => !ValidSegment().IsMatch(s)))
        {
            return RepositoryErrors.InvalidLink;
        }

        return new RepositoryLink(host, segments);
    }

    /// <summary>
    /// Keeps the segments that name the repository: stops at GitLab's "-" separator and at a ".git" suffix, and, for
    /// GitHub and Bitbucket, at what follows owner/name (<c>/tree/…</c>, <c>/src/…</c>, <c>/pull/…</c>). The
    /// two-segment rule is applied later by the detector, once the provider is known.
    /// </summary>
    private static List<string> RepositorySegments(string absolutePath)
    {
        var segments = new List<string>();
        foreach (var raw in absolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var segment = Uri.UnescapeDataString(raw);
            if (segment == "-")
            {
                break;
            }

            if (segment.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                segments.Add(segment[..^4]);
                break;
            }

            segments.Add(segment);
        }

        return segments;
    }

    [GeneratedRegex(@"^(?:[A-Za-z0-9._-]+@)?(?<host>[A-Za-z0-9.-]+\.[A-Za-z]{2,}):(?!//)(?<path>[^:]+)$")]
    private static partial Regex ScpLikeSsh();

    /// <summary>Owner, group and repository names: letters, digits, dot, dash, underscore.</summary>
    [GeneratedRegex(@"^[A-Za-z0-9._-]{1,100}$")]
    private static partial Regex ValidSegment();
}
