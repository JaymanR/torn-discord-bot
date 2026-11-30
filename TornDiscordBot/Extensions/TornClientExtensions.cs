using TornDiscordBot.Interfaces;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Extensions;

/// <summary>Adds requests to <see cref="ITornClient"/> that are made up of more than one of its own.</summary>
public static class TornClientExtensions
{
    /// <param name="torn">The client to ask.</param>
    extension(ITornClient torn)
    {
        /// <summary>
        /// Gets the key owner's personal stats, with their company addiction among them if Torn says what it is.
        /// </summary>
        /// <param name="apiKey">The owner's Torn API key.</param>
        /// <returns>
        /// The stats if Torn returned the personal ones, with what that request showed about the key.
        /// </returns>
        public async Task<PersonalStatsResult> GetStatsWithAddictionAsync(string apiKey)
        {
            var result = await torn.GetPersonalStatsAsync(apiKey);
            if (result.Stats is not { } personalStats || (await torn.GetCompanyAddictionAsync(apiKey)).Points is not
                { } points) return result;

            var stats = new Dictionary<string, long>(personalStats) { [PersonalStats.CompanyAddiction] = points };

            return result with { Stats = stats };
        }
    }
}