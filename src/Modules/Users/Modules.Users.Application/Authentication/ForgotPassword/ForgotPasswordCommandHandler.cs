using Application.Abstractions.Caching;
using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.BackgroundJobs;
using Modules.Users.Domain.ValueObjects;
using SharedKernel;

namespace Modules.Users.Application.Authentication.ForgotPassword;

/// <summary>
/// Does the same work for every address and leaves the account lookup to a background job, so neither the
/// answer nor its timing tells whether the address has an account.
/// </summary>
internal sealed class ForgotPasswordCommandHandler(
    ICacheService cacheService,
    IUserJobScheduler userJobScheduler) : ICommandHandler<ForgotPasswordCommand>
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        Result<Email> emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
        {
            return emailResult;
        }

        string email = emailResult.Value.Value;

        // At most one email a minute per address: this endpoint must not be a way to flood an inbox.
        if (await cacheService.TryClaimAsync($"users:{email}:forgot-password", Cooldown, cancellationToken))
        {
            await userJobScheduler.SchedulePasswordResetAsync(email, cancellationToken);
        }

        return Result.Success();
    }
}
