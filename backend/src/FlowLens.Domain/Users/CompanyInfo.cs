namespace FlowLens.Domain.Users;

/// <summary>Company information captured at registration (value object, stored in the users table).</summary>
public class CompanyInfo
{
    public string Name { get; set; } = string.Empty;

    public string Industry { get; set; } = string.Empty;

    /// <summary>One of <see cref="CompanySizes.All"/>.</summary>
    public string Size { get; set; } = string.Empty;

    public string Country { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string? Website { get; set; }

    /// <summary>Legal identifier (ICE, SIRET, ...). Optional.</summary>
    public string? LegalId { get; set; }
}
