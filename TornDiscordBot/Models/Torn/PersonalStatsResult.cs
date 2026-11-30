using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Models.Torn;

/// <summary>The response to a request for a player's personal stats.</summary>
/// <param name="TornKeyStatus">What the request showed about the API key.</param>
/// <param name="Stats">
/// The value of each <see cref="PersonalStats"/> that Torn sent, or <see langword="null"/> if it sent none. A key
/// without enough access leaves out the private ones.
/// </param>
public sealed record PersonalStatsResult(
    TornKeyStatus TornKeyStatus, IReadOnlyDictionary<string, long>? Stats = null)
{
    /// <summary>Whether Torn showed that the key can't read some or all of the stats.</summary>
    public bool IsMissingAccess =>
        TornKeyStatus == TornKeyStatus.AccessLevelTooLow ||
        Stats is not null && !Stats.ContainsKey(PersonalStats.BattleStats);
}
