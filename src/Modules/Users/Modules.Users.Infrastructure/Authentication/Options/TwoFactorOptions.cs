namespace Modules.Users.Infrastructure.Authentication.Options;

internal sealed class TwoFactorOptions
{
    public const string SettingsKey = "TwoFactor";

    /// <summary>
    /// Encrypts authenticator secrets in the database. Changing it makes existing secrets unreadable, so
    /// everyone with two-factor sign-in would have to set it up again.
    /// </summary>
    public string EncryptionKey { get; init; } = string.Empty;
}
