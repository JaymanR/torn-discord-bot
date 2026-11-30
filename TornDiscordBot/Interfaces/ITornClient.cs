using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Interfaces;

/// <summary>Client for the Torn API.</summary>
public interface ITornClient
{
    /// <summary>Checks that a key can read the owner's cooldowns.</summary>
    /// <param name="apiKey">The Torn API key to check.</param>
    /// <returns>The outcome of the check.</returns>
    Task<TornKeyStatus> ValidateKeyAsync(string apiKey);

    /// <summary>Gets the cooldowns of the key's owner.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <returns>The cooldowns if Torn returned them, with the status of the key.</returns>
    Task<CooldownsResult> GetCooldownsAsync(string apiKey);

    /// <summary>Gets the bars of the key's owner.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <returns>The bars if Torn returned them, with the status of the key.</returns>
    Task<BarsResult> GetBarsAsync(string apiKey);

    /// <summary>Gets how addiction affects the key owner's work at their company.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <returns>The addiction if it could be read, with the status of the key.</returns>
    Task<CompanyAddictionResult> GetCompanyAddictionAsync(string apiKey);

    /// <summary>Gets the personal stats that the daily report uses.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <returns>The stats if Torn returned them, with the status of the key.</returns>
    Task<PersonalStatsResult> GetPersonalStatsAsync(string apiKey);

    /// <summary>Gets what some of the key owner's personal stats were on an earlier date.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <param name="date">The date to get them for. Torn rounds it to the nearest day.</param>
    /// <param name="stats">
    /// The paths of the stats, each of which is in <see cref="PersonalStats.HistoryNames"/>.
    /// </param>
    /// <returns>The values Torn had, with the status of the key.</returns>
    Task<PersonalStatsHistoryResult> GetPersonalStatsAtDateAsync(
        string apiKey, DateTimeOffset date, IReadOnlyCollection<string> stats);
}
