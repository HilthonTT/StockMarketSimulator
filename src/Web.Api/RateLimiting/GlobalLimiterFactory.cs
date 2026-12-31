using StockMarketSimulator.ServiceDefaults;
using System.Threading.RateLimiting;
using Infrastructure.Authentication;
using Web.Api.Endpoints;
using RedisRateLimiting;
using StackExchange.Redis;

namespace Web.Api.RateLimiting;

/// <summary>
/// Builds the limiter behind <c>GlobalLimiter</c>: a Redis token bucket shared by every instance, with an
/// in-process token bucket of the same shape as the fallback.
/// </summary>
internal static class GlobalLimiterFactory
{
    public const int TokenLimit = 100;          // Maximum tokens (burst capacity)
    public const int TokensPerPeriod = 50;      // Refill rate (tokens per period)
    public static readonly TimeSpan ReplenishmentPeriod = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The rate-limit partition for a request: the authenticated user, else the client IP. Without this every
    /// caller would share one bucket, so a single client could exhaust the limit for everyone.
    /// </summary>
    /// <remarks>
    /// Behind a trusted proxy (see ForwardedHeaders in DependencyInjection) the IP is the forwarded client IP.
    /// </remarks>
    public static string GetPartitionKey(HttpContext httpContext)
    {
        if (httpContext.User.TryGetUserId(out Guid userId))
        {
            return $"{RateLimiterPolicyNames.GlobalLimiter}:user:{userId}";
        }

        string ip = httpContext.Connection.RemoteIpAddress.ToRateLimitKey();

        return $"{RateLimiterPolicyNames.GlobalLimiter}:ip:{ip}";
    }

    public static RateLimiter Create(string partitionKey, IConnectionMultiplexer? connectionMultiplexer, ILogger logger) =>
        Create(partitionKey, TokenLimit, TokensPerPeriod, ReplenishmentPeriod, connectionMultiplexer, logger);

    /// <summary>Always the client IP: signing in as many users must not multiply an attacker's budget.</summary>
    public static string GetIpPartitionKey(string policyName, HttpContext httpContext) =>
        $"{policyName}:ip:{httpContext.Connection.RemoteIpAddress.ToRateLimitKey()}";

    public static RateLimiter Create(
        string partitionKey,
        int tokenLimit,
        int tokensPerPeriod,
        TimeSpan replenishmentPeriod,
        IConnectionMultiplexer? connectionMultiplexer,
        ILogger logger)
    {
        RateLimiter localLimiter = CreateLocal(tokenLimit, tokensPerPeriod, replenishmentPeriod);

        if (connectionMultiplexer is null)
        {
            // Postgres-cache fallback mode: Redis was never reachable, so limit per instance.
            return localLimiter;
        }

        var redisLimiter = new RedisTokenBucketRateLimiter<string>(
            partitionKey,
            new RedisTokenBucketRateLimiterOptions
            {
                ConnectionMultiplexerFactory = () => connectionMultiplexer,
                TokenLimit = tokenLimit,
                TokensPerPeriod = tokensPerPeriod,
                ReplenishmentPeriod = replenishmentPeriod,
            });

        return new RedisFallbackRateLimiter(redisLimiter, localLimiter, logger);
    }

    internal static TokenBucketRateLimiter CreateLocal() =>
        CreateLocal(TokenLimit, TokensPerPeriod, ReplenishmentPeriod);

    internal static TokenBucketRateLimiter CreateLocal(int tokenLimit, int tokensPerPeriod, TimeSpan replenishmentPeriod) =>
        new(new TokenBucketRateLimiterOptions
        {
            TokenLimit = tokenLimit,
            TokensPerPeriod = tokensPerPeriod,
            ReplenishmentPeriod = replenishmentPeriod,
            QueueLimit = 0,
            AutoReplenishment = true,
        });
}
