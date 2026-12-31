namespace Modules.Budgeting.Domain.Progress;

/// <summary>What one trading day looked like. Input for the daily challenges.</summary>
public sealed record TradingDay(
    int Trades,
    int DistinctAssets,
    int CryptoTrades,
    int ProfitableSales,
    int OrdersFilled,
    decimal AmountBought);

/// <summary>The account as a whole. Input for the achievements.</summary>
public sealed record TradingSnapshot(
    int Trades,
    int CryptoTrades,
    int Sales,
    int ProfitableSales,
    decimal RealizedProfit,
    decimal BestSale,
    int OrdersFilled,
    int OpenPositions,
    decimal AccountValue,
    int StreakDays);
