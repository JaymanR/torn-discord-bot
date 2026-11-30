using TornDiscordBot.Entities;

namespace TornDiscordBot.Interfaces.Reminders;

/// <summary>Persists the reminders users have turned on, with their progress.</summary>
public interface IReminderRepository
{
    /// <summary>Gets the users who have at least one reminder that should be checked.</summary>
    /// <param name="now">The current time.</param>
    /// <returns>Each of those users once.</returns>
    Task<IReadOnlyList<ulong>> GetDueUserIdsAsync(DateTimeOffset now);

    /// <summary>Gets a user's reminders that are turned on and should be checked.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The reminders whose next check time has arrived, with their progress.</returns>
    Task<IReadOnlyList<Reminder>> GetDueAsync(ulong discordUserId, DateTimeOffset now);

    /// <summary>Gets the kinds of reminder a user has turned on.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    Task<IReadOnlyList<ReminderType>> GetEnabledTypesAsync(ulong discordUserId);

    /// <summary>
    /// Turns on the given kinds of reminder for a user and turns off all others. Reminders that were already on
    /// keep their progress.
    /// </summary>
    /// <param name="discordUserId">The Discord user being reminded. Must be registered.</param>
    /// <param name="types">The kinds of reminder to have on.</param>
    Task SetEnabledTypesAsync(ulong discordUserId, IReadOnlyCollection<ReminderType> types);

    /// <summary>Makes all of a user's reminders due to be checked straight away. Their progress is kept.</summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    Task MakeDueAsync(ulong discordUserId);

    /// <summary>
    /// Starts one of a user's reminders again, so its next message is the first one, and makes it due. Does nothing
    /// if it isn't turned on.
    /// </summary>
    /// <param name="discordUserId">The Discord user being reminded.</param>
    /// <param name="type">The kind of reminder.</param>
    Task RestartAsync(ulong discordUserId, ReminderType type);

    /// <summary>Saves a reminder's progress. Does nothing if the reminder has been turned off.</summary>
    /// <param name="reminder">The reminder to save.</param>
    Task UpdateAsync(Reminder reminder);
}
