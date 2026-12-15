using FlowLens.Application.Auth;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.Email).ValidEmail();
        RuleFor(r => r.Password).NotEmpty().WithMessage("Le mot de passe est obligatoire.");
    }
}
