namespace TornDiscordBot.Models.DailyReports;

/// <summary>A user's personal stats as they were at one moment.</summary>
/// <param name="TakenAt">When Torn was asked.</param>
/// <param name="Stats">The value of each stat Torn sent, named by its path.</param>
public sealed record StatsSnapshot(DateTimeOffset TakenAt, IReadOnlyDictionary<string, long> Stats)
{
    /// <summary>Gets a stat's value.</summary>
    /// <param name="stat">The stat's path.</param>
    /// <returns>The value, or <see langword="null"/> if the snapshot doesn't have it.</returns>
    public long? Get(string stat) => Stats.TryGetValue(stat, out var value) ? value : null;

    /// <summary>Gets how much a stat has changed since an earlier snapshot.</summary>
    /// <param name="earlier">The snapshot to compare with.</param>
    /// <param name="stat">The stat's path.</param>
    /// <returns>The change, or <see langword="null"/> if either snapshot doesn't have the stat.</returns>
    public long? ChangeSince(StatsSnapshot earlier, string stat) => Get(stat) - earlier.Get(stat);

    /// <summary>Creates a copy that doesn't have the given stats.</summary>
    /// <param name="stats">The paths of the stats to leave out.</param>
    public StatsSnapshot Without(IReadOnlySet<string> stats) => this with
    {
        Stats = Stats.Where(stat => !stats.Contains(stat.Key)).ToDictionary()
    };
}
