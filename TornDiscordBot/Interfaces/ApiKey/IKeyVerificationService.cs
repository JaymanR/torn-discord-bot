using TornDiscordBot.Entities;
using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Interfaces.ApiKey;

/// <summary>Checks whether a user's saved API key can do what their reminders need.</summary>
public interface IKeyVerificationService
{
    /// <summary>
    /// Checks the user's saved key with Torn. If it works, their reminders are made due and the record of a rejected
    /// key warning is cleared.
    /// </summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    Task<KeyVerificationResult> VerifyAsync(ulong discordUserId);

    /// <summary>Checks whether any of the reminders need the user's bars while their key can't read them.</summary>
    /// <param name="discordUserId">The Discord user who owns the key.</param>
    /// <param name="types">The kinds of reminder to check for. Torn is only asked if one of them needs bars.</param>
    /// <returns><see langword="true"/> only if Torn says the key's access is too low.</returns>
    Task<bool> IsMissingBarsAccessAsync(ulong discordUserId, IReadOnlyCollection<ReminderType> types);
}
