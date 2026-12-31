namespace Modules.Budgeting.Domain.Progress;

/// <summary>
/// Turns total XP into a level. Reaching level 2 takes 100 XP and each level after that 50 XP more than
/// the one before (100, 150, 200, ...).
/// </summary>
/// <param name="XpIntoLevel">XP earned since the current level started.</param>
/// <param name="XpForNextLevel">XP the current level takes in total.</param>
public sealed record TraderLevel(int Level, int XpIntoLevel, int XpForNextLevel)
{
    private const int FirstStep = 100;
    private const int StepIncrease = 50;

    public static TraderLevel FromXp(int xp)
    {
        int level = 1;
        int step = FirstStep;
        int remaining = Math.Max(xp, 0);

        while (remaining >= step)
        {
            remaining -= step;
            step += StepIncrease;
            level++;
        }

        return new TraderLevel(level, remaining, step);
    }
}

public static class TradingStreak
{
    /// <summary>
    /// Consecutive active days ending today, or yesterday when today has no trade yet: the streak is still
    /// alive until the day is over.
    /// </summary>
    public static int Count(IEnumerable<DateOnly> activeDays, DateOnly today)
    {
        HashSet<DateOnly> days = [.. activeDays];
        DateOnly day = days.Contains(today) ? today : today.AddDays(-1);
        int streak = 0;

        while (days.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }

        return streak;
    }
}
