using Modules.Users.Domain.Entities;
using Modules.Users.Domain.ValueObjects;
using SharedKernel;

namespace Modules.Users.Domain.Repositories;

public interface IUserRepository
{
    Task<Option<User>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Option<User>> GetByEmailAsync(Email email, CancellationToken cancellationToken = default);

    Task<bool> EmailNotUniqueAsync(Email email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts a failed sign-in atomically and locks the account once <paramref name="maxAttempts"/> is reached.
    /// Runs immediately, so parallel guesses can't slip past the limit.
    /// </summary>
    Task RecordFailedLoginAsync(
        Guid userId,
        int maxAttempts,
        DateTime lockoutEndUtc,
        CancellationToken cancellationToken = default);

    Task ResetFailedLoginsAsync(Guid userId, CancellationToken cancellationToken = default);

    void Insert(User user);

    void Remove(User user);
}
