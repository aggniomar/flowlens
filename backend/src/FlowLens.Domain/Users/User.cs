using Microsoft.AspNetCore.Identity;

namespace FlowLens.Domain.Users;

/// <summary>
/// The single account type of FlowLens (RG-01): personal information plus the company it works for.
/// E-mail, password hash, phone number and lockout data come from <see cref="IdentityUser{TKey}"/>.
/// </summary>
public class User : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string JobTitle { get; set; } = string.Empty;

    public CompanyInfo Company { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RefreshToken> RefreshTokens { get; } = [];
}
