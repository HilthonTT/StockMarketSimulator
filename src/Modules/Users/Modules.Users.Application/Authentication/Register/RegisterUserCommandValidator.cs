using Modules.Users.Domain.Errors;
using Application.Core.Extensions;
using FluentValidation;
using Modules.Users.Application.Core.Errors;
using Modules.Users.Domain.ValueObjects;

namespace Modules.Users.Application.Authentication.Register;

internal sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithError(UsersValidationErrors.RegisterUser.EmailIsRequired)
            .EmailAddress().WithError(UsersValidationErrors.RegisterUser.EmailFormatIsInvalid)
            .MaximumLength(Email.MaxLength).WithError(UsersValidationErrors.RegisterUser.EmailIsTooLong);

        RuleFor(x => x.Password)
            .NotEmpty().WithError(UsersValidationErrors.RegisterUser.PasswordIsRequired)
            .MinimumLength(Password.MinimumLength).WithError(UsersValidationErrors.RegisterUser.PasswordIsTooShort)
            .MaximumLength(Password.MaximumLength).WithError(PasswordErrors.TooLong)
            .Must(p => p.Any(char.IsLower)).WithError(UsersValidationErrors.RegisterUser.PasswordMissingLowercase)
            .Must(p => p.Any(char.IsUpper)).WithError(UsersValidationErrors.RegisterUser.PasswordMissingUppercase)
            .Must(p => p.Any(char.IsDigit)).WithError(UsersValidationErrors.RegisterUser.PasswordMissingDigit)
            .Must(p => p.Any(c => !char.IsLetterOrDigit(c))).WithError(UsersValidationErrors.RegisterUser.PasswordMissingNonAlphaNumeric);

        RuleFor(x => x.Username)
            .NotEmpty().WithError(UsersValidationErrors.RegisterUser.UsernameIsRequired)
            .MaximumLength(Username.MaxRequestLength).WithError(UsernameErrors.TooLongForRequest)
            .Must(Username.HasOnlySafeCharacters).WithError(UsernameErrors.InvalidCharacters);
    }
}
