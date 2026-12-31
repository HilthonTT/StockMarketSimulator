using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Modules.Users.Infrastructure.Authentication;
using Modules.Users.Infrastructure.Authentication.Options;
using NSubstitute;
using SharedKernel;

namespace Application.UnitTests.Users;

public sealed class TwoFactorAuthenticatorTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 10, DateTimeKind.Utc);
    private static readonly long Step = new DateTimeOffset(Now).ToUnixTimeSeconds() / 30;

    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();
    private readonly TwoFactorAuthenticator _authenticator;
    private readonly Guid _userId = Guid.CreateVersion7();

    public TwoFactorAuthenticatorTests()
    {
        _clock.UtcNow.Returns(Now);
        _authenticator = Create("a-test-key-that-is-long-enough-123456");
    }

    // The last six digits of the SHA-1 test vectors in RFC 6238, appendix B.
    [Theory]
    [InlineData(59, "287082")]
    [InlineData(1111111109, "081804")]
    [InlineData(1234567890, "005924")]
    [InlineData(20000000000, "353130")]
    public void ComputeCode_Should_MatchTheStandard(long unixSeconds, string expected) =>
        Assert.Equal(expected, TwoFactorAuthenticator.ComputeCode("12345678901234567890"u8.ToArray(), unixSeconds / 30));

    [Fact]
    public void Base32_Should_MatchTheStandardAndRoundTrip()
    {
        // RFC 4648, section 10.
        Assert.Equal("MZXW6YTB", TwoFactorAuthenticator.ToBase32(Encoding.ASCII.GetBytes("fooba")));

        byte[] secret = RandomNumberGenerator.GetBytes(20);
        Assert.Equal(secret, TwoFactorAuthenticator.FromBase32(TwoFactorAuthenticator.ToBase32(secret)));
    }

    [Theory]
    [InlineData(-2, false)]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void FindMatchingStep_Should_AllowOneStepOfClockDrift(int offset, bool accepted)
    {
        string secret = _authenticator.GenerateSecret();
        string code = TwoFactorAuthenticator.ComputeCode(TwoFactorAuthenticator.FromBase32(secret), Step + offset);

        long? step = _authenticator.FindMatchingStep(_authenticator.Protect(secret, _userId), _userId, code);

        Assert.Equal(accepted ? Step + offset : null, step);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("１２３４５６")]
    [InlineData("ABCD-EFGH-IJKL-MNOP")]
    public void FindMatchingStep_Should_IgnoreAnythingButSixDigits(string code) =>
        Assert.Null(_authenticator.FindMatchingStep(
            _authenticator.Protect(_authenticator.GenerateSecret(), _userId), _userId, code));

    [Fact]
    public void Protect_Should_HideTheSecret_AndBindItToTheUserAndKey()
    {
        string secret = _authenticator.GenerateSecret();
        string stored = _authenticator.Protect(secret, _userId);

        Assert.DoesNotContain(secret, stored, StringComparison.Ordinal);
        Assert.NotEqual(stored, _authenticator.Protect(secret, _userId));

        // Copied to another account's row, or read with another key, it must not work.
        Assert.ThrowsAny<CryptographicException>(() =>
            _authenticator.FindMatchingStep(stored, Guid.CreateVersion7(), "123456"));
        Assert.ThrowsAny<CryptographicException>(() =>
            Create("another-test-key-that-is-long-enough").FindMatchingStep(stored, _userId, "123456"));
    }

    [Fact]
    public void RecoveryCodes_Should_BeUnique_AndTolerateHowTheyAreTyped()
    {
        IReadOnlyList<string> codes = _authenticator.GenerateRecoveryCodes();

        Assert.Equal(10, codes.Distinct().Count());
        Assert.Matches("^[A-Z2-7]{4}(-[A-Z2-7]{4}){3}$", codes[0]);
        Assert.Equal(
            _authenticator.HashRecoveryCode(codes[0]),
            _authenticator.HashRecoveryCode($" {codes[0].Replace("-", "", StringComparison.Ordinal).ToLowerInvariant()} "));
    }

    private TwoFactorAuthenticator Create(string key) =>
        new(Options.Create(new TwoFactorOptions { EncryptionKey = key }), _clock);
}
