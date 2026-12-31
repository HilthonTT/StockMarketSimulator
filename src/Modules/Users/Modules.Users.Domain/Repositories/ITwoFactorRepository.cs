using Modules.Users.Domain.Entities;

namespace Modules.Users.Domain.Repositories;

public interface ITwoFactorRepository
{
    /// <summary>Atomically marks a time step as used; false when that step or a later one already was.</summary>
    Task<bool> TryUseStepAsync(Guid userId, long step, CancellationToken cancellationToken = default);

    /// <summary>Atomically deletes a recovery code; false when it doesn't exist (any more).</summary>
    Task<bool> TryUseRecoveryCodeAsync(Guid userId, string codeHash, CancellationToken cancellationToken = default);

    Task<int> CountRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default);

    Task DeleteRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default);

    void InsertRecoveryCodes(IEnumerable<RecoveryCode> codes);
}
