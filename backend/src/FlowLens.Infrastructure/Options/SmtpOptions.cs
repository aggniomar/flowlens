using MailKit.Security;

namespace FlowLens.Infrastructure.Options;

/// <summary>
/// SMTP settings (section <c>Smtp</c>). Defaults target Mailpit (localhost:1025, no TLS, no login).
/// For a real relay (Gmail app password, Brevo, ...) set Host, Port 587, Security StartTls, User and Password.
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 1025;

    /// <summary>None, Auto, StartTls or SslOnConnect.</summary>
    public SecureSocketOptions Security { get; set; } = SecureSocketOptions.None;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string From { get; set; } = "no-reply@flowlens.local";

    public string FromName { get; set; } = "FlowLens";
}
