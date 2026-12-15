using FlowLens.Application.Repositories;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class DetectRepositoryRequestValidator : AbstractValidator<DetectRepositoryRequest>
{
    public DetectRepositoryRequestValidator()
    {
        RuleFor(r => r.Url).Required("Le lien du dépôt", 2048);
    }
}
