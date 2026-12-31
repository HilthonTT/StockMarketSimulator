using System.Data;
using Application.Abstractions.Data;
using Dapper;
using Modules.Budgeting.Domain.Entities;
using Modules.Budgeting.Domain.Progress;
using Modules.Stocks.Api.Api;

namespace Modules.Budgeting.Application.Progress;

public sealed record EarnedReward(DateOnly Day, string Code, int Xp, DateTime EarnedOnUtc);

/// <summary>Reads what the progress rules need and records the rewards they grant.</summary>
internal sealed class ProgressStore(IDbConnectionFactory dbConnectionFactory, IStocksApi stocksApi)
{
    public async Task<List<EarnedReward>> GetRewardsAsync(Guid userId, CancellationToken cancellationToken)
    {
        using IDbConnection connection = await dbConnectionFactory.GetOpenConnectionAsync(cancellationToken);

        IEnumerable<RewardRow> rows = await connection.QueryAsync<RewardRow>(new CommandDefinition(
            """
            SELECT day::text AS Day, code AS Code, xp AS Xp, earned_on_utc AS EarnedOnUtc
            FROM budgeting.progress_rewards
            WHERE user_id = @UserId;
            """,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        return [.. rows.Select(r => new EarnedReward(
            // PostgreSQL renders DateOnly.MinValue (the "once ever" marker) as -infinity.
            r.Day == "-infinity" ? ProgressReward.OnceEver : DateOnly.Parse(r.Day, System.Globalization.CultureInfo.InvariantCulture),
            r.Code,
            r.Xp,
            DateTime.SpecifyKind(r.EarnedOnUtc, DateTimeKind.Utc)))];
    }

    public async Task<TradingDay> GetDayAsync(Guid userId, DateOnly day, CancellationToken cancellationToken)
    {
        using IDbConnection connection = await dbConnectionFactory.GetOpenConnectionAsync(cancellationToken);

        DateTime from = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        DayRow row = await connection.QuerySingleAsync<DayRow>(new CommandDefinition(
            """
            SELECT COUNT(*)::int AS Trades,
                   COUNT(DISTINCT ticker)::int AS DistinctAssets,
                   (COUNT(*) FILTER (WHERE ticker LIKE '%-USD'))::int AS CryptoTrades,
                   (COUNT(*) FILTER (WHERE realized_profit > 0))::int AS ProfitableSales,
                   COALESCE(SUM(money_amount * quantity) FILTER (WHERE type = @Expense), 0) AS AmountBought,
                   (SELECT COUNT(*)::int FROM budgeting.orders
                    WHERE user_id = @UserId AND filled_on_utc >= @From AND filled_on_utc < @To) AS OrdersFilled
            FROM budgeting.transactions
            WHERE user_id = @UserId AND created_on_utc >= @From AND created_on_utc < @To;
            """,
            new { UserId = userId, From = from, To = from.AddDays(1), Expense = Domain.Enums.TransactionType.Expense.Id },
            cancellationToken: cancellationToken));

        return new TradingDay(
            row.Trades, row.DistinctAssets, row.CryptoTrades, row.ProfitableSales, row.OrdersFilled, row.AmountBought);
    }

    public async Task<TradingSnapshot> GetSnapshotAsync(Guid userId, int streakDays, CancellationToken cancellationToken)
    {
        using IDbConnection connection = await dbConnectionFactory.GetOpenConnectionAsync(cancellationToken);

        SnapshotRow row = await connection.QuerySingleAsync<SnapshotRow>(new CommandDefinition(
            """
            SELECT COUNT(*)::int AS Trades,
                   (COUNT(*) FILTER (WHERE ticker LIKE '%-USD'))::int AS CryptoTrades,
                   -- Sales made before profits were recorded have no result, so they don't count as losses.
                   COUNT(realized_profit)::int AS Sales,
                   (COUNT(*) FILTER (WHERE realized_profit > 0))::int AS ProfitableSales,
                   COALESCE(SUM(realized_profit), 0) AS RealizedProfit,
                   COALESCE(MAX(realized_profit), 0) AS BestSale,
                   (SELECT COUNT(*)::int FROM budgeting.orders
                    WHERE user_id = @UserId AND filled_on_utc IS NOT NULL) AS OrdersFilled,
                   COALESCE((SELECT money_amount FROM budgeting.budgets WHERE user_id = @UserId LIMIT 1), 0) AS Cash
            FROM budgeting.transactions
            WHERE user_id = @UserId;
            """,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        List<(string Ticker, int Quantity)> positions = [.. await connection.QueryAsync<(string, int)>(new CommandDefinition(
            "SELECT ticker, quantity FROM budgeting.positions WHERE user_id = @UserId AND quantity > 0;",
            new { UserId = userId },
            cancellationToken: cancellationToken))];

        IReadOnlyDictionary<string, decimal> prices =
            await stocksApi.GetPricesAsync([.. positions.Select(p => p.Ticker)], cancellationToken);

        decimal holdings = positions.Sum(p => p.Quantity * prices.GetValueOrDefault(p.Ticker));

        return new TradingSnapshot(
            row.Trades,
            row.CryptoTrades,
            row.Sales,
            row.ProfitableSales,
            row.RealizedProfit,
            Math.Max(row.BestSale, 0),
            row.OrdersFilled,
            positions.Count,
            Math.Round(row.Cash + holdings, 2),
            streakDays);
    }

    /// <summary>Records rewards; ones the trader already has are ignored.</summary>
    public async Task GrantAsync(
        Guid userId,
        IReadOnlyCollection<EarnedReward> rewards,
        CancellationToken cancellationToken)
    {
        if (rewards.Count == 0)
        {
            return;
        }

        using IDbConnection connection = await dbConnectionFactory.GetOpenConnectionAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO budgeting.progress_rewards (user_id, day, code, xp, earned_on_utc)
            VALUES (@UserId, @Day::date, @Code, @Xp, @EarnedOnUtc)
            ON CONFLICT (user_id, day, code) DO NOTHING;
            """,
            rewards.Select(r => new
            {
                UserId = userId,
                Day = r.Day == ProgressReward.OnceEver
                    ? "-infinity"
                    : r.Day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                r.Code,
                r.Xp,
                r.EarnedOnUtc,
            }),
            cancellationToken: cancellationToken));
    }

    private sealed class RewardRow
    {
        public string Day { get; init; } = null!;
        public string Code { get; init; } = null!;
        public int Xp { get; init; }
        public DateTime EarnedOnUtc { get; init; }
    }

    private sealed class DayRow
    {
        public int Trades { get; init; }
        public int DistinctAssets { get; init; }
        public int CryptoTrades { get; init; }
        public int ProfitableSales { get; init; }
        public int OrdersFilled { get; init; }
        public decimal AmountBought { get; init; }
    }

    private sealed class SnapshotRow
    {
        public int Trades { get; init; }
        public int CryptoTrades { get; init; }
        public int Sales { get; init; }
        public int ProfitableSales { get; init; }
        public decimal RealizedProfit { get; init; }
        public decimal BestSale { get; init; }
        public int OrdersFilled { get; init; }
        public decimal Cash { get; init; }
    }
}
