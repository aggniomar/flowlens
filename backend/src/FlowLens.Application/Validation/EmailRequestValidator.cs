using FlowLens.Application.Auth;
using FluentValidation;

namespace FlowLens.Application.Validation;

public sealed class EmailRequestValidator : AbstractValidator<EmailRequest>
{
    public EmailRequestValidator() => RuleFor(r => r.Email).ValidEmail();
}
