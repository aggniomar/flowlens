using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>
/// Stands in for GitHub, GitLab and Bitbucket in tests: answers registered URLs, 404 for anything else.
/// No test ever reaches the real internet.
/// </summary>
public sealed class FakeProviderApi : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, (HttpStatusCode Status, string Json, string? Header)> _responses = new();

    public ConcurrentBag<Uri> Requests { get; } = [];

    public void Respond(string url, HttpStatusCode status, string json = "{}", string? header = null) =>
        _responses[url] = (status, json, header);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        var (status, json, header) = _responses.TryGetValue(request.RequestUri!.AbsoluteUri, out var found)
            ? found
            : (HttpStatusCode.NotFound, """{"message":"Not Found"}""", null);

        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        if (header is not null)
        {
            var parts = header.Split(':', 2);
            response.Headers.TryAddWithoutValidation(parts[0], parts[1].Trim());
        }

        return Task.FromResult(response);
    }
}
