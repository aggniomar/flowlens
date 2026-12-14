namespace FlowLens.Application.Auth;

/// <summary>Registration form: personal section plus the mandatory company section (EF-01).</summary>
public sealed record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string ConfirmPassword,
    string Phone,
    string JobTitle,
    CompanyDto Company);
