using FlowLens.Application.Repositories;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class AddRepositoryRequestValidator : AbstractValidator<AddRepositoryRequest>
{
    public AddRepositoryRequestValidator()
    {
        RuleFor(r => r.Url).Required("Le lien du dépôt", 2048);
        RuleFor(r => r.Token).MaximumLength(1000).WithMessage("Le jeton est trop long.");
        RuleFor(r => r)
            .Must(r => string.IsNullOrWhiteSpace(r.Token) || r.CredentialId is null)
            .WithName("token")
            .WithMessage("Collez un nouveau jeton ou choisissez un jeton enregistré, pas les deux.");
    }
}
