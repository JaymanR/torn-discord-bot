using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles the buttons on the settings panel about the daily report.</summary>
public class DailyReportButtonHandler(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IDailyReportRepository reports,
    IDailyReportService dailyReports,
    TimeProvider time) : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>
    /// Turns the daily report on and updates the panel, with a warning for anything that would stop it arriving. A
    /// user who is no longer registered is privately told to register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.TurnOnDailyReportButtonId)]
    public async Task TurnOnAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        // Asking Torn can take longer than Discord waits for a response.
        await RespondAsync(InteractionCallback.DeferredModifyMessage);

        var start = await dailyReports.TurnOnAsync(Context.User.Id);

        var notice = start is null ? "The daily report is already on." : DailyReportReplyBuilder.DescribeStart(start);
        var warnings = start is null ? [] : DailyReportReplyBuilder.CreateStartWarnings(start);

        var panel = await CreatePanelAsync(notice, warnings);

        await ModifyResponseAsync(message => SettingsPanelBuilder.Fill(message, panel));
    }

    /// <summary>
    /// Turns the daily report off, deleting the saved stats, and updates the panel. A user who is no longer registered
    /// is privately told to register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.TurnOffDailyReportButtonId)]
    public async Task TurnOffAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        await reports.DeleteAsync(Context.User.Id);

        var panel = await CreatePanelAsync("Daily report off. Your saved stats have been deleted.", []);

        await RespondAsync(InteractionCallback.ModifyMessage(message => SettingsPanelBuilder.Fill(message, panel)));
    }

    /// <summary>
    /// Opens the form that chooses how much the report says. A user who is no longer registered is privately told to
    /// register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.ChangeDailyReportDetailButtonId)]
    public async Task OpenDetailFormAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var settings = await reports.GetSettingsAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Modal(DailyReportFormBuilder.CreateForm(settings.IsDetailed)));
    }

    /// <summary>Reads the user's settings and creates the contents of the panel that shows them.</summary>
    private async Task<IReadOnlyList<IMessageComponentProperties>> CreatePanelAsync(
        string notice, IReadOnlyList<Warning> warnings)
    {
        var userId = Context.User.Id;

        return SettingsPanelBuilder.CreateComponents(
            await users.GetSnoozeSettingsAsync(userId),
            await quietHours.GetAsync(userId),
            await users.GetAddictionThresholdAsync(userId),
            await reports.GetSettingsAsync(userId),
            time.GetUtcNow(),
            notice,
            warnings);
    }
}
