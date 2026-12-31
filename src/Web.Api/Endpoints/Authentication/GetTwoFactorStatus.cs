using Application.Abstractions.Messaging;
using Modules.Users.Application.Authentication.TwoFactor.GetTwoFactorStatus;
using Modules.Users.Contracts.Users;
using Modules.Users.Domain.Enums;
using SharedKernel;
using Web.Api.Extensions;
using Web.Api.Features;
using Web.Api.Infrastructure;

namespace Web.Api.Endpoints.Authentication;

internal sealed class GetTwoFactorStatus : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("authentication/{userId:guid}/two-factor", async (
            Guid userId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<TwoFactorStatusResponse> result = await sender.Send(new GetTwoFactorStatusQuery(userId), cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags(Tags.Authentication)
        .HasPermission(Permission.Read, Permission.Write)
        .RequireFeature(FeatureFlags.UseV1UsersApi)
        .RequireRateLimiting(RateLimiterPolicyNames.GlobalLimiter);
    }
}
