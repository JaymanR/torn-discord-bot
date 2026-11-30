using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Slash command for seeing and changing settings.</summary>
public class SettingsCommands(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IDailyReportRepository dailyReports,
    TimeProvider time) : ApplicationCommandModule<ApplicationCommandContext>
{
    /// <summary>
    /// Privately shows the user their settings, with buttons to change them. A user who isn't registered is told to
    /// register first.
    /// </summary>
    [SlashCommand("settings", "Change your reminder and daily report settings")]
    public async Task SettingsAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);

        var quiet = await quietHours.GetAsync(Context.User.Id);
        var threshold = await users.GetAddictionThresholdAsync(Context.User.Id);
        var isDailyReportOn = await dailyReports.IsOnAsync(Context.User.Id);
        var panel = SettingsPanelBuilder.CreateReply(snooze, quiet, threshold, isDailyReportOn, time.GetUtcNow());

        await RespondAsync(InteractionCallback.Message(panel));
    }
}
