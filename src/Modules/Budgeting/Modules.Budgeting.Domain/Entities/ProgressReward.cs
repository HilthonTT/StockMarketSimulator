namespace Modules.Budgeting.Domain.Entities;

/// <summary>
/// XP a trader earned: an achievement (once ever) or a daily challenge (once per day). The key makes every
/// reward idempotent, so replaying an event never pays twice.
/// </summary>
public sealed class ProgressReward
{
    /// <summary>The day stored for achievements, which aren't tied to one.</summary>
    public static readonly DateOnly OnceEver = DateOnly.MinValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProgressReward"/>
    /// </summary>
    /// <remarks>
    /// Required for EF Core
    /// </remarks>
    private ProgressReward()
    {
    }

    public Guid UserId { get; private set; }

    public DateOnly Day { get; private set; }

    public string Code { get; private set; } = null!;

    public int Xp { get; private set; }

    public DateTime EarnedOnUtc { get; private set; }
}
