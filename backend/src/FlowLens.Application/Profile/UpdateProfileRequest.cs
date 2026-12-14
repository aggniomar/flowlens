using FlowLens.Application.Auth;

namespace FlowLens.Application.Profile;

/// <summary>Editable profile fields (EF-11). E-mail and password are changed elsewhere.</summary>
public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string Phone,
    string JobTitle,
    CompanyDto Company);
