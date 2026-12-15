using System.Text.RegularExpressions;

namespace FlowLens.Infrastructure.Providers;

/// <summary>How each provider says "there is another page".</summary>
public static partial class ProviderPaging
{
    /// <summary>GitHub (and GitLab): <c>Link: &lt;https://…&amp;page=2&gt;; rel="next", &lt;…&gt;; rel="last"</c>.</summary>
    public static Uri? NextFromLinkHeader(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Link", out var values))
        {
            return null;
        }

        foreach (var value in values)
        {
            var match = NextLink().Match(value);
            if (match.Success && Uri.TryCreate(match.Groups["url"].Value, UriKind.Absolute, out var next))
            {
                return next;
            }
        }

        return null;
    }

    /// <summary>GitLab: <c>X-Next-Page: 3</c> (empty on the last page). The same URL with <c>page=3</c>.</summary>
    public static Uri? NextFromGitLabHeader(HttpResponseMessage response, Uri current)
    {
        if (!response.Headers.TryGetValues("X-Next-Page", out var values)
            || !int.TryParse(values.FirstOrDefault(), out var page))
        {
            return null;
        }

        var query = (current.Query.Length > 1 ? current.Query[1..] : string.Empty)
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => !part.StartsWith("page=", StringComparison.Ordinal))
            .Append($"page={page}");
        return new UriBuilder(current) { Query = string.Join('&', query) }.Uri;
    }

    [GeneratedRegex(@"<(?<url>[^>]+)>\s*;\s*rel=""next""")]
    private static partial Regex NextLink();
}
