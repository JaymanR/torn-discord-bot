using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using TornDiscordBot.Builders;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;

namespace TornDiscordBot.Commands.Stats;

/// <summary>Slash command for seeing the stats Torn reports now.</summary>
public class StatsCommands(
    IRegisteredUserRepository users,
    IDailyReportRepository dailyReports,
    ITornClient torn,
    TimeProvider time) : ApplicationCommandModule<ApplicationCommandContext>
{
    /// <summary>
    /// Shows the user's stats as they are now, as detailed as they've chosen for the daily report. Nothing is saved.
    /// The reply stays in the channel for others to see, so private stats are only included in the user's direct
    /// messages with the bot. A user who isn't registered is privately told to register first.
    /// </summary>
    [SlashCommand("stats", "Show your Torn stats as they are now")]
    public async Task ShowAsync()
    {
        var apiKey = await users.GetTornApiKeyAsync(Context.User.Id);
        if (apiKey is null)
        {
            await RespondAsync(InteractionCallback.Message(StatsBuilder.CreateNotRegisteredReply()));
            return;
        }

        // Asking Torn can take longer than Discord waits for a response.
        await RespondAsync(InteractionCallback.DeferredMessage());

        var result = await torn.GetStatsWithAddictionAsync(apiKey);
        var settings = await dailyReports.GetSettingsAsync(Context.User.Id);
        var isDirectMessage = Context.Interaction.Context == InteractionContextType.BotDMChannel;

        var components = StatsBuilder.Create(
            result, time.GetUtcNow(), settings.IsDetailed, includePrivate: isDirectMessage);

        await ModifyResponseAsync(message => ReplyBuilder.Fill(message, components));
    }
}
