using FlowLens.Application.Projects;
using FlowLens.Domain.Projects;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class UpdateProjectRequestValidator : AbstractValidator<UpdateProjectRequest>
{
    public UpdateProjectRequestValidator()
    {
        RuleFor(r => r.Name!).Required("Le nom du projet", Project.NameMaxLength).When(r => r.Name is not null);
        RuleFor(r => r.Description).MaximumLength(Project.DescriptionMaxLength)
            .WithMessage($"La description ne doit pas dépasser {Project.DescriptionMaxLength} caractères.");
    }
}
