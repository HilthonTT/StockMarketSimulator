namespace Modules.Users.Contracts.Users;

public sealed record LoginRequest(string Email, string Password, string? TwoFactorCode = null);
