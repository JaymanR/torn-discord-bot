using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Interfaces.Reminders;

/// <summary>Persists each user's quiet hours.</summary>
public interface IQuietHoursRepository
{
    /// <summary>Gets the user's quiet hours.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <returns>The user's choice, or the default if they haven't made one or aren't registered.</returns>
    Task<QuietHours> GetAsync(ulong discordUserId);

    /// <summary>Replaces the user's quiet hours and time zone. Does nothing if they aren't registered.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <param name="quietHours">The quiet hours to store.</param>
    Task SaveAsync(ulong discordUserId, QuietHours quietHours);
}
