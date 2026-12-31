using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Contracts.Users;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using SharedKernel;

namespace Modules.Users.Application.Authentication.TwoFactor.SetUpTwoFactor;

internal sealed class SetUpTwoFactorCommandHandler(
    IUserContext userContext,
    IUserRepository userRepository,
    CredentialVerifier credentialVerifier,
    ITwoFactorAuthenticator authenticator,
    IUnitOfWork unitOfWork) : ICommandHandler<SetUpTwoFactorCommand, TwoFactorSetupResponse>
{
    public async Task<Result<TwoFactorSetupResponse>> Handle(SetUpTwoFactorCommand request, CancellationToken cancellationToken)
    {
        if (request.UserId != userContext.UserId)
        {
            return Result.Failure<TwoFactorSetupResponse>(UserErrors.Unauthorized);
        }

        Option<User> optionUser = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (!optionUser.IsSome)
        {
            return Result.Failure<TwoFactorSetupResponse>(UserErrors.NotFound(request.UserId));
        }

        User user = optionUser.ValueOrThrow();

        Result password = await credentialVerifier.ConfirmPasswordAsync(user, request.Password, cancellationToken);
        if (password.IsFailure)
        {
            return Result.Failure<TwoFactorSetupResponse>(password.Error);
        }

        string secret = authenticator.GenerateSecret();

        Result setup = user.BeginTwoFactorSetup(authenticator.Protect(secret, user.Id));
        if (setup.IsFailure)
        {
            return Result.Failure<TwoFactorSetupResponse>(setup.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new TwoFactorSetupResponse(secret, authenticator.CreateUri(secret, user.Email.Value));
    }
}
