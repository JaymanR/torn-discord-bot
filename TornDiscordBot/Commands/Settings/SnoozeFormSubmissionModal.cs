using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles submissions of the snooze form opened from the settings panel.</summary>
public class SnoozeFormSubmissionModal(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IDailyReportRepository dailyReports,
    TimeProvider time) : ComponentInteractionModule<ModalInteractionContext>
{
    /// <summary>
    /// Saves the chosen settings and updates the panel to show them and what they replaced. A user who is no longer
    /// registered is privately told to register first.
    /// </summary>
    [ComponentInteraction(SnoozeFormBuilder.FormId)]
    public async Task SubmitAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var before = await users.GetSnoozeSettingsAsync(Context.User.Id);
        var after = new SnoozeSettings(
            GetSelectedNumber(SnoozeFormBuilder.RepeatsId),
            TimeSpan.FromMinutes(GetSelectedNumber(SnoozeFormBuilder.IntervalId)));
        await users.SaveSnoozeSettingsAsync(Context.User.Id, after);

        var quiet = await quietHours.GetAsync(Context.User.Id);
        var notice = SettingsPanelBuilder.DescribeSnoozeChange(before, after);

        var threshold = await users.GetAddictionThresholdAsync(Context.User.Id);

        var isDailyReportOn = await dailyReports.IsOnAsync(Context.User.Id);

        await RespondAsync(SettingsPanelBuilder.CreateUpdate(
            after, quiet, threshold, isDailyReportOn, time.GetUtcNow(), notice));
    }

    /// <summary>Reads the number selected in one of the form's choices.</summary>
    /// <param name="id">The ID of the choice.</param>
    private int GetSelectedNumber(string id) =>
        int.Parse(Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<RadioGroup>()
            .Single(radios => radios.CustomId == id)
            .SelectedValue!);
}
