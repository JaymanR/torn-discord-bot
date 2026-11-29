using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Interfaces.ApiKey;

/// <summary>Tells users when Torn rejects their API key, as their reminders can't be checked until it works.</summary>
public interface IKeyWarningService
{
    /// <summary>
    /// Acts on what a request to Torn showed about a user's key. An invalid or paused key gets one warning, which
    /// isn't repeated until the key has worked again or been replaced.
    /// </summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <param name="tornKeyStatus">What the request showed about the key.</param>
    Task ReportKeyStatusAsync(ulong discordUserId, TornKeyStatus tornKeyStatus);
}
