using System.Net.Http.Headers;
using System.Net.Http.Json;
using FlowLens.Api.Auth;
using FlowLens.Application.Auth;

namespace FlowLens.IntegrationTests.Infrastructure;

public static class TestAuth
{
    /// <summary>Registers, confirms and logs in a new user; the returned client sends its access token.</summary>
    public static async Task<HttpClient> CreateLoggedInClientAsync(FlowLensApiFactory factory)
    {
        var client = factory.CreateHttpsClient();
        var email = TestData.NewEmail();

        (await client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email))).EnsureSuccessStatusCode();
        var (userId, token) = factory.Emails.LastLinkFor(email);
        (await client.PostAsJsonAsync("/api/v1/auth/confirm-email", new ConfirmEmailRequest(userId, token))).EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return client;
    }
}
