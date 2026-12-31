using SharedKernel;

namespace Modules.Users.Domain.Entities;

/// <summary>A single-use link to choose a new password. Only the hash of its secret is stored.</summary>
public sealed class PasswordResetToken : Entity
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private PasswordResetToken()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTime ExpiresOnUtc { get; private set; }

    public static PasswordResetToken Create(Guid userId, string tokenHash, DateTime utcNow)
    {
        Ensure.NotNullOrEmpty(userId, nameof(userId));
        Ensure.NotNullOrEmpty(tokenHash, nameof(tokenHash));

        return new PasswordResetToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresOnUtc = utcNow.Add(Lifetime),
        };
    }
}
