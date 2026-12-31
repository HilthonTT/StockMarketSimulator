using System.Data;
using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using Modules.Users.Domain.ValueObjects;
using SharedKernel;

namespace Modules.Users.Application.Authentication.ResetPassword;

/// <summary>Two-factor sign-in stays on: access to someone's inbox alone must not open their account.</summary>
internal sealed class ResetPasswordCommandHandler(
    IUserRepository userRepository,
    IPasswordResetTokenRepository passwordResetTokenRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ITokenProvider tokenProvider,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<ResetPasswordCommand>
{
    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // Before the token is used up: a password that breaks the rules must not cost the user their link.
        Result<Password> passwordResult = Password.Create(request.NewPassword);
        if (passwordResult.IsFailure)
        {
            return passwordResult;
        }

        using IDbTransaction transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        Guid? userId = await passwordResetTokenRepository.ConsumeAsync(
            tokenProvider.HashRefreshToken(request.Token),
            dateTimeProvider.UtcNow,
            cancellationToken);

        if (userId is null)
        {
            return Result.Failure(PasswordResetErrors.InvalidToken);
        }

        Option<User> optionUser = await userRepository.GetByIdAsync(userId.Value, cancellationToken);
        if (!optionUser.IsSome)
        {
            return Result.Failure(PasswordResetErrors.InvalidToken);
        }

        User user = optionUser.ValueOrThrow();

        user.ChangePassword(passwordHasher.Hash(request.NewPassword));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Whoever knew the old password is signed out everywhere, and a lockout they caused is lifted. Not with
        // two-factor sign-in: someone in the inbox could then keep resetting to get more guesses at the code.
        await refreshTokenRepository.BatchDeleteAsync(user.Id, cancellationToken);

        if (!user.TwoFactorEnabled)
        {
            await userRepository.ResetFailedLoginsAsync(user.Id, cancellationToken);
        }

        transaction.Commit();

        return Result.Success();
    }
}
