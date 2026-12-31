using Microsoft.EntityFrameworkCore;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Repositories;
using Modules.Users.Infrastructure.Database;

namespace Modules.Users.Infrastructure.Repositories;

internal sealed class PasswordResetTokenRepository(UsersDbContext context) : IPasswordResetTokenRepository
{
    public void Insert(PasswordResetToken token) => context.PasswordResetTokens.Add(token);

    public async Task<Guid?> ConsumeAsync(string tokenHash, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        Guid? userId = await context.PasswordResetTokens
            .Where(t => t.TokenHash == tokenHash && t.ExpiresOnUtc > utcNow)
            .Select(t => (Guid?)t.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        // The delete decides: of two concurrent requests with the same link, only one removes the row.
        return userId is not null &&
            await context.PasswordResetTokens.Where(t => t.TokenHash == tokenHash).ExecuteDeleteAsync(cancellationToken) == 1
                ? userId
                : null;
    }

    public Task DeleteByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        context.PasswordResetTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
