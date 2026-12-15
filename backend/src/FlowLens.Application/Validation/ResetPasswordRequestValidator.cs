using FlowLens.Application.Auth;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(r => r.UserId).NotEmpty();
        RuleFor(r => r.Token).NotEmpty();
        RuleFor(r => r.NewPassword).StrongPassword();
        RuleFor(r => r.ConfirmPassword).Equal(r => r.NewPassword).WithMessage("Les mots de passe ne correspondent pas.");
    }
}
