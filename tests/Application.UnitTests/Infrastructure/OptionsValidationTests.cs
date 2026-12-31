using FluentValidation;
using Infrastructure.Database.Options;
using Microsoft.Extensions.Hosting;
using Modules.Users.Infrastructure.Authentication.Options;
using NSubstitute;

namespace Application.UnitTests.Infrastructure;

public sealed class OptionsValidationTests
{
    [Fact]
    public void Database_Should_AllowSensitiveDataLoggingToBeOff()
    {
        var options = new DatabaseOptions { MaxRetryCount = 3, CommandTimeout = 30 };

        Assert.True(new DatabaseOptionsValidator().Validate(options).IsValid);
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public void Jwt_Should_RejectThePublicDevelopmentSecret_InProduction(string environmentName, bool valid)
    {
        IHostEnvironment environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        var options = new JwtOptions
        {
            Secret = JwtOptionsValidator.PublicDevelopmentSecret,
            ExpirationInMinutes = 15,
            Issuer = "issuer",
            Audience = "audience",
        };

        Assert.Equal(valid, new JwtOptionsValidator(environment).Validate(options).IsValid);
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public void TwoFactor_Should_RejectThePublicDevelopmentKey_InProduction(string environmentName, bool valid)
    {
        IHostEnvironment environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        var options = new TwoFactorOptions { EncryptionKey = TwoFactorOptionsValidator.PublicDevelopmentKey };

        Assert.Equal(valid, new TwoFactorOptionsValidator(environment).Validate(options).IsValid);
    }
}
