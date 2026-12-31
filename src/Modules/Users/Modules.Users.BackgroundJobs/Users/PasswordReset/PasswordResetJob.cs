using Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;
using Modules.Users.Application.Authentication.ForgotPassword;
using Quartz;
using SharedKernel;

namespace Modules.Users.BackgroundJobs.Users.PasswordReset;

public sealed class PasswordResetJob(ISender sender, ILogger<PasswordResetJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        string email = context.MergedJobDataMap.GetString("email") ?? string.Empty;

        Result result = await sender.Send(new SendPasswordResetCommand(email), cancellationToken);

        if (result.IsFailure)
        {
            logger.LogWarning("Sending a password reset email failed: {Error}", result.Error.Code);
        }
    }
}
