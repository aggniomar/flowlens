using FlowLens.Application.Auth;
using FluentValidation;

namespace FlowLens.Application.Validation;

/// <summary>Validates both mandatory sections of the registration form (EF-01, EF-02, RG-01).</summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(r => r.FirstName).Required("Le prénom");
        RuleFor(r => r.LastName).Required("Le nom");
        RuleFor(r => r.Email).ValidEmail();
        RuleFor(r => r.Password).StrongPassword();
        RuleFor(r => r.ConfirmPassword).Equal(r => r.Password).WithMessage("Les mots de passe ne correspondent pas.");
        RuleFor(r => r.Phone).ValidPhone();
        RuleFor(r => r.JobTitle).Required("Le poste");
        RuleFor(r => r.Company).NotNull().WithMessage("Les informations de l'entreprise sont obligatoires.")
            .SetValidator(new CompanyDtoValidator());
    }
}
