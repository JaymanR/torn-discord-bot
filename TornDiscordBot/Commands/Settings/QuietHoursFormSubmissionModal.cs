using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles submissions of the quiet hours forms opened from the settings panel.</summary>
public class QuietHoursFormSubmissionModal(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IReminderRepository reminders,
    IDailyReportRepository dailyReports,
    TimeProvider time) : ComponentInteractionModule<ModalInteractionContext>
{
    /// <summary>Gives the ticked days the chosen quiet hours, and saves the chosen time zone.</summary>
    [ComponentInteraction(QuietHoursFormBuilder.SetFormId)]
    public Task SubmitHoursAsync() => ChangeAsync(before =>
        before.WithDays(
            GetTickedDays(),
            GetSelectedHour(QuietHoursFormBuilder.FromId),
            GetSelectedHour(QuietHoursFormBuilder.UntilId))
        with { TimeZoneId = GetSelectedValue(QuietHoursFormBuilder.TimeZoneId) });

    /// <summary>Removes the quiet hours of the ticked days.</summary>
    [ComponentInteraction(QuietHoursFormBuilder.ClearFormId)]
    public Task SubmitClearedDaysAsync() => ChangeAsync(before => before.WithoutDays(GetTickedDays()));

    /// <summary>
    /// Saves a change to quiet hours and updates the panel to show it. The user's reminders and daily report are made
    /// due, so any held under the old hours are looked at again. A user who is no longer registered is privately told
    /// to register first.
    /// </summary>
    private async Task ChangeAsync(Func<QuietHours, QuietHours> change)
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var before = await quietHours.GetAsync(Context.User.Id);
        var after = change(before);
        await quietHours.SaveAsync(Context.User.Id, after);
        await reminders.MakeDueAsync(Context.User.Id);
        await dailyReports.MakeDueAsync(Context.User.Id);

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);
        var notice = SettingsPanelBuilder.DescribeQuietHoursChange(before, after);

        var threshold = await users.GetAddictionThresholdAsync(Context.User.Id);

        var isDailyReportOn = await dailyReports.IsOnAsync(Context.User.Id);

        await RespondAsync(SettingsPanelBuilder.CreateUpdate(
            snooze, after, threshold, isDailyReportOn, time.GetUtcNow(), notice));
    }

    /// <summary>Reads the ticked days from the submitted form.</summary>
    private List<DayOfWeek> GetTickedDays() =>
    [
        .. Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<CheckboxGroup>()
            .Single(checkboxes => checkboxes.CustomId == QuietHoursFormBuilder.DaysId)
            .CheckedValues
            .Select(Enum.Parse<DayOfWeek>)
    ];

    /// <summary>Reads the hour selected in one of the form's dropdowns.</summary>
    /// <param name="id">The ID of the dropdown.</param>
    private TimeOnly GetSelectedHour(string id) => new(int.Parse(GetSelectedValue(id)), 0);

    /// <summary>Reads the value selected in one of the form's dropdowns.</summary>
    /// <param name="id">The ID of the dropdown.</param>
    private string GetSelectedValue(string id) =>
        Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<StringMenu>()
            .Single(menu => menu.CustomId == id)
            .SelectedValues![0];
}
