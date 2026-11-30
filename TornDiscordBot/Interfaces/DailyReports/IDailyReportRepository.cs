using TornDiscordBot.Entities;

namespace TornDiscordBot.Interfaces.DailyReports;

/// <summary>Persists the daily report of each user who has turned it on.</summary>
public interface IDailyReportRepository
{
    /// <summary>Gets the users whose report is due to be looked at.</summary>
    /// <param name="now">The current time.</param>
    Task<IReadOnlyList<ulong>> GetDueUserIdsAsync(DateTimeOffset now);

    /// <summary>Gets a user's daily report.</summary>
    /// <param name="discordUserId">The Discord user receiving it.</param>
    /// <returns>The report, or <see langword="null"/> if it isn't on.</returns>
    Task<DailyReport?> GetAsync(ulong discordUserId);

    /// <summary>Checks whether a user has the daily report on.</summary>
    /// <param name="discordUserId">The Discord user receiving it.</param>
    Task<bool> IsOnAsync(ulong discordUserId);

    /// <summary>Checks whether a user last chose to see every stat that changed in their report.</summary>
    /// <param name="discordUserId">The Discord user receiving it.</param>
    /// <returns>
    /// <see langword="false"/> if they chose the summary, haven't made a choice or aren't registered.
    /// </returns>
    Task<bool> IsDetailedAsync(ulong discordUserId);

    /// <summary>
    /// Stores whether a user's report is detailed, which is kept while the report is off. Does nothing if they aren't
    /// registered.
    /// </summary>
    /// <param name="discordUserId">The Discord user receiving it.</param>
    /// <param name="isDetailed">Whether they want every stat that changed.</param>
    Task ToggleDetailedAsync(ulong discordUserId, bool isDetailed);

    /// <summary>Stores a report that has just been turned on. Does nothing if the user's is already on.</summary>
    /// <param name="report">The new report.</param>
    Task AddAsync(DailyReport report);

    /// <summary>Stores changes to a report. Does nothing if it has been turned off since it was read.</summary>
    /// <param name="report">The changed report.</param>
    Task UpdateAsync(DailyReport report);

    /// <summary>Turns a user's report off, deleting their saved stats.</summary>
    /// <param name="discordUserId">The Discord user receiving it.</param>
    Task DeleteAsync(ulong discordUserId);

    /// <summary>Makes a user's report due to be looked at straight away.</summary>
    /// <param name="discordUserId">The Discord user receiving it.</param>
    Task MakeDueAsync(ulong discordUserId);
}
