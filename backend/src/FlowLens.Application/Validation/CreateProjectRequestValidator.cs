using FlowLens.Application.Projects;
using FlowLens.Domain.Projects;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class CreateProjectRequestValidator : AbstractValidator<CreateProjectRequest>
{
    public CreateProjectRequestValidator()
    {
        RuleFor(r => r.Name).Required("Le nom du projet", Project.NameMaxLength);
        RuleFor(r => r.Description).MaximumLength(Project.DescriptionMaxLength)
            .WithMessage($"La description ne doit pas dépasser {Project.DescriptionMaxLength} caractères.");
    }
}
