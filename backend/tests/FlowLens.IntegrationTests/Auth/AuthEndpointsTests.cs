using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FlowLens.Api.Auth;
using FlowLens.Application.Auth;
using FlowLens.IntegrationTests.Infrastructure;
using FluentAssertions;

namespace FlowLens.IntegrationTests.Auth;

[Collection(ApiTestGroup.Name)]
public sealed class AuthEndpointsTests(FlowLensApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    [Fact]
    public async Task Register_WithBothSections_Returns202AndSendsConfirmationEmail()
    {
        var email = TestData.NewEmail();

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        factory.Emails.SentTo(email).Should().ContainSingle()
            .Which.HtmlBody.Should().Contain("/confirm-email?userId=");
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsSameAnswerAndSendsNothingNew()
    {
        var email = TestData.NewEmail();
        var first = await _client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email));

        var second = await _client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email));

        second.StatusCode.Should().Be(first.StatusCode);
        (await second.Content.ReadAsStringAsync()).Should().Be(await first.Content.ReadAsStringAsync());
        factory.Emails.SentTo(email).Should().ContainSingle();
    }

    [Fact]
    public async Task Register_WhenAnotherRequestTakesTheEmailAtTheSameMoment_ReturnsTheNeutralAnswer()
    {
        var email = TestData.NewEmail();
        factory.RivalRegistration.For(email);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        factory.Emails.SentTo(email).Should().BeEmpty("the request that created the account sends the e-mail");
    }

    [Fact]
    public async Task Register_WithoutCompany_Returns400WithCompanyError()
    {
        var request = TestData.Registration(TestData.NewEmail()) with { Company = null! };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadErrorsAsync(response)).Should().ContainKey("company");
    }

    [Fact]
    public async Task Register_WithWeakPasswordAndMissingCity_Returns400ForBothFields()
    {
        var valid = TestData.Registration(TestData.NewEmail());
        var request = valid with
        {
            Password = "weak",
            ConfirmPassword = "weak",
            Company = valid.Company with { City = "" },
        };

        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadErrorsAsync(response)).Keys.Should().Contain(["password", "company.city"]);
    }

    [Fact]
    public async Task Login_BeforeEmailConfirmation_Returns403()
    {
        var email = await RegisterAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).Should().Contain("email-not-confirmed");
    }

    [Fact]
    public async Task ConfirmEmail_WithInvalidToken_Returns400()
    {
        var email = await RegisterAsync();
        var (userId, _) = factory.Emails.LastLinkFor(email);

        var response = await _client.PostAsJsonAsync("/api/v1/auth/confirm-email", new ConfirmEmailRequest(userId, "bm90LWEtdG9rZW4"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_AfterConfirmation_ReturnsAccessTokenAndRefreshCookie()
    {
        var email = await RegisterAndConfirmAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.User.Company.Name.Should().Be("Acme SARL");
        response.Headers.GetValues("Set-Cookie").Should().Contain(c =>
            c.StartsWith(RefreshTokenCookie.Name + "=", StringComparison.Ordinal)
            && c.Contains("httponly", StringComparison.OrdinalIgnoreCase)
            && c.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));

        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        me.Headers.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        var meResponse = await _client.SendAsync(me);
        meResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await meResponse.Content.ReadFromJsonAsync<UserResponse>())!.Email.Should().Be(email);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/v1/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var email = await RegisterAndConfirmAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Wrong#Pass1"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_AfterFiveFailures_LocksTheAccount()
    {
        var email = await RegisterAndConfirmAsync();
        for (var i = 0; i < 5; i++)
        {
            await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Wrong#Pass1"));
        }

        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));

        response.StatusCode.Should().Be(HttpStatusCode.Locked);
    }

    [Fact]
    public async Task Refresh_RotatesTheToken_AndRejectsReuseOfTheOldOne()
    {
        var email = await RegisterAndConfirmAsync();
        var client = factory.CreateHttpsClient(handleCookies: false);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));
        var firstToken = ReadRefreshCookie(login);

        var refreshed = await PostRefreshAsync(client, firstToken);
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        var secondToken = ReadRefreshCookie(refreshed);
        secondToken.Should().NotBe(firstToken);

        var reuse = await PostRefreshAsync(client, firstToken);
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Reusing a revoked token closes every session, including the newest one.
        var afterReuse = await PostRefreshAsync(client, secondToken);
        afterReuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_RevokesTheRefreshToken()
    {
        var email = await RegisterAndConfirmAsync();
        var client = factory.CreateHttpsClient(handleCookies: false);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, TestData.Password));
        var token = ReadRefreshCookie(login);

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Cookie", $"{RefreshTokenCookie.Name}={token}");
        (await client.SendAsync(logout)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await PostRefreshAsync(client, token)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ForgotAndResetPassword_LetsTheUserLogInWithTheNewPassword()
    {
        var email = await RegisterAndConfirmAsync();
        const string newPassword = "Another#Pass9";

        (await _client.PostAsJsonAsync("/api/v1/auth/forgot-password", new EmailRequest(email)))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);
        var (userId, token) = factory.Emails.LastLinkFor(email);
        var reset = await _client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(userId, token, newPassword, newPassword));

        reset.StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, newPassword)))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<string> RegisterAsync()
    {
        var email = TestData.NewEmail();
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", TestData.Registration(email));
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return email;
    }

    private async Task<string> RegisterAndConfirmAsync()
    {
        var email = await RegisterAsync();
        var (userId, token) = factory.Emails.LastLinkFor(email);
        var confirm = await _client.PostAsJsonAsync("/api/v1/auth/confirm-email", new ConfirmEmailRequest(userId, token));
        confirm.StatusCode.Should().Be(HttpStatusCode.OK);
        return email;
    }

    private static async Task<HttpResponseMessage> PostRefreshAsync(HttpClient client, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", $"{RefreshTokenCookie.Name}={refreshToken}");
        return await client.SendAsync(request);
    }

    private static string ReadRefreshCookie(HttpResponseMessage response)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith(RefreshTokenCookie.Name + "=", StringComparison.Ordinal));
        return header[(RefreshTokenCookie.Name.Length + 1)..header.IndexOf(';', StringComparison.Ordinal)];
    }

    private static async Task<Dictionary<string, string[]>> ReadErrorsAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("errors").Deserialize<Dictionary<string, string[]>>()!;
    }
}
