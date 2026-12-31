using Application.Core.Extensions;
using FluentValidation;
using Modules.Users.Application.Core.Errors;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.ValueObjects;

namespace Modules.Users.Application.Authentication.ResetPassword;

internal sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(128);

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithError(UsersValidationErrors.ChangePassword.NewPasswordRequired)
            .MinimumLength(Password.MinimumLength).WithError(UsersValidationErrors.ChangePassword.NewPasswordIsTooShort)
            .MaximumLength(Password.MaximumLength).WithError(PasswordErrors.TooLong);
    }
}
