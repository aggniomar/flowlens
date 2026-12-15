using FluentValidation;

namespace FlowLens.Application.Validation;

/// <summary>Field rules shared by several validators (EF-02). The frontend Zod schemas mirror them.</summary>
public static class ValidationRules
{
    public const int PasswordMinLength = 8;

    /// <summary>Digits, spaces, dots, dashes and parentheses, with an optional leading +; 8 to 20 characters.</summary>
    public const string PhonePattern = @"^\+?[0-9 .\-()]{8,20}$";

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Le mot de passe est obligatoire.")
            .MinimumLength(PasswordMinLength).WithMessage($"Le mot de passe doit contenir au moins {PasswordMinLength} caractères.")
            .Matches("[A-Z]").WithMessage("Le mot de passe doit contenir une majuscule.")
            .Matches("[a-z]").WithMessage("Le mot de passe doit contenir une minuscule.")
            .Matches("[0-9]").WithMessage("Le mot de passe doit contenir un chiffre.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Le mot de passe doit contenir un caractère spécial.");

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("L'e-mail est obligatoire.")
            .MaximumLength(256)
            .EmailAddress().WithMessage("L'e-mail n'est pas valide.");

    public static IRuleBuilderOptions<T, string> Required<T>(this IRuleBuilder<T, string> rule, string label, int maxLength = 100) =>
        rule.NotEmpty().WithMessage($"{label} est obligatoire.")
            .MaximumLength(maxLength).WithMessage($"{label} ne doit pas dépasser {maxLength} caractères.");

    public static IRuleBuilderOptions<T, string> ValidPhone<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().WithMessage("Le téléphone est obligatoire.")
            .Matches(PhonePattern).WithMessage("Le numéro de téléphone n'est pas valide.");
}
