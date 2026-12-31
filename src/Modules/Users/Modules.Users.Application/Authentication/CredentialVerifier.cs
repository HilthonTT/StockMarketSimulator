using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Authentication.Login;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using SharedKernel;

namespace Modules.Users.Application.Authentication;

/// <summary>
/// Checks a password or second factor and counts every failure towards the sign-in lockout, so neither can be
/// guessed through another endpoint (for example with a stolen access token).
/// </summary>
internal sealed class CredentialVerifier(
    IUserRepository userRepository,
    ITwoFactorRepository twoFactorRepository,
    IPasswordHasher passwordHasher,
    ITwoFactorAuthenticator authenticator,
    IDateTimeProvider dateTimeProvider)
{
    public async Task<Result> ConfirmPasswordAsync(User user, string password, CancellationToken cancellationToken)
    {
        if (user.IsLockedOut(dateTimeProvider.UtcNow))
        {
            return Result.Failure(UserErrors.IncorrectPassword);
        }

        if (passwordHasher.Verify(password, user.PasswordHash))
        {
            return Result.Success();
        }

        await RecordFailureAsync(user, cancellationToken);

        return Result.Failure(UserErrors.IncorrectPassword);
    }

    /// <summary>Accepts an authenticator code or, once two-factor sign-in is on, a recovery code. Both work once.</summary>
    public async Task<Result> VerifySecondFactorAsync(User user, string code, CancellationToken cancellationToken)
    {
        if (!user.IsLockedOut(dateTimeProvider.UtcNow) && await IsValidAsync(user, code, cancellationToken))
        {
            return Result.Success();
        }

        await RecordFailureAsync(user, cancellationToken);

        return Result.Failure(TwoFactorErrors.InvalidCode);
    }

    public Task RecordFailureAsync(User user, CancellationToken cancellationToken) =>
        userRepository.RecordFailedLoginAsync(
            user.Id,
            LoginUserCommandHandler.MaxFailedAttempts,
            dateTimeProvider.UtcNow.Add(LoginUserCommandHandler.LockoutDuration),
            cancellationToken);

    private async Task<bool> IsValidAsync(User user, string code, CancellationToken cancellationToken)
    {
        if (user.TwoFactorSecret is null)
        {
            return false;
        }

        if (authenticator.FindMatchingStep(user.TwoFactorSecret, user.Id, code) is { } step)
        {
            return await twoFactorRepository.TryUseStepAsync(user.Id, step, cancellationToken);
        }

        return user.TwoFactorEnabled && await twoFactorRepository.TryUseRecoveryCodeAsync(
            user.Id,
            authenticator.HashRecoveryCode(code),
            cancellationToken);
    }
}
