using Microsoft.EntityFrameworkCore;
using Modules.Budgeting.Application.Abstractions.Data;
using Modules.Budgeting.Domain.DomainEvents;
using Modules.Budgeting.Domain.Entities;
using Modules.Budgeting.Domain.Progress;
using SharedKernel;

namespace Modules.Budgeting.Application.Progress;

/// <summary>
/// Grants the XP a trade earned. Runs from the outbox after the trade commits, so it can't slow down or
/// fail a trade, and is safe to repeat.
/// </summary>
internal sealed class ProgressEvaluator(IDbContext dbContext, ProgressStore store, IDateTimeProvider dateTimeProvider)
{
    public async Task EvaluateAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        Transaction? trade = await dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == transactionId, cancellationToken);

        if (trade is null)
        {
            // The account was reset in the meantime.
            return;
        }

        // The day of the trade, not of this run: the outbox may get here after midnight.
        var day = DateOnly.FromDateTime(trade.CreatedOnUtc);
        DateTime now = dateTimeProvider.UtcNow;

        List<EarnedReward> earned = await store.GetRewardsAsync(trade.UserId, cancellationToken);
        TradingDay tradingDay = await store.GetDayAsync(trade.UserId, day, cancellationToken);

        List<EarnedReward> granted =
        [
            new(day, DailyChallenges.ActiveDayCode, DailyChallenges.ActiveDayXp, now),
            .. DailyChallenges.For(day)
                .Where(c => c.Progress(tradingDay) >= c.Target)
                .Select(c => new EarnedReward(day, c.Code, c.Xp, now)),
        ];

        int streak = TradingStreak.Count(
            earned.Where(r => r.Code == DailyChallenges.ActiveDayCode).Select(r => r.Day).Append(day),
            day);

        TradingSnapshot snapshot = await store.GetSnapshotAsync(trade.UserId, streak, cancellationToken);

        granted.AddRange(Achievements.All
            .Where(a => a.IsEarnedBy(snapshot))
            .Select(a => new EarnedReward(ProgressReward.OnceEver, a.Code, a.Xp, now)));

        await store.GrantAsync(trade.UserId, granted, cancellationToken);
    }
}

internal sealed class GrantProgressWhenBoughtDomainEventHandler(ProgressEvaluator evaluator)
    : IDomainEventHandler<TransactionBoughtDomainEvent>
{
    public Task Handle(TransactionBoughtDomainEvent notification, CancellationToken cancellationToken) =>
        evaluator.EvaluateAsync(notification.TransactionId, cancellationToken);
}

internal sealed class GrantProgressWhenSoldDomainEventHandler(ProgressEvaluator evaluator)
    : IDomainEventHandler<TransactionSoldDomainEvent>
{
    public Task Handle(TransactionSoldDomainEvent notification, CancellationToken cancellationToken) =>
        evaluator.EvaluateAsync(notification.TransactionId, cancellationToken);
}
