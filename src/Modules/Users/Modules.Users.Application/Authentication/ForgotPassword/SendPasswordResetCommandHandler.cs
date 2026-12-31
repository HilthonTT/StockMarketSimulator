using Application.Abstractions.Messaging;
using Application.Abstractions.Notifications;
using Contracts.Emails;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Repositories;
using Modules.Users.Domain.ValueObjects;
using SharedKernel;

namespace Modules.Users.Application.Authentication.ForgotPassword;

internal sealed class SendPasswordResetCommandHandler(
    IUserRepository userRepository,
    IPasswordResetTokenRepository passwordResetTokenRepository,
    ITokenProvider tokenProvider,
    IPasswordResetLinkFactory linkFactory,
    INotificationService notificationService,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<SendPasswordResetCommand>
{
    public async Task<Result> Handle(SendPasswordResetCommand request, CancellationToken cancellationToken)
    {
        Result<Email> emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
        {
            return emailResult;
        }

        Option<User> optionUser = await userRepository.GetByEmailAsync(emailResult.Value, cancellationToken);
        if (!optionUser.IsSome || !optionUser.ValueOrThrow().EmailVerified)
        {
            return Result.Success();
        }

        User user = optionUser.ValueOrThrow();

        // Only the newest link works.
        await passwordResetTokenRepository.DeleteByUserIdAsync(user.Id, cancellationToken);

        string token = tokenProvider.GenerateRefreshToken();

        passwordResetTokenRepository.Insert(
            PasswordResetToken.Create(user.Id, tokenProvider.HashRefreshToken(token), dateTimeProvider.UtcNow));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await notificationService.SendPasswordResetAsync(
            new PasswordResetEmail(user.Email.Value, linkFactory.Create(token), PasswordResetToken.Lifetime),
            cancellationToken);

        return Result.Success();
    }
}
