using TornDiscordBot.Entities;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Extensions;

/// <summary>Adds the rules to <see cref="DailyReport"/> for when stats are read from Torn.</summary>
public static class DailyReportExtensions
{
    /// <summary>The time of day, in Torn time (UTC), just after the Torn day ends, at which stats are read.</summary>
    private static readonly TimeSpan SnapshotTime = new(0, 5, 0);

    /// <summary>How long to wait before asking again when Torn couldn't be read.</summary>
    private static readonly TimeSpan RetryInterval = TimeSpan.FromMinutes(5);

    /// <summary>How long to wait before trying a key that Torn rejected, or that lacks access, again.</summary>
    private static readonly TimeSpan RejectedKeyInterval = TimeSpan.FromMinutes(30);

    /// <summary>Gets when to ask Torn for stats again after a request that didn't return them.</summary>
    /// <param name="tornKeyStatus">What the request showed about the key.</param>
    /// <param name="now">The current time.</param>
    public static DateTimeOffset NextSnapshotRetry(TornKeyStatus tornKeyStatus, DateTimeOffset now) =>
        now + (tornKeyStatus is TornKeyStatus.Invalid or TornKeyStatus.AccessLevelTooLow
            ? RejectedKeyInterval
            : RetryInterval);

    /// <param name="report">The daily report being read or changed.</param>
    extension(DailyReport report)
    {
        /// <summary>
        /// When the next stats are due: at the daily time on the day after the latest ones were read. They're due at
        /// once if there are none.
        /// </summary>
        public DateTimeOffset NextSnapshotAt =>
            report.LatestSnapshot is { } latest
                ? new DateTimeOffset(latest.TakenAt.UtcDateTime.Date.AddDays(1) + SnapshotTime, TimeSpan.Zero)
                : DateTimeOffset.MinValue;

        /// <summary>
        /// Makes a snapshot the latest one. If there was one before it, the change between them is waiting to be sent,
        /// in place of any report still waiting.
        /// </summary>
        /// <param name="snapshot">The stats that have just been read.</param>
        public void Add(StatsSnapshot snapshot)
        {
            report.PreviousSnapshot = report.LatestSnapshot;
            report.LatestSnapshot = snapshot;
            report.IsReportPending = report.PreviousSnapshot is not null;
        }
    }
}
