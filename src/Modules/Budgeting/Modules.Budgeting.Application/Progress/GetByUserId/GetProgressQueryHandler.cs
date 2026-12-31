using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using Modules.Budgeting.Contracts.Progress;
using Modules.Budgeting.Domain.Entities;
using Modules.Budgeting.Domain.Errors;
using Modules.Budgeting.Domain.Progress;
using SharedKernel;

namespace Modules.Budgeting.Application.Progress.GetByUserId;

internal sealed class GetProgressQueryHandler(
    ProgressStore store,
    IUserContext userContext,
    IDateTimeProvider dateTimeProvider) : IQueryHandler<GetProgressQuery, ProgressResponse>
{
    public async Task<Result<ProgressResponse>> Handle(GetProgressQuery request, CancellationToken cancellationToken)
    {
        if (request.UserId != userContext.UserId)
        {
            return Result.Failure<ProgressResponse>(UserErrors.Unauthorized);
        }

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow);

        List<EarnedReward> rewards = await store.GetRewardsAsync(request.UserId, cancellationToken);
        List<DateOnly> activeDays = [.. rewards.Where(r => r.Code == DailyChallenges.ActiveDayCode).Select(r => r.Day)];
        int streak = TradingStreak.Count(activeDays, today);

        TradingDay tradingDay = await store.GetDayAsync(request.UserId, today, cancellationToken);
        TradingSnapshot snapshot = await store.GetSnapshotAsync(request.UserId, streak, cancellationToken);

        int xp = rewards.Sum(r => r.Xp);
        var level = TraderLevel.FromXp(xp);

        HashSet<string> completedToday = [.. rewards.Where(r => r.Day == today).Select(r => r.Code)];
        Dictionary<string, DateTime> unlocked = rewards
            .Where(r => r.Day == ProgressReward.OnceEver)
            .ToDictionary(r => r.Code, r => r.EarnedOnUtc);

        return new ProgressResponse(
            xp,
            level.Level,
            level.XpIntoLevel,
            level.XpForNextLevel,
            streak,
            activeDays.Contains(today),
            today.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            [.. DailyChallenges.For(today).Select(c =>
            {
                bool completed = completedToday.Contains(c.Code);

                return new ChallengeResponse(
                    c.Code,
                    c.Title,
                    c.Description,
                    completed ? c.Target : Math.Min(c.Progress(tradingDay), c.Target),
                    c.Target,
                    c.Xp,
                    completed);
            })],
            [.. Achievements.All.Select(a =>
            {
                DateTime? unlockedOn = unlocked.TryGetValue(a.Code, out DateTime on) ? on : null;

                return new AchievementResponse(
                    a.Code,
                    a.Title,
                    a.Description,
                    unlockedOn is null ? Math.Clamp(a.Progress(snapshot), 0, a.Target) : a.Target,
                    a.Target,
                    a.Xp,
                    unlockedOn);
            })],
            new TradingStatsResponse(
                snapshot.Trades,
                snapshot.Sales,
                snapshot.ProfitableSales,
                snapshot.Sales == 0 ? null : Math.Round((decimal)snapshot.ProfitableSales / snapshot.Sales, 4),
                snapshot.RealizedProfit,
                snapshot.BestSale));
    }
}
