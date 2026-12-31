using SharedKernel;

namespace Modules.Users.Domain.Errors;

public static class UserErrors
{
    public static Error NotFound(Guid userId) => Error.NotFound(
       "Users.NotFound",
       $"The user with the Id = '{userId}' was not found");

    public static readonly Error Unauthorized = Error.Forbidden(
        "Users.Unauthorized",
        "You aren't allowed to perform this action or view this resource");

    public static readonly Error NotFoundByEmail = Error.NotFound(
        "Users.NotFoundByEmail",
        "The user with the specified email was not found");

    /// <summary>
    /// One answer for every failed sign-in (unknown email, wrong password, unverified, locked), so the
    /// response never tells an attacker which accounts exist.
    /// </summary>
    public static readonly Error InvalidCredentials = Error.NotFound(
        "Users.InvalidCredentials",
        "The email or password is incorrect, or sign-in is temporarily locked after too many attempts");

    public static readonly Error IncorrectPassword = Error.Forbidden(
        "Users.IncorrectPassword",
        "The password is incorrect, or confirmation is temporarily locked after too many attempts");

    public static readonly Error EmailNotUnique = Error.Conflict(
        "Users.EmailNotUnique",
        "The provided email is not unique");

    public static readonly Error EmailAlreadyVerified = Error.Problem(
        "Users.EmailAlreadyVerified",
        "The user has already been verified");
}
