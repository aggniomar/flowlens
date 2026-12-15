using FlowLens.Application.Auth;

namespace FlowLens.IntegrationTests.Infrastructure;

public static class TestData
{
    public const string Password = "Secret#2026";

    /// <summary>A unique e-mail per call, so tests sharing the database do not collide.</summary>
    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public static RegisterRequest Registration(string email, string password = Password) => new(
        "Omar",
        "Aggni",
        email,
        password,
        password,
        "+212 6 12 34 56 78",
        "Développeur",
        new CompanyDto("Acme SARL", "Logiciel", "11-50", "Maroc", "Rabat", "12 avenue Mohammed V", "https://acme.ma", null));
}
