namespace Modules.Budgeting.Domain.Progress;

/// <param name="Progress">How far the day got; the challenge is complete at <paramref name="Target"/>.</param>
public sealed record DailyChallenge(
    string Code,
    string Title,
    string Description,
    int Target,
    int Xp,
    Func<TradingDay, int> Progress);

/// <summary>
/// Three challenges a day, the same for every trader. They reward trying different things rather than
/// trading a lot, and pay XP, never cash, so the leaderboard stays a measure of trading results.
/// </summary>
public static class DailyChallenges
{
    public const int PerDay = 3;

    /// <summary>Marks a day with at least one trade; consecutive marks make the streak.</summary>
    public const string ActiveDayCode = "active-day";

    public const int ActiveDayXp = 10;

    public static readonly IReadOnlyList<DailyChallenge> Pool =
    [
        new("three-trades", "Warm up", "Make 3 trades", 3, 30, day => day.Trades),
        new("take-profit", "Take profit", "Close a sale above your average cost", 1, 50, day => day.ProfitableSales),
        new("three-assets", "Spread out", "Trade 3 different assets", 3, 40, day => day.DistinctAssets),
        new("crypto-trade", "Off the exchange", "Trade any crypto asset", 1, 25, day => day.CryptoTrades),
        new("order-filled", "Set and forget", "Have a limit or stop order fill", 1, 50, day => day.OrdersFilled),
        new("buy-1000", "Put it to work", "Buy $1,000 worth of assets", 1000, 35, day => (int)Math.Min(day.AmountBought, int.MaxValue)),
        new("two-winners", "Double up", "Close 2 profitable sales", 2, 70, day => day.ProfitableSales),
    ];

    /// <summary>The day's challenges: a window that slides through the pool, so consecutive days differ.</summary>
    public static IReadOnlyList<DailyChallenge> For(DateOnly day)
    {
        int start = day.DayNumber * PerDay % Pool.Count;

        return [.. Enumerable.Range(0, PerDay).Select(offset => Pool[(start + offset) % Pool.Count])];
    }
}
