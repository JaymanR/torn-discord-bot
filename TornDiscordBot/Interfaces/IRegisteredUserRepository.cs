using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Interfaces;

/// <summary>Persists registered users, their Torn API keys and their settings.</summary>
public interface IRegisteredUserRepository
{
    /// <summary>
    /// Stores the user's Torn API key encrypted, registering them or replacing their existing key. A new key clears
    /// the record of a rejected key warning.
    /// </summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <param name="apiKey">The plaintext Torn API key.</param>
    Task SaveTornApiKeyAsync(ulong discordUserId, string apiKey);

    /// <summary>Gets the user's Torn API key.</summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <returns>The decrypted key, or <see langword="null"/> if none is stored.</returns>
    Task<string?> GetTornApiKeyAsync(ulong discordUserId);

    /// <summary>Checks whether the user has registered a torn api key.</summary>
    /// <param name="discordUserId">The Discord user to look for.</param>
    /// <returns><see langword="true"/> if the user is registered.</returns>
    Task<bool> IsRegisteredAsync(ulong discordUserId);

    /// <summary>Checks whether the user has been warned already that Torn rejects their key.</summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <returns><see langword="true"/> if a warning has been sent and not cleared since.</returns>
    Task<bool> IsRejectedKeyWarningSentAsync(ulong discordUserId);

    /// <summary>Records whether the user has been warned that Torn rejects their key.</summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <param name="sent">Whether a warning has been sent.</param>
    Task SetRejectedKeyWarningSentAsync(ulong discordUserId, bool sent);

    /// <summary>Gets how the user's reminders repeat.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <returns>The user's choice, or the default if they haven't made one or aren't registered.</returns>
    Task<SnoozeSettings> GetSnoozeSettingsAsync(ulong discordUserId);

    /// <summary>Stores how the user's reminders repeat. Does nothing if they aren't registered.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <param name="snooze">How their reminders should repeat.</param>
    Task SaveSnoozeSettingsAsync(ulong discordUserId, SnoozeSettings snooze);

    /// <summary>Gets the company addiction at which the user wants to be told about it.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <returns>The user's choice, or the default if they haven't made one or aren't registered.</returns>
    Task<int> GetAddictionThresholdAsync(ulong discordUserId);

    /// <summary>Stores the user's addiction threshold. Does nothing if they aren't registered.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <param name="threshold">The addiction at which they want to be told.</param>
    Task SaveAddictionThresholdAsync(ulong discordUserId, int threshold);

    /// <summary>Checks whether the user last chose to see every stat with <c>/stats</c>.</summary>
    /// <param name="discordUserId">The Discord user asking for their stats.</param>
    /// <returns>
    /// <see langword="false"/> if they chose the summary, haven't made a choice or aren't registered.
    /// </returns>
    Task<bool> IsStatsDetailedAsync(ulong discordUserId);

    /// <summary>Stores which version of <c>/stats</c> the user chose. Does nothing if they aren't registered.</summary>
    /// <param name="discordUserId">The Discord user asking for their stats.</param>
    /// <param name="isDetailed">Whether they chose to see every stat.</param>
    Task SaveStatsDetailedAsync(ulong discordUserId, bool isDetailed);

    /// <summary>Deletes the user, including their stored Torn API key.</summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <returns><see langword="true"/> if a user was deleted; <see langword="false"/> if they weren't registered.</returns>
    Task<bool> DeleteAsync(ulong discordUserId);
}
