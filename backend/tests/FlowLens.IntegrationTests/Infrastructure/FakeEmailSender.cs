using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using FlowLens.Application.Email;

namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>Captures e-mails instead of sending them, so tests can follow the links.</summary>
public sealed partial class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyCollection<EmailMessage> Sent => _sent;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> SentTo(string email) =>
        _sent.Where(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>Reads <c>userId</c> and <c>token</c> from the link of the last e-mail sent to <paramref name="email"/>.</summary>
    public (Guid UserId, string Token) LastLinkFor(string email)
    {
        var sent = SentTo(email);
        var message = (sent.Count > 0 ? sent[^1] : null)
            ?? throw new InvalidOperationException($"No e-mail was sent to {email}.");
        var match = LinkRegex().Match(message.TextBody);
        if (!match.Success)
        {
            throw new InvalidOperationException("The e-mail contains no link with userId and token.");
        }

        return (Guid.Parse(match.Groups["userId"].Value), Uri.UnescapeDataString(match.Groups["token"].Value));
    }

    [GeneratedRegex(@"userId=(?<userId>[0-9a-fA-F-]{36})&token=(?<token>[^\s]+)")]
    private static partial Regex LinkRegex();
}
