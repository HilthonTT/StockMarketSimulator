using Application.Abstractions.Messaging;
using Modules.Stocks.Application.Shorten.Create;
using Modules.Users.Domain.Enums;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Features;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Shorten;

internal sealed class Create : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("shorten", async (
            ISender sender,
            string url,
            CancellationToken cancellationToken) =>
        {
            return await Result.Success(new CreateShortenUrlCommand(url))
                .Bind(command => sender.Send(command, cancellationToken))
                .Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Shorten)
        // Anonymous callers could use our domain to disguise phishing links.
        .HasPermission(Permission.Read, Permission.Write)
        .RequireFeature(FeatureFlags.UseV1ShortenApi)
        .RequireRateLimiting(RateLimiterPolicyNames.GlobalLimiter);
    }
}
