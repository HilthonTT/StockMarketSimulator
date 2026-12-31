using SharedKernel;

namespace Modules.Users.Domain.Errors;

public static class PasswordResetErrors
{
    public static readonly Error InvalidToken = Error.Problem(
        "Users.InvalidPasswordResetToken",
        "This reset link has expired or was already used. Request a new one");
}
