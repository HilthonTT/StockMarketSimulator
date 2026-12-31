using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Contracts.Users;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using Modules.Users.Domain.ValueObjects;
using SharedKernel;

namespace Modules.Users.Application.Authentication.Login;

internal sealed class LoginUserCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    CredentialVerifier credentialVerifier) : ICommandHandler<LoginUserCommand, TokenResponse>
{
    internal const int MaxFailedAttempts = 10;
    internal static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    // Verified against when there is no usable account, so every failure costs one password hash and
    // response times don't reveal which emails are registered. (16-byte salt + 32-byte key, all zero.)
    private static readonly string DummyPasswordHash = Convert.ToBase64String(new byte[48]);

    public async Task<Result<TokenResponse>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        Result<Email> emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
        {
            return Result.Failure<TokenResponse>(emailResult.Error);
        }

        Option<User> userOption = await userRepository.GetByEmailAsync(emailResult.Value, cancellationToken);
        if (!userOption.IsSome)
        {
            passwordHasher.Verify(request.Password, DummyPasswordHash);
            return Result.Failure<TokenResponse>(UserErrors.InvalidCredentials);
        }

        User user = userOption.ValueOrThrow();

        bool verified = passwordHasher.Verify(request.Password, user.PasswordHash);

        if (!user.EmailVerified || user.IsLockedOut(dateTimeProvider.UtcNow))
        {
            return Result.Failure<TokenResponse>(UserErrors.InvalidCredentials);
        }

        if (!verified)
        {
            await credentialVerifier.RecordFailureAsync(user, cancellationToken);

            return Result.Failure<TokenResponse>(UserErrors.InvalidCredentials);
        }

        if (user.TwoFactorEnabled)
        {
            // Neither path clears the failure count: only a complete sign-in does. Otherwise someone who knows
            // the password could keep resetting the lockout while guessing codes.
            if (string.IsNullOrWhiteSpace(request.TwoFactorCode))
            {
                return Result.Failure<TokenResponse>(TwoFactorErrors.Required);
            }

            Result secondFactor = await credentialVerifier.VerifySecondFactorAsync(user, request.TwoFactorCode, cancellationToken);
            if (secondFactor.IsFailure)
            {
                return Result.Failure<TokenResponse>(secondFactor.Error);
            }
        }

        if (user.AccessFailedCount > 0 || user.LockoutEndUtc is not null)
        {
            await userRepository.ResetFailedLoginsAsync(user.Id, cancellationToken);
        }

        string token = tokenProvider.Create(user);

        // Only the hash is stored; the plain token goes back to the client once.
        string plainRefreshToken = tokenProvider.GenerateRefreshToken();

        var refreshToken = RefreshToken.Create(tokenProvider.HashRefreshToken(plainRefreshToken), user.Id);

        refreshTokenRepository.Insert(refreshToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new TokenResponse(token, plainRefreshToken);
    }
}
