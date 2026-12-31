namespace Modules.Budgeting.Contracts.Progress;

public sealed record ProgressResponse(
    int Xp,
    int Level,
    int XpIntoLevel,
    int XpForNextLevel,
    int StreakDays,
    bool TradedToday,
    DateTime ChallengesResetOnUtc,
    IReadOnlyList<ChallengeResponse> Challenges,
    IReadOnlyList<AchievementResponse> Achievements,
    TradingStatsResponse Stats);

public sealed record ChallengeResponse(
    string Code, string Title, string Description, int Current, int Target, int Xp, bool Completed);

public sealed record AchievementResponse(
    string Code, string Title, string Description, decimal Current, int Target, int Xp, DateTime? UnlockedOnUtc);

/// <param name="WinRate">Share of sales closed at a profit (0..1); null before the first sale.</param>
public sealed record TradingStatsResponse(
    int Trades, int Sales, int ProfitableSales, decimal? WinRate, decimal RealizedProfit, decimal BestSale);
