using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Modules.Users.Contracts.Users;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using SharedKernel;

namespace Modules.Users.Application.Authentication.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusQueryHandler(
    IUserContext userContext,
    IUserRepository userRepository,
    ITwoFactorRepository twoFactorRepository) : IQueryHandler<GetTwoFactorStatusQuery, TwoFactorStatusResponse>
{
    public async Task<Result<TwoFactorStatusResponse>> Handle(GetTwoFactorStatusQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId != userContext.UserId)
        {
            return Result.Failure<TwoFactorStatusResponse>(UserErrors.Unauthorized);
        }

        Option<User> optionUser = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (!optionUser.IsSome)
        {
            return Result.Failure<TwoFactorStatusResponse>(UserErrors.NotFound(request.UserId));
        }

        User user = optionUser.ValueOrThrow();

        return new TwoFactorStatusResponse(
            user.TwoFactorEnabled,
            user.TwoFactorEnabled ? await twoFactorRepository.CountRecoveryCodesAsync(user.Id, cancellationToken) : 0);
    }
}
