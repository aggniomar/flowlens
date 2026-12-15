using FlowLens.Application.Profile;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(r => r.FirstName).Required("Le prénom");
        RuleFor(r => r.LastName).Required("Le nom");
        RuleFor(r => r.Phone).ValidPhone();
        RuleFor(r => r.JobTitle).Required("Le poste");
        RuleFor(r => r.Company).NotNull().WithMessage("Les informations de l'entreprise sont obligatoires.")
            .SetValidator(new CompanyDtoValidator());
    }
}
