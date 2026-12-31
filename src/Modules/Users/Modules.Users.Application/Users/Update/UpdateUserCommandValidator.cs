using Modules.Users.Domain.Errors;
using Modules.Users.Domain.ValueObjects;
using Application.Core.Extensions;
using FluentValidation;
using Modules.Users.Application.Core.Errors;

namespace Modules.Users.Application.Users.Update;

internal sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithError(UsersValidationErrors.UpdateUser.UserIdIsRequired);

        RuleFor(x => x.Username)
            .NotEmpty().WithError(UsersValidationErrors.UpdateUser.UsernameIsRequired)
            .MaximumLength(Username.MaxRequestLength).WithError(UsernameErrors.TooLongForRequest)
            .Must(Username.HasOnlySafeCharacters).WithError(UsernameErrors.InvalidCharacters);
    }
}
