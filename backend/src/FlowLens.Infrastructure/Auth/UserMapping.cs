using FlowLens.Application.Auth;
using FlowLens.Domain.Users;

namespace FlowLens.Infrastructure.Auth;

/// <summary>Maps between the <see cref="User"/> entity and the API DTOs.</summary>
internal static class UserMapping
{
    public static UserResponse ToResponse(this User user) => new(
        user.Id,
        user.Email ?? string.Empty,
        user.FirstName,
        user.LastName,
        user.PhoneNumber ?? string.Empty,
        user.JobTitle,
        new CompanyDto(
            user.Company.Name,
            user.Company.Industry,
            user.Company.Size,
            user.Company.Country,
            user.Company.City,
            user.Company.Address,
            user.Company.Website,
            user.Company.LegalId));

    public static CompanyInfo ToCompanyInfo(this CompanyDto company) => new()
    {
        Name = company.Name.Trim(),
        Industry = company.Industry.Trim(),
        Size = company.Size,
        Country = company.Country.Trim(),
        City = company.City.Trim(),
        Address = company.Address.Trim(),
        Website = string.IsNullOrWhiteSpace(company.Website) ? null : company.Website.Trim(),
        LegalId = string.IsNullOrWhiteSpace(company.LegalId) ? null : company.LegalId.Trim(),
    };
}
