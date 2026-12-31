using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Contracts.Users;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using SharedKernel;

namespace Modules.Users.Application.Authentication.TwoFactor.EnableTwoFactor;

internal sealed class EnableTwoFactorCommandHandler(
    IUserContext userContext,
    IUserRepository userRepository,
    ITwoFactorRepository twoFactorRepository,
    CredentialVerifier credentialVerifier,
    ITwoFactorAuthenticator authenticator,
    IUnitOfWork unitOfWork) : ICommandHandler<EnableTwoFactorCommand, RecoveryCodesResponse>
{
    public async Task<Result<RecoveryCodesResponse>> Handle(EnableTwoFactorCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId != userContext.UserId)
        {
            return Result.Failure<RecoveryCodesResponse>(UserErrors.Unauthorized);
        }

        Option<User> optionUser = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (!optionUser.IsSome)
        {
            return Result.Failure<RecoveryCodesResponse>(UserErrors.NotFound(request.UserId));
        }

        User user = optionUser.ValueOrThrow();

        Result enable = user.EnableTwoFactor();
        if (enable.IsFailure)
        {
            return Result.Failure<RecoveryCodesResponse>(enable.Error);
        }

        // Proves the app was set up correctly; nothing is saved otherwise, so nobody locks themselves out.
        Result code = await credentialVerifier.VerifySecondFactorAsync(user, request.Code, cancellationToken);
        if (code.IsFailure)
        {
            return Result.Failure<RecoveryCodesResponse>(code.Error);
        }

        IReadOnlyList<string> recoveryCodes = authenticator.GenerateRecoveryCodes();

        await twoFactorRepository.DeleteRecoveryCodesAsync(user.Id, cancellationToken);
        twoFactorRepository.InsertRecoveryCodes(
            recoveryCodes.Select(plain => RecoveryCode.Create(user.Id, authenticator.HashRecoveryCode(plain))));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RecoveryCodesResponse(recoveryCodes);
    }
}
