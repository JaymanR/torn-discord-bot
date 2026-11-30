using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;

namespace TornDiscordBot.Commands.DailyReports;

/// <summary>Slash command for seeing the daily report again.</summary>
public class DailyReportCommands(IRegisteredUserRepository users, IDailyReportRepository reports)
    : ApplicationCommandModule<ApplicationCommandContext>
{
    /// <summary>
    /// Shows the user's latest daily report, in the version they chose last. It stays in the channel for others to see,
    /// so private stats are only included in the user's direct messages with the bot. If there's no report to show,
    /// the user is privately told why.
    /// </summary>
    [SlashCommand("daily-report", "Show your latest daily report")]
    public async Task ShowLatestAsync()
    {
        var isRegistered = await users.IsRegisteredAsync(Context.User.Id);
        var report = await reports.GetAsync(Context.User.Id);
        var isDetailed = await reports.IsDetailedAsync(Context.User.Id);
        var isDirectMessage = Context.Interaction.Context == InteractionContextType.BotDMChannel;

        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered, report, isDetailed, isDirectMessage);

        await RespondAsync(InteractionCallback.Message(reply));
    }
}
