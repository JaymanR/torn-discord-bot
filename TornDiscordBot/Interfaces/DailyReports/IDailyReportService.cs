using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Interfaces.DailyReports;

/// <summary>Collects users' stats once a day and sends them the changes.</summary>
public interface IDailyReportService
{
    /// <summary>
    /// Turns a registered user's daily report on, saving their current stats for the first report to count from, and
    /// confirms it by direct message.
    /// </summary>
    /// <param name="discordUserId">The Discord user receiving the report.</param>
    /// <returns>What happened, or <see langword="null"/> if the report was already on.</returns>
    Task<DailyReportStart?> TurnOnAsync(ulong discordUserId);

    /// <summary>Reads the stats and sends the reports that are due.</summary>
    Task ProcessDueAsync();
}
