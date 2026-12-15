using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>
/// Stands in for GitHub, GitLab and Bitbucket in tests: answers registered URLs, 404 for anything else.
/// A response can be reserved to one token (sent as <c>Authorization: Bearer</c> or <c>PRIVATE-TOKEN</c>).
/// No test ever reaches the real internet.
/// </summary>
public sealed class FakeProviderApi : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, (HttpStatusCode Status, string Json, string? Header)> _responses = new();

    public ConcurrentBag<Uri> Requests { get; } = [];

    public void Respond(string url, HttpStatusCode status, string json = "{}", string? header = null, string? token = null) =>
        _responses[Key(url, token)] = (status, json, header);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        var url = request.RequestUri!.AbsoluteUri;
        var token = request.Headers.Authorization?.Parameter
            ?? (request.Headers.TryGetValues("PRIVATE-TOKEN", out var values) ? values.First() : null);

        var (status, json, header) =
            (token is not null && _responses.TryGetValue(Key(url, token), out var withToken)) ? withToken
            : _responses.TryGetValue(Key(url, null), out var anonymous) ? anonymous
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

    private static string Key(string url, string? token) => $"{url}|{token}";
}
