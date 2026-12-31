namespace Modules.Users.Application.Abstractions.Authentication;

public interface ITwoFactorAuthenticator
{
    /// <summary>A new random secret, Base32-encoded the way authenticator apps expect.</summary>
    string GenerateSecret();

    /// <summary>The <c>otpauth://</c> address shown to authenticator apps as a QR code.</summary>
    string CreateUri(string secret, string accountName);

    /// <summary>Encrypts a secret for storage. The result only decrypts for the same user.</summary>
    string Protect(string secret, Guid userId);

    /// <summary>The time step <paramref name="code"/> belongs to, or null when it doesn't match now.</summary>
    long? FindMatchingStep(string protectedSecret, Guid userId, string code);

    IReadOnlyList<string> GenerateRecoveryCodes();

    string HashRecoveryCode(string code);
}
