namespace Modules.Budgeting.Domain.Progress;

public sealed record Achievement(
    string Code,
    string Title,
    string Description,
    int Target,
    int Xp,
    Func<TradingSnapshot, decimal> Progress)
{
    public bool IsEarnedBy(TradingSnapshot snapshot) => Progress(snapshot) >= Target;
}

/// <summary>One-time goals. Once unlocked they stay unlocked, even after an account reset.</summary>
public static class Achievements
{
    public static readonly IReadOnlyList<Achievement> All =
    [
        new("first-trade", "Opening bell", "Make your first trade", 1, 25, s => s.Trades),
        new("ten-trades", "Regular", "Make 10 trades", 10, 50, s => s.Trades),
        new("hundred-trades", "Market maker", "Make 100 trades", 100, 250, s => s.Trades),
        new("first-profit", "In the green", "Close a sale at a profit", 1, 50, s => s.ProfitableSales),
        new("ten-profits", "Sharp eye", "Close 10 profitable sales", 10, 150, s => s.ProfitableSales),
        new("big-win", "Big win", "Earn $100 on a single sale", 100, 150, s => s.BestSale),
        new("order-filled", "Patient hands", "Have a limit or stop order fill", 1, 50, s => s.OrdersFilled),
        new("crypto-trade", "Night shift", "Trade a crypto asset", 1, 25, s => s.CryptoTrades),
        new("diversified", "Diversified", "Hold 5 positions at once", 5, 75, s => s.OpenPositions),
        new("value-5500", "Up 10%", "Reach an account value of $5,500", 5500, 100, s => s.AccountValue),
        new("value-7500", "Up 50%", "Reach an account value of $7,500", 7500, 300, s => s.AccountValue),
        new("value-10000", "Doubled", "Reach an account value of $10,000", 10000, 750, s => s.AccountValue),
        new("streak-3", "On a roll", "Trade 3 days in a row", 3, 75, s => s.StreakDays),
        new("streak-7", "Full week", "Trade 7 days in a row", 7, 200, s => s.StreakDays),
    ];
}
