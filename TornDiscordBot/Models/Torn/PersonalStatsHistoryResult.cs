using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Models.Torn;

/// <summary>The response to a request for what a player's personal stats were on an earlier date.</summary>
/// <param name="TornKeyStatus">What the request showed about the API key.</param>
/// <param name="Snapshot">
/// The values Torn had, named by their paths and dated when the newest of them was updated, or
/// <see langword="null"/> if it sent none.
/// </param>
public sealed record PersonalStatsHistoryResult(TornKeyStatus TornKeyStatus, StatsSnapshot? Snapshot = null);
