using FluentValidation;

namespace Modules.Users.Application.Authentication.TwoFactor.SetUpTwoFactor;

internal sealed class SetUpTwoFactorCommandValidator : AbstractValidator<SetUpTwoFactorCommand>
{
    public SetUpTwoFactorCommandValidator()
    {
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}
