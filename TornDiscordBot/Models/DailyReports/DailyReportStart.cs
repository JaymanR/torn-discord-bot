using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Models.DailyReports;

/// <summary>What happened when a user turned the daily report on.</summary>
/// <param name="KeyStatus">What Torn said about the key when asked for the first stats.</param>
/// <param name="IsMissingStatsAccess">Whether the key can't read some or all of the stats in the report.</param>
/// <param name="IsMessageBlocked">Whether the confirming direct message couldn't be delivered.</param>
public sealed record DailyReportStart(
    TornKeyStatus KeyStatus,
    bool IsMissingStatsAccess = false,
    bool IsMessageBlocked = false);
