namespace Web.Api.Endpoints;

internal static class RateLimiterPolicyNames
{
    public const string GlobalLimiter = nameof(GlobalLimiter);

    /// <summary>Tight per-IP limit for endpoints an attacker would brute-force or flood.</summary>
    public const string Authentication = nameof(Authentication);
}
