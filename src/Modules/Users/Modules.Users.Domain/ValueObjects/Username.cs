using Modules.Users.Domain.Errors;
using SharedKernel;

namespace Modules.Users.Domain.ValueObjects;

public sealed record Username : ValueObject
{
    public const int MaxLength = 255;

    /// <summary>Longest name a user can pick today (the column still allows <see cref="MaxLength"/>).</summary>
    public const int MaxRequestLength = 50;

    private Username() { } // Required by EF Core

    private Username(string value) => Value = value;

    public string Value { get; } = null!;

    public static implicit operator string(Username? username) => username?.Value ?? string.Empty;

    public static Result<Username> Create(string? username) =>
        Result.Create(username, UsernameErrors.Empty)
            .Ensure(u => !string.IsNullOrWhiteSpace(username), UsernameErrors.Empty)
            .Ensure(u => u.Length <= MaxLength, UsernameErrors.TooLong)
        .Map(u => new Username(u));

    /// <summary>
    /// False for control and invisible formatting characters, which allow look-alike names on the leaderboard.
    /// Checked on requests only, not in <see cref="Create"/>: stored names must always load.
    /// </summary>
    public static bool HasOnlySafeCharacters(string? username) =>
        username is null || !username.Any(c =>
            char.IsControl(c) || char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.Format);

    public override IEnumerable<object> GetAtomicValues()
    {
        yield return Value;
    }
}
