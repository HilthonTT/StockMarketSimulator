using SharedKernel;

namespace Modules.Users.Domain.Errors;

public static class TwoFactorErrors
{
    /// <summary>The password was right; the client must ask for a code and send both.</summary>
    public static readonly Error Required = Error.Forbidden(
        "Users.TwoFactorRequired",
        "Enter the code from your authenticator app");

    public static readonly Error InvalidCode = Error.Forbidden(
        "Users.InvalidTwoFactorCode",
        "That code is incorrect or was already used");

    public static readonly Error AlreadyEnabled = Error.Conflict(
        "Users.TwoFactorAlreadyEnabled",
        "Two-factor sign-in is already on");

    public static readonly Error NotSetUp = Error.Problem(
        "Users.TwoFactorNotSetUp",
        "Start two-factor setup first");
}
