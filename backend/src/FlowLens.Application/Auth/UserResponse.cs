namespace FlowLens.Application.Auth;

/// <summary>The current user's profile as returned by the API.</summary>
public sealed record UserResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string Phone,
    string JobTitle,
    CompanyDto Company);
