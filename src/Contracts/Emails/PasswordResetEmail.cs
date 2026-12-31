namespace Contracts.Emails;

public sealed record PasswordResetEmail(string EmailTo, string ResetLink, TimeSpan ValidFor);
