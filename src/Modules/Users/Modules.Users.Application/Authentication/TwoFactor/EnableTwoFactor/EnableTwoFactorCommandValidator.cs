using FluentValidation;

namespace Modules.Users.Application.Authentication.TwoFactor.EnableTwoFactor;

internal sealed class EnableTwoFactorCommandValidator : AbstractValidator<EnableTwoFactorCommand>
{
    public EnableTwoFactorCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
    }
}
