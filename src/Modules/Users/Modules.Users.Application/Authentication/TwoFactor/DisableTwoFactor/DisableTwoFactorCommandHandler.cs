using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using SharedKernel;

namespace Modules.Users.Application.Authentication.TwoFactor.DisableTwoFactor;

internal sealed class DisableTwoFactorCommandHandler(
    IUserContext userContext,
    IUserRepository userRepository,
    ITwoFactorRepository twoFactorRepository,
    CredentialVerifier credentialVerifier,
    IUnitOfWork unitOfWork) : ICommandHandler<DisableTwoFactorCommand>
{
    public async Task<Result> Handle(DisableTwoFactorCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId != userContext.UserId)
        {
            return Result.Failure(UserErrors.Unauthorized);
        }

        Option<User> optionUser = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (!optionUser.IsSome)
        {
            return Result.Failure(UserErrors.NotFound(request.UserId));
        }

        User user = optionUser.ValueOrThrow();

        if (!user.TwoFactorEnabled)
        {
            return Result.Success();
        }

        Result password = await credentialVerifier.ConfirmPasswordAsync(user, request.Password, cancellationToken);
        if (password.IsFailure)
        {
            return password;
        }

        Result code = await credentialVerifier.VerifySecondFactorAsync(user, request.Code, cancellationToken);
        if (code.IsFailure)
        {
            return code;
        }

        user.DisableTwoFactor();

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await twoFactorRepository.DeleteRecoveryCodesAsync(user.Id, cancellationToken);

        return Result.Success();
    }
}
