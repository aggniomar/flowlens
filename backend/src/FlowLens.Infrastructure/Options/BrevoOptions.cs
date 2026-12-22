namespace FlowLens.Infrastructure.Options;

/// <summary>Brevo's web API (section <c>Brevo</c>), for servers that block SMTP. Used instead of SMTP as soon as a key is set.</summary>
public sealed class BrevoOptions
{
    public const string SectionName = "Brevo";

    public string? ApiKey { get; set; }

    /// <summary>A sender address verified in Brevo.</summary>
    public string From { get; set; } = string.Empty;

    public string FromName { get; set; } = "FlowLens";
}
