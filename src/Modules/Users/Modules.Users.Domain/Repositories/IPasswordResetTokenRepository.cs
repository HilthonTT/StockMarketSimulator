using Modules.Users.Domain.Entities;

namespace Modules.Users.Domain.Repositories;

public interface IPasswordResetTokenRepository
{
    void Insert(PasswordResetToken token);

    /// <summary>Deletes the token and returns its user, or null when it is unknown, expired or already used.</summary>
    Task<Guid?> ConsumeAsync(string tokenHash, DateTime utcNow, CancellationToken cancellationToken = default);

    Task DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
