using FlowLens.Application.Auth;
using FlowLens.Domain.Users;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class CompanyDtoValidator : AbstractValidator<CompanyDto>
{
    public CompanyDtoValidator()
    {
        RuleFor(c => c.Name).Required("La raison sociale", 200);
        RuleFor(c => c.Industry).Required("Le secteur");
        RuleFor(c => c.Size).NotEmpty().WithMessage("La taille est obligatoire.")
            .Must(size => CompanySizes.All.Contains(size))
            .WithMessage($"La taille doit être l'une des valeurs suivantes : {string.Join(", ", CompanySizes.All)}.");
        RuleFor(c => c.Country).Required("Le pays");
        RuleFor(c => c.City).Required("La ville");
        RuleFor(c => c.Address).Required("L'adresse", 300);
        RuleFor(c => c.Website)
            .MaximumLength(300)
            .Must(BeHttpUrl).WithMessage("Le site web doit être une adresse http(s) valide.")
            .When(c => !string.IsNullOrWhiteSpace(c.Website));
        RuleFor(c => c.LegalId).MaximumLength(50);
    }

    private static bool BeHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
