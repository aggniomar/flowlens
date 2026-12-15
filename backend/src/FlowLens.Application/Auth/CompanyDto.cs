namespace FlowLens.Application.Auth;

/// <summary>Company section of the registration and profile forms.</summary>
public sealed record CompanyDto(
    string Name,
    string Industry,
    string Size,
    string Country,
    string City,
    string Address,
    string? Website,
    string? LegalId);
