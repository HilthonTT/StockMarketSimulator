using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Infrastructure.Authentication.Options;
using SharedKernel;

namespace Modules.Users.Infrastructure.Authentication;

/// <summary>Time-based one-time passwords (RFC 6238) with the settings every authenticator app supports.</summary>
internal sealed class TwoFactorAuthenticator(
    IOptions<TwoFactorOptions> options,
    IDateTimeProvider dateTimeProvider) : ITwoFactorAuthenticator
{
    private const string Issuer = "StockMarketSimulator";
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private const int StepSeconds = 30;
    private const int RecoveryCodeCount = 10;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    // Secrets must be readable to check codes, so they are encrypted rather than hashed.
    private readonly byte[] _key = HKDF.DeriveKey(
        HashAlgorithmName.SHA256,
        Encoding.UTF8.GetBytes(options.Value.EncryptionKey),
        outputLength: 32,
        info: "two-factor-secret"u8.ToArray());

    public string GenerateSecret() => ToBase32(RandomNumberGenerator.GetBytes(20));

    public string CreateUri(string secret, string accountName) =>
        $"otpauth://totp/{Issuer}:{Uri.EscapeDataString(accountName)}?secret={secret}&issuer={Issuer}";

    public string Protect(string secret, Guid userId)
    {
        byte[] plain = Encoding.ASCII.GetBytes(secret);
        byte[] output = new byte[NonceSize + TagSize + plain.Length];
        Span<byte> nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagSize);
        aes.Encrypt(
            nonce,
            plain,
            output.AsSpan(NonceSize + TagSize),
            output.AsSpan(NonceSize, TagSize),
            userId.ToByteArray());

        return Convert.ToBase64String(output);
    }

    public long? FindMatchingStep(string protectedSecret, Guid userId, string code)
    {
        string digits = code.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (digits.Length != 6 || !digits.All(char.IsAsciiDigit))
        {
            return null;
        }

        byte[] secret = FromBase32(Unprotect(protectedSecret, userId));
        long current = new DateTimeOffset(dateTimeProvider.UtcNow, TimeSpan.Zero).ToUnixTimeSeconds() / StepSeconds;

        // One step either way allows for clock drift and a code typed as it changes.
        for (long step = current - 1; step <= current + 1; step++)
        {
            if (CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(ComputeCode(secret, step)),
                Encoding.ASCII.GetBytes(digits)))
            {
                return step;
            }
        }

        return null;
    }

    // 80 random bits each, so a plain hash is enough: they can't be guessed even from a leaked database.
    public IReadOnlyList<string> GenerateRecoveryCodes() =>
        [.. Enumerable.Range(0, RecoveryCodeCount).Select(_ =>
            string.Join('-', ToBase32(RandomNumberGenerator.GetBytes(10)).Chunk(4).Select(part => new string(part))))];

    public string HashRecoveryCode(string code)
    {
        string normalized = new([.. code.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant)]);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(normalized)));
    }

    internal static string ComputeCode(byte[] secret, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);

        Span<byte> hash = stackalloc byte[HMACSHA1.HashSizeInBytes];
        HMACSHA1.HashData(secret, counter, hash);

        int number = BinaryPrimitives.ReadInt32BigEndian(hash[(hash[^1] & 0x0F)..]) & 0x7FFFFFFF;

        return (number % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    internal static byte[] FromBase32(string value)
    {
        byte[] result = new byte[value.Length * 5 / 8];
        int buffer = 0, bits = 0, index = 0;

        foreach (char c in value)
        {
            buffer = (buffer << 5) | Base32Alphabet.IndexOf(c, StringComparison.Ordinal);
            bits += 5;

            if (bits >= 8)
            {
                bits -= 8;
                result[index++] = (byte)(buffer >> bits);
                buffer &= (1 << bits) - 1;
            }
        }

        return result;
    }

    // Only called with lengths that are a multiple of five bytes, so no padding is needed.
    internal static string ToBase32(byte[] data)
    {
        var result = new StringBuilder(data.Length * 8 / 5);
        int buffer = 0, bits = 0;

        foreach (byte b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;

            while (bits >= 5)
            {
                bits -= 5;
                result.Append(Base32Alphabet[buffer >> bits]);
                buffer &= (1 << bits) - 1;
            }
        }

        return result.ToString();
    }

    private string Unprotect(string protectedSecret, Guid userId)
    {
        byte[] input = Convert.FromBase64String(protectedSecret);
        byte[] plain = new byte[input.Length - NonceSize - TagSize];

        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(
            input.AsSpan(0, NonceSize),
            input.AsSpan(NonceSize + TagSize),
            input.AsSpan(NonceSize, TagSize),
            plain,
            userId.ToByteArray());

        return Encoding.ASCII.GetString(plain);
    }
}
