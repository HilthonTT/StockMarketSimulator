using Microsoft.EntityFrameworkCore;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Repositories;
using Modules.Users.Infrastructure.Database;

namespace Modules.Users.Infrastructure.Repositories;

internal sealed class TwoFactorRepository(UsersDbContext context) : ITwoFactorRepository
{
    public async Task<bool> TryUseStepAsync(Guid userId, long step, CancellationToken cancellationToken = default) =>
        await context.Users
            .Where(u => u.Id == userId && (u.TwoFactorLastStep == null || u.TwoFactorLastStep < step))
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.TwoFactorLastStep, step), cancellationToken) == 1;

    public async Task<bool> TryUseRecoveryCodeAsync(Guid userId, string codeHash, CancellationToken cancellationToken = default) =>
        await context.RecoveryCodes
            .Where(c => c.UserId == userId && c.CodeHash == codeHash)
            .ExecuteDeleteAsync(cancellationToken) == 1;

    public Task<int> CountRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.RecoveryCodes.CountAsync(c => c.UserId == userId, cancellationToken);

    public Task DeleteRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.RecoveryCodes.Where(c => c.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    public void InsertRecoveryCodes(IEnumerable<RecoveryCode> codes) => context.RecoveryCodes.AddRange(codes);
}
