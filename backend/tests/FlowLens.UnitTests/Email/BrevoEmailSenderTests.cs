using System.Net;
using System.Text.Json;
using FlowLens.Application.Email;
using FlowLens.Infrastructure.Email;
using FlowLens.Infrastructure.Options;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlowLens.UnitTests.Email;

public sealed class BrevoEmailSenderTests
{
    private static readonly EmailMessage _message = new("omar@example.com", "Omar", "Confirmez", "<p>Bonjour</p>", "Bonjour");

    [Fact]
    public async Task Send_PostsTheMessageWithTheApiKey()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Created);

        await Sender(handler).SendAsync(_message);

        handler.Url.Should().Be("https://api.brevo.com/v3/smtp/email");
        handler.ApiKey.Should().Be("test-key");
        using var body = JsonDocument.Parse(handler.Body!);
        body.RootElement.GetProperty("sender").GetProperty("email").GetString().Should().Be("sender@example.com");
        body.RootElement.GetProperty("to")[0].GetProperty("email").GetString().Should().Be("omar@example.com");
        body.RootElement.GetProperty("htmlContent").GetString().Should().Be("<p>Bonjour</p>");
    }

    [Fact]
    public async Task Send_WhenBrevoRefuses_Throws()
    {
        using var handler = new RecordingHandler(HttpStatusCode.Unauthorized);

        var act = () => Sender(handler).SendAsync(_message);

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    private static BrevoEmailSender Sender(HttpMessageHandler handler) => new(
        new HttpClient(handler, disposeHandler: false),
        Microsoft.Extensions.Options.Options.Create(new BrevoOptions { ApiKey = "test-key", From = "sender@example.com" }),
        NullLogger<BrevoEmailSender>.Instance);

    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public string? Url { get; private set; }

        public string? ApiKey { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.AbsoluteUri;
            ApiKey = request.Headers.GetValues("api-key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status);
        }
    }
}
