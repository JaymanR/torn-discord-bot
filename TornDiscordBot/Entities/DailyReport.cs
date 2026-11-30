using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Entities;

/// <summary>A registered user's daily report, which exists only while they have it turned on.</summary>
public class DailyReport
{
    public ulong DiscordUserId { get; init; }

    /// <summary>The stats the report counts from.</summary>
    public StatsSnapshot? PreviousSnapshot { get; set; }

    /// <summary>The newest stats, which the next report will count from.</summary>
    public StatsSnapshot? LatestSnapshot { get; set; }

    /// <summary>Whether the change between the two snapshots still has to be sent.</summary>
    public bool IsReportPending { get; set; }

    /// <summary>When the report should next be looked at.</summary>
    public DateTimeOffset NextCheckAt { get; set; }
}
