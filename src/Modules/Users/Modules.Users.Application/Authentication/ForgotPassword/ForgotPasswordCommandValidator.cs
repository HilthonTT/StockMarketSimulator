using FluentValidation;
using Modules.Users.Domain.ValueObjects;

namespace Modules.Users.Application.Authentication.ForgotPassword;

internal sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(Email.MaxLength).EmailAddress();
    }
}
