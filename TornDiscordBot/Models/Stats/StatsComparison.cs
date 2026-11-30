using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Models.Stats;

/// <summary>The earlier stats that a user's current ones are compared with.</summary>
/// <param name="Period">How far back the user asked to compare with.</param>
/// <param name="Earlier">What Torn had for then.</param>
public sealed record StatsComparison(StatsPeriod Period, StatsSnapshot Earlier);
