using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles submissions of the addiction threshold form opened from the settings panel.</summary>
public class AddictionThresholdFormSubmissionModal(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IReminderRepository reminders,
    IDailyReportRepository dailyReports,
    TimeProvider time) : ComponentInteractionModule<ModalInteractionContext>
{
    /// <summary>
    /// Saves the typed threshold and updates the panel to show it. A changed threshold starts the alert again, so one
    /// that has already been reached is reported. A user who is no longer registered is privately told to register
    /// first.
    /// </summary>
    [ComponentInteraction(AddictionThresholdFormBuilder.FormId)]
    public async Task SubmitAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var before = await users.GetAddictionThresholdAsync(Context.User.Id);
        var after = before;
        string notice;

        if (AddictionThreshold.TryParse(GetTypedText(), out var typed))
        {
            after = typed;
            notice = SettingsPanelBuilder.DescribeAddictionThresholdChange(before, after);

            if (after != before)
            {
                await users.SaveAddictionThresholdAsync(Context.User.Id, after);
                await reminders.RestartAsync(Context.User.Id, ReminderType.CompanyAddiction);
            }
        }
        else
        {
            notice = AddictionThresholdFormBuilder.InvalidNotice;
        }

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);
        var quiet = await quietHours.GetAsync(Context.User.Id);

        var isDailyReportOn = await dailyReports.IsOnAsync(Context.User.Id);

        await RespondAsync(SettingsPanelBuilder.CreateUpdate(
            snooze, quiet, after, isDailyReportOn, time.GetUtcNow(), notice));
    }

    /// <summary>Reads what the user typed in the form.</summary>
    private string GetTypedText() =>
        Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<TextInput>()
            .Single(input => input.CustomId == AddictionThresholdFormBuilder.InputId)
            .Value;
}
