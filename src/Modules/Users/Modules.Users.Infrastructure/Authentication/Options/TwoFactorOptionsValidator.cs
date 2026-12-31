using FluentValidation;
using Microsoft.Extensions.Hosting;

namespace Modules.Users.Infrastructure.Authentication.Options;

internal sealed class TwoFactorOptionsValidator : AbstractValidator<TwoFactorOptions>
{
    internal const string PublicDevelopmentKey = "development-only-two-factor-key-change-in-production";

    public TwoFactorOptionsValidator(IHostEnvironment environment)
    {
        RuleFor(x => x.EncryptionKey)
            .NotEmpty()
            .MinimumLength(32)
            .WithMessage("TwoFactor:EncryptionKey must be at least 32 random characters.");

        RuleFor(x => x.EncryptionKey)
            .NotEqual(PublicDevelopmentKey)
            .When(_ => environment.IsProduction())
            .WithMessage("TwoFactor:EncryptionKey is the public development value. Set a private key in production.");
    }
}
