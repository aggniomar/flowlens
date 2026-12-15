using System.Collections.Concurrent;
using System.Net;

namespace FlowLens.Infrastructure.Email;

/// <summary>
/// Renders the HTML e-mail templates embedded in this assembly (<c>Email/Templates/*.html</c>).
/// Placeholders look like <c>{{Name}}</c>; values are HTML-encoded.
/// </summary>
public sealed class EmailTemplateRenderer
{
    private readonly ConcurrentDictionary<string, string> _cache = new();

    public string Render(string templateName, IReadOnlyDictionary<string, string> values)
    {
        var html = _cache.GetOrAdd(templateName, Load);
        foreach (var (key, value) in values)
        {
            html = html.Replace("{{" + key + "}}", WebUtility.HtmlEncode(value), StringComparison.Ordinal);
        }

        return html;
    }

    private static string Load(string templateName)
    {
        var assembly = typeof(EmailTemplateRenderer).Assembly;
        var resourceName = $"FlowLens.Infrastructure.Email.Templates.{templateName}.html";
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"E-mail template '{resourceName}' not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
