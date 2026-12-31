namespace Modules.Users.Contracts.Users;

public sealed record TwoFactorStatusResponse(bool Enabled, int RecoveryCodesLeft);

public sealed record SetUpTwoFactorRequest(string Password);

/// <param name="Secret">For typing into an authenticator app by hand.</param>
/// <param name="Uri">The same secret as an <c>otpauth://</c> address, to show as a QR code.</param>
public sealed record TwoFactorSetupResponse(string Secret, string Uri);

public sealed record EnableTwoFactorRequest(string Code);

/// <param name="RecoveryCodes">Shown once; only their hashes are stored.</param>
public sealed record RecoveryCodesResponse(IReadOnlyList<string> RecoveryCodes);

public sealed record DisableTwoFactorRequest(string Password, string Code);
