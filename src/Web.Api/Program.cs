using Application;
using Asp.Versioning;
using Asp.Versioning.Builder;
using HealthChecks.UI.Client;
using Infrastructure;
using Infrastructure.Idempotence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Modules.Budgeting.Application;
using Modules.Budgeting.BackgroundJobs;
using Modules.Budgeting.Events;
using Modules.Budgeting.Infrastructure;
using Modules.Stocks.Application;
using Modules.Stocks.Infrastructure;
using Modules.Stocks.Infrastructure.Realtime;
using Modules.Users.Application;
using Modules.Users.BackgroundJobs;
using Modules.Users.Events;
using Modules.Users.Infrastructure;
using SharedKernel;
using StockMarketSimulator.ServiceDefaults;
using Web.Api;
using Web.Api.Endpoints;
using Web.Api.Extensions;

const int ApiVersion = 1;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.WebHost.UseSentry(options =>
{
    options.Dsn = builder.Configuration["Sentry:Dsn"];
    options.SendDefaultPii = false; // No emails, IPs, cookies or request bodies to a third party.
    options.SampleRate = 1.0f;

    // Tracing goes through OpenTelemetry; ServiceDefaults adds the matching Sentry OTLP exporter.
    if (!string.IsNullOrWhiteSpace(options.Dsn))
    {
        options.UseOtlp();
    }
});

builder.AddConnectionLimits();

builder.Services
    .AddSwaggerGenWithAuth()
    .AddPresentation(builder.Configuration);

builder.Services
    .AddInfrastructure(builder.Configuration);

builder.Services
    .AddUsersApplication()
    .AddUsersInfrastructure(builder.Configuration)
    .AddUsersEvents()
    .AddUsersBackgroundJobs();

builder.Services
    .AddStocksApplication()
    .AddStocksInfrastructure(builder.Configuration);

builder.Services
    .AddBudgetingApplication()
    .AddBudgetingInfrastructure(builder.Configuration)
    .AddBudgetingEvents()
    .AddBudgetingBackgroundJobs();

// Decorates CQRS handlers
builder.Services.AddApplication();

builder.Services.Decorate(typeof(IDomainEventHandler<>), typeof(IdempotentDomainEventHandler<>));

builder.Services.AddBackgroundJobs();
builder.Services.AddVersioning();

builder.Services.AddEndpoints(PresentationAssembly.Instance);

WebApplication app = builder.Build();

// Must be first so exceptions thrown by every later middleware are turned into ProblemDetails.
app.UseExceptionHandler();

// Before anything that reads the client IP (rate limiting, request logging): only trusted proxies are honoured.
app.UseForwardedHeaders();

app.UseSecurityHeaders();

ApiVersionSet apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(new ApiVersion(ApiVersion))
    .ReportApiVersions()
    .Build();

RouteGroupBuilder versionedGroup = app
    .MapGroup("api/v{version:apiVersion}")
    .WithApiVersionSet(apiVersionSet);

// Web.Api maps its own, more detailed /health endpoint below.
app.MapDefaultEndpoints(mapHealth: false);

app.MapEndpoints(versionedGroup);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerWithUi();
}

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    app.ApplyMigrations();
}

app.UseCors();

// Local development talks plain HTTP (http://localhost:5000) so no dev certificate is needed.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Outside Development the public answer is only "Healthy"/"Unhealthy": the details name every dependency.
app.MapHealthChecks("health", app.Environment.IsDevelopment()
    ? new HealthCheckOptions { ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse }
    : new HealthCheckOptions());

app.UseAuthentication();

app.UseAuthorization();

app.MapHub<StocksFeedHub>("/stocks-feed")
    .RequireAuthorization()
    .RequireRateLimiting(RateLimiterPolicyNames.GlobalLimiter);

// Add the user context enrichment middleware after authentication
app.UseUserContextEnrichment();

app.UseRequestContextLogging();

app.UseStatusCodePages();

app.UseRateLimiter();

app.UseResponseCompression();

await app.RunAsync();

// REMARK: Required for functional and integration tests to work.
public partial class Program;
