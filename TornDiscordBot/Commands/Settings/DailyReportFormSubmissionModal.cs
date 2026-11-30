using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles submissions of the daily report form opened from the settings panel.</summary>
public class DailyReportFormSubmissionModal(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IDailyReportRepository dailyReports,
    TimeProvider time) : ComponentInteractionModule<ModalInteractionContext>
{
    /// <summary>
    /// Saves whether the report is detailed and updates the panel to show it. A user who is no longer registered is
    /// privately told to register first.
    /// </summary>
    [ComponentInteraction(DailyReportFormBuilder.FormId)]
    public async Task SubmitAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var before = await dailyReports.GetSettingsAsync(Context.User.Id);
        var isDetailed = IsTicked();
        await dailyReports.ToggleDetailedAsync(Context.User.Id, isDetailed);

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);
        var quiet = await quietHours.GetAsync(Context.User.Id);
        var threshold = await users.GetAddictionThresholdAsync(Context.User.Id);
        var notice = SettingsPanelBuilder.DescribeDailyReportDetailChange(before.IsDetailed, isDetailed);

        await RespondAsync(SettingsPanelBuilder.CreateUpdate(
            snooze, quiet, threshold, before with { IsDetailed = isDetailed }, time.GetUtcNow(), notice));
    }

    /// <summary>Reads whether the checkbox in the submitted form is ticked.</summary>
    private bool IsTicked() =>
        Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<Checkbox>()
            .Single(checkbox => checkbox.CustomId == DailyReportFormBuilder.DetailedId)
            .Checked;
}
