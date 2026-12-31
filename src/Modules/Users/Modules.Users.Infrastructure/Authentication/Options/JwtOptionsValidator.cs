using FluentValidation;
using Microsoft.Extensions.Hosting;

namespace Modules.Users.Infrastructure.Authentication.Options;

internal sealed class JwtOptionsValidator : AbstractValidator<JwtOptions>
{
    internal const string PublicDevelopmentSecret = "super-duper-secret-value-that-should-be-in-user-secrets";

    public JwtOptionsValidator(IHostEnvironment environment)
    {
        RuleFor(x => x.Secret)
            .NotEmpty()
            .MinimumLength(32)
            .WithMessage("JWT secret must be at least 32 characters long for HS256 security.");

        // The secret in appsettings.Development.json is public (it's in the repository): anyone could sign tokens with it.
        RuleFor(x => x.Secret)
            .NotEqual(PublicDevelopmentSecret)
            .When(_ => environment.IsProduction())
            .WithMessage("Jwt:Secret is the public development value. Set a private secret in production.");

        RuleFor(x => x.ExpirationInMinutes)
            .GreaterThan(0)
            .WithMessage("Token expiration must be greater than zero.");

        RuleFor(x => x.Issuer).NotEmpty();

        RuleFor(x => x.Audience).NotEmpty();
    }
}
