using System.Text;
using EntityFramework.Exceptions.PostgreSQL;
using FluentValidation;
using Infrastructure;
using Infrastructure.Database.Interceptors;
using Infrastructure.Database.Options;
using Infrastructure.Outbox;
using Infrastructure.Validation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Modules.Users.Api.Api;
using Modules.Users.Application.Abstractions.Authentication;
using Modules.Users.Application.Abstractions.Data;
using Modules.Users.Application.Abstractions.Options;
using Modules.Users.Domain.Repositories;
using Modules.Users.Infrastructure.Api;
using Modules.Users.Infrastructure.Authentication;
using Modules.Users.Infrastructure.Authentication.Options;
using Modules.Users.Infrastructure.Authorization;
using Modules.Users.Infrastructure.Database;
using Modules.Users.Infrastructure.Repositories;
using SharedKernel;

namespace Modules.Users.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddUsersInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(UsersInfrastructureAssembly.Instance, includeInternalTypes: true);

        services.AddOptions<UsersOptions>().BindConfiguration(UsersOptions.SettingsKey);

        services
            .AddDatabase(configuration)
            .AddAuthenticationInternal()
            .AddAuthorizationInternal()
            .AddApi();

        return services;
    }

    private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<InsertOutboxMessagesInterceptor>();
        services.TryAddSingleton<UpdateAuditableInterceptor>();
        services.TryAddSingleton<SoftDeleteInterceptor>();

        string? connectionString = configuration.GetConnectionString(ConfigurationNames.Database);
        Ensure.NotNullOrEmpty(connectionString, nameof(connectionString));

        services.AddDbContext<UsersDbContext>(
           (sp, options) =>
           {
               var databaseOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;

               options.UseNpgsql(connectionString, npgsqlOptions =>
               {
                   npgsqlOptions.MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Users);

                   npgsqlOptions.CommandTimeout(databaseOptions.CommandTimeout);
               });

               options.EnableDetailedErrors(databaseOptions.EnableDetailedErrors);
               options.EnableSensitiveDataLogging(databaseOptions.EnableSensitiveDataLogging);

               options.UseSnakeCaseNamingConvention();
               options.UseExceptionProcessor();

               options.AddInterceptors(
                    sp.GetRequiredService<InsertOutboxMessagesInterceptor>(),
                    sp.GetRequiredService<UpdateAuditableInterceptor>(),
                    sp.GetRequiredService<SoftDeleteInterceptor>());
           });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UsersDbContext>());

        // Monitored by the outbox health check and re-drivable through OutboxAdministration.
        services.AddOutboxSchema(Schemas.Users);

        services.AddScoped<IUserRepository, UserRepository>();

        services.AddScoped<IEmailVerificationTokenRepository, EmailVerificationTokenRepository>();

        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

        services.AddScoped<ITwoFactorRepository, TwoFactorRepository>();

        services.AddScoped<IFollowerRepository, FollowerRepository>();

        return services;
    }

    private static IServiceCollection AddAuthenticationInternal(this IServiceCollection services)
    {
        services.AddOptionsWithFluentValidation<JwtOptions>(JwtOptions.SettingsKey);
        services.AddOptionsWithFluentValidation<AppOptions>(AppOptions.SettingsKey);
        services.AddOptionsWithFluentValidation<TwoFactorOptions>(TwoFactorOptions.SettingsKey);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Configure the bearer handler from validated options lazily, instead of building a
        // second service provider during registration.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((o, jwtOptionsAccessor) =>
            {
                JwtOptions jwtOptions = jwtOptionsAccessor.Value;

                o.RequireHttpsMetadata = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    ClockSkew = TimeSpan.Zero
                };

                // Browsers cannot set an Authorization header on WebSocket/SSE connections, so the
                // SignalR client sends the JWT as the access_token query parameter.
                o.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        string? accessToken = context.Request.Query["access_token"];

                        if (!string.IsNullOrEmpty(accessToken) &&
                            context.HttpContext.Request.Path.StartsWithSegments("/stocks-feed"))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenProvider, TokenProvider>();

        services.AddSingleton<ITwoFactorAuthenticator, TwoFactorAuthenticator>();

        services.AddSingleton<IPasswordResetLinkFactory, PasswordResetLinkFactory>();
        services.AddScoped<IEmailVerificationLinkFactory, EmailVerificationLinkFactory>();

        return services;
    }

    private static IServiceCollection AddAuthorizationInternal(this IServiceCollection services)
    {
        services.AddAuthorization();

        services.AddScoped<PermissionProvider>();

        services.AddTransient<IClaimsTransformation, CustomClaimsTransformation>();

        services.AddTransient<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddTransient<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();

        return services;
    }

    private static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddScoped<IUsersApi, UsersApi>();

        return services;
    }
}
