using Modules.Budgeting.Domain.Progress;

namespace Domain.UnitTests.Budgeting;

public sealed class ProgressTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    [Theory]
    [InlineData(0, 1, 0, 100)]
    [InlineData(99, 1, 99, 100)]
    [InlineData(100, 2, 0, 150)]
    [InlineData(260, 3, 10, 200)]
    public void Level_Should_FollowTheXpCurve(int xp, int level, int into, int next)
    {
        Assert.Equal(new TraderLevel(level, into, next), TraderLevel.FromXp(xp));
    }

    [Fact]
    public void Streak_Should_SurviveUntilTheDayIsOver()
    {
        DateOnly[] days = [Today.AddDays(-1), Today.AddDays(-2), Today.AddDays(-4)];

        Assert.Equal(2, TradingStreak.Count(days, Today));
        Assert.Equal(3, TradingStreak.Count([.. days, Today], Today));
        Assert.Equal(0, TradingStreak.Count(days, Today.AddDays(1)));
    }

    [Fact]
    public void Challenges_Should_BeDistinctEachDay_AndCoverThePool()
    {
        var seen = new HashSet<string>();

        for (int i = 0; i < DailyChallenges.Pool.Count; i++)
        {
            IReadOnlyList<DailyChallenge> challenges = DailyChallenges.For(Today.AddDays(i));
            Assert.Equal(DailyChallenges.PerDay, challenges.Select(c => c.Code).Distinct().Count());
            seen.UnionWith(challenges.Select(c => c.Code));
        }

        Assert.Equal(DailyChallenges.Pool.Count, seen.Count);
    }

    [Fact]
    public void Achievements_Should_UnlockExactlyAtTheTarget()
    {
        Achievement upTenPercent = Achievements.All.Single(a => a.Code == "value-5500");
        var snapshot = new TradingSnapshot(0, 0, 0, 0, 0, 0, 0, 0, 5499.99m, 0);

        Assert.False(upTenPercent.IsEarnedBy(snapshot));
        Assert.True(upTenPercent.IsEarnedBy(snapshot with { AccountValue = 5500m }));
    }
}
