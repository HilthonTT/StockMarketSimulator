namespace Infrastructure.Database.Options;

public sealed class DatabaseOptions
{
    public const string SettingsKey = "Database";

    public int MaxRetryCount { get; init; }

    public int CommandTimeout { get; init; }

    public bool EnableDetailedErrors { get; init; }

    /// <summary>Writes parameter values (emails, hashes) to the logs. Development only.</summary>
    public bool EnableSensitiveDataLogging { get; init; }

    /// <summary>Applies pending EF Core migrations on start-up. Always on in Development.</summary>
    public bool ApplyMigrationsOnStartup { get; init; }
}
