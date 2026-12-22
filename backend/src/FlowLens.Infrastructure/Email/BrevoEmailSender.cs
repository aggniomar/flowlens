using System.Net.Http.Json;
using FlowLens.Application.Email;
using FlowLens.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FlowLens.Infrastructure.Email;

/// <summary>Sends e-mails over HTTPS with Brevo's API. Never retried: a retry could send the same e-mail twice.</summary>
public sealed partial class BrevoEmailSender(HttpClient http, IOptions<BrevoOptions> options, ILogger<BrevoEmailSender> logger) : IEmailSender
{
    private static readonly Uri _endpoint = new("https://api.brevo.com/v3/smtp/email");

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = options.Value.FromName, email = options.Value.From },
                to = new[] { new { email = message.To, name = message.ToName } },
                subject = message.Subject,
                htmlContent = message.HtmlBody,
            }),
        };
        request.Headers.Add("api-key", options.Value.ApiKey);

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            LogRefused(logger, (int)response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
            response.EnsureSuccessStatusCode();
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Brevo refused an e-mail: {StatusCode} {Reason}")]
    private static partial void LogRefused(ILogger logger, int statusCode, string reason);
}
