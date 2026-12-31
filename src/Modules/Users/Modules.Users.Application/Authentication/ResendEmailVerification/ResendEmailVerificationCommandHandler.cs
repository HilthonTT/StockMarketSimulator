using Application.Abstractions.Caching;
using Application.Abstractions.Messaging;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Application.Abstractions.BackgroundJobs;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Repositories;
using Modules.Users.Domain.ValueObjects;
using SharedKernel;

namespace Modules.Users.Application.Authentication.ResendEmailVerification;

internal sealed class ResendEmailVerificationCommandHandler(
    IUserRepository userRepository,
    IUserJobScheduler userJobScheduler,
    IEmailVerificationLinkFactory emailVerificationLinkFactory,
    IEmailVerificationTokenRepository emailVerificationTokenRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICacheService cacheService) : ICommandHandler<ResendEmailVerificationCommand>
{
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromMinutes(1);

    public async Task<Result> Handle(ResendEmailVerificationCommand request, CancellationToken cancellationToken)
    {
        Result<Email> emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
        {
            return emailResult;
        }

        Option<User> optionUser = await userRepository.GetByEmailAsync(emailResult.Value, cancellationToken);
        // Unknown and already-verified addresses get the same answer as a sent email; otherwise anyone
        // could use this anonymous endpoint to test which addresses have an account.
        if (!optionUser.IsSome || optionUser.ValueOrThrow().EmailVerified)
        {
            return Result.Success();
        }

        User user = optionUser.ValueOrThrow();

        if (!await cacheService.TryClaimAsync($"users:{user.Id}:resend-verification", ResendCooldown, cancellationToken))
        {
            // Already sent a moment ago: don't let this endpoint flood someone's inbox.
            return Result.Success();
        }

        Guid emailVerificationTokenId = Guid.CreateVersion7();
        string verificationLink = emailVerificationLinkFactory.Create(emailVerificationTokenId);

        var emailVerificationToken = EmailVerificationToken.Create(emailVerificationTokenId, user.Id, dateTimeProvider);
        emailVerificationTokenRepository.Insert(emailVerificationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await userJobScheduler.ScheduleEmailVerificationAsync(
            user.Id,
            user.Email.Value,
            verificationLink,
            cancellationToken);

        return Result.Success();
    }
}
