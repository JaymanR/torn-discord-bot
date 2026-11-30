using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles the buttons on the settings panel that change quiet hours.</summary>
public class QuietHoursButtonHandler(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IDailyReportRepository dailyReports,
    TimeProvider time) : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>
    /// Opens the form that sets quiet hours. A user who is no longer registered is privately told to register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.SetQuietHoursButtonId)]
    public async Task OpenSetFormAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var quiet = await quietHours.GetAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Modal(QuietHoursFormBuilder.CreateSetForm(quiet)));
    }

    /// <summary>
    /// Opens the form that clears days. If there are none left to clear, because the panel is out of date, the panel
    /// is redrawn instead. A user who is no longer registered is privately told to register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.ClearQuietHoursButtonId)]
    public async Task OpenClearFormAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var quiet = await quietHours.GetAsync(Context.User.Id);

        if (quiet.Periods.Count > 0)
        {
            await RespondAsync(InteractionCallback.Modal(QuietHoursFormBuilder.CreateClearForm(quiet)));
            return;
        }

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);

        var threshold = await users.GetAddictionThresholdAsync(Context.User.Id);

        var isDailyReportOn = await dailyReports.IsOnAsync(Context.User.Id);

        await RespondAsync(SettingsPanelBuilder.CreateUpdate(
            snooze, quiet, threshold, isDailyReportOn, time.GetUtcNow(), "There are no quiet hours to clear."));
    }
}
