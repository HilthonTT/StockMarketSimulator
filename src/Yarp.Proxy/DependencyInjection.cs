using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using StockMarketSimulator.ServiceDefaults;

namespace Yarp.Proxy;

public static class DependencyInjection
{
    public static IServiceCollection ConfigureRateLimiter(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // How much one address may have in progress at once, WebSockets included: slow requests are cheap to
            // open, so a request rate alone doesn't bound them.
            int concurrentPerClient = configuration.GetValue("Connections:MaxPerClient", 100);

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetConcurrencyLimiter(
                    httpContext.Connection.RemoteIpAddress.ToRateLimitKey(),
                    _ => new ConcurrencyLimiterOptions { PermitLimit = concurrentPerClient }));

            // One bucket per client IP. A single shared bucket would let one client lock everyone else out.
            options.AddPolicy("token-bucket", httpContext => RateLimitPartition.GetTokenBucketLimiter(
                httpContext.Connection.RemoteIpAddress.ToRateLimitKey(),
                _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 100,   // Maximum tokens (burst capacity)
                    TokensPerPeriod = 50, // Refill rate (tokens per period)
                    ReplenishmentPeriod = TimeSpan.FromSeconds(1),
                }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    await context.HttpContext.Response.WriteAsync(
                        $"Too many requests. Please try again after {retryAfter.TotalSeconds} second(s).",
                        cancellationToken);
                }
                else
                {
                    await context.HttpContext.Response.WriteAsync(
                       "Too many requests. Please try again later.",
                       cancellationToken);
                }
            };
        });

        return services;
    }
}
