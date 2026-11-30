using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Builders;

/// <summary>Builds the panel that shows a user's settings, with buttons to change them.</summary>
public static class SettingsPanelBuilder
{
    /// <summary>The ID Discord sends back when the user presses the button that changes snooze.</summary>
    public const string ChangeSnoozeButtonId = "change-snooze";

    /// <summary>The ID Discord sends back when the user presses the button that sets quiet hours.</summary>
    public const string SetQuietHoursButtonId = "set-quiet-hours";

    /// <summary>The ID Discord sends back when the user presses the button that clears quiet hours.</summary>
    public const string ClearQuietHoursButtonId = "clear-quiet-hours";

    /// <summary>The ID Discord sends back when the user presses the button that changes the threshold.</summary>
    public const string ChangeAddictionThresholdButtonId = "change-addiction-threshold";

    /// <summary>The ID Discord sends back when the user presses the button that turns the daily report on.</summary>
    public const string TurnOnDailyReportButtonId = "daily-report-on";

    /// <summary>The ID Discord sends back when the user presses the button that turns the daily report off.</summary>
    public const string TurnOffDailyReportButtonId = "daily-report-off";

    /// <summary>The ID Discord sends back when the user presses the button that changes the report's detail.</summary>
    public const string ChangeDailyReportDetailButtonId = "change-daily-report-detail";

    /// <summary>Creates a reply holding the panel, which only the user can see.</summary>
    /// <param name="snooze">How the user's reminders repeat.</param>
    /// <param name="quietHours">When the user's reminders are held.</param>
    /// <param name="addictionThreshold">The company addiction at which the user is told about it.</param>
    /// <param name="dailyReport">What the user has chosen about the daily report.</param>
    /// <param name="now">The current time.</param>
    public static InteractionMessageProperties CreateReply(
        SnoozeSettings snooze, QuietHours quietHours, int addictionThreshold, DailyReportSettings dailyReport,
        DateTimeOffset now) => new()
    {
        Components = CreateComponents(snooze, quietHours, addictionThreshold, dailyReport, now),
        Flags = MessageFlags.Ephemeral | MessageFlags.IsComponentsV2
    };

    /// <summary>Creates the response that redraws the panel that a button or form was used from.</summary>
    /// <param name="snooze">How the user's reminders repeat.</param>
    /// <param name="quietHours">When the user's reminders are held.</param>
    /// <param name="addictionThreshold">The company addiction at which the user is told about it.</param>
    /// <param name="dailyReport">What the user has chosen about the daily report.</param>
    /// <param name="now">The current time.</param>
    /// <param name="notice">A line to show under the settings, such as what has just changed.</param>
    public static InteractionCallbackProperties<MessageOptions> CreateUpdate(
        SnoozeSettings snooze, QuietHours quietHours, int addictionThreshold, DailyReportSettings dailyReport,
        DateTimeOffset now, string notice) =>
        InteractionCallback.ModifyMessage(panel => Fill(panel,
            CreateComponents(snooze, quietHours, addictionThreshold, dailyReport, now, notice)));

    /// <summary>Puts the panel in place of the message that a button or form was used from.</summary>
    /// <param name="message">The message being changed.</param>
    /// <param name="components">The contents of the panel.</param>
    public static void Fill(MessageOptions message, IReadOnlyList<IMessageComponentProperties> components)
    {
        message.Components = components;
        message.Flags = MessageFlags.IsComponentsV2;
    }

    /// <summary>Creates a private reply telling a user who isn't registered to register first.</summary>
    public static InteractionMessageProperties CreateNotRegisteredReply() => new()
    {
        Content = "Link your Torn API key with `/register` first, then run `/settings`.",
        Flags = MessageFlags.Ephemeral
    };

    /// <summary>Creates the contents of the panel.</summary>
    /// <param name="snooze">How the user's reminders repeat.</param>
    /// <param name="quietHours">When the user's reminders are held.</param>
    /// <param name="addictionThreshold">The company addiction at which the user is told about it.</param>
    /// <param name="dailyReport">What the user has chosen about the daily report.</param>
    /// <param name="now">The current time.</param>
    /// <param name="notice">A line to show under the settings, such as what has just changed.</param>
    /// <param name="warnings">Problems to point out in boxes under the panel.</param>
    public static IReadOnlyList<IMessageComponentProperties> CreateComponents(
        SnoozeSettings snooze, QuietHours quietHours, int addictionThreshold, DailyReportSettings dailyReport,
        DateTimeOffset now, string? notice = null, IReadOnlyList<Warning>? warnings = null)
    {
        var changeSnooze = new ButtonProperties(ChangeSnoozeButtonId, "Change snooze", ButtonStyle.Primary);

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties("## Your settings"),
            new ComponentSectionProperties(changeSnooze,
            [
                new TextDisplayProperties($"**Snooze**\n{DescribeSnooze(snooze)}")
            ]),
            new ComponentSeparatorProperties(),
            .. CreateQuietHoursSection(quietHours, now),
            new ComponentSeparatorProperties(),
            CreateAddictionSection(addictionThreshold),
            new ComponentSeparatorProperties(),
            .. CreateDailyReportSection(dailyReport)
        ];

        if (notice is not null)
            contents.Add(new TextDisplayProperties($"-# {notice}"));

        return
        [
            new ComponentContainerProperties(contents),
            .. ReplyBuilder.CreateComponents(new Reply(Text: null, warnings ?? []))
        ];
    }

    /// <summary>Says whether a change to the addiction threshold made a difference and, if it did, what it was.</summary>
    /// <param name="before">The threshold before the change.</param>
    /// <param name="after">The threshold now.</param>
    public static string DescribeAddictionThresholdChange(int before, int after) =>
        before == after ? "No changes." : $"Saved. The threshold was {before}.";

    /// <summary>Says whether a change to the daily report's detail made a difference and, if it did, what.</summary>
    /// <param name="before">Whether the report was detailed before the change.</param>
    /// <param name="after">Whether it is now.</param>
    public static string DescribeDailyReportDetailChange(bool before, bool after)
    {
        if (before == after) return "No changes.";

        return after ? "Saved. You'll get the detailed report." : "Saved. You'll get the summary.";
    }

    /// <summary>Says whether a change to snooze made a difference and, if it did, what it was before.</summary>
    /// <param name="before">The settings before the change.</param>
    /// <param name="after">The settings now.</param>
    public static string DescribeSnoozeChange(SnoozeSettings before, SnoozeSettings after) =>
        DescribeSnooze(before) == DescribeSnooze(after)
            ? "No changes."
            : $"Saved. Before: {DescribeSnooze(before)}";

    /// <summary>
    /// Says whether a change to quiet hours made a difference and, if it did, which days and what else changed.
    /// </summary>
    /// <param name="before">The quiet hours before the change.</param>
    /// <param name="after">The quiet hours now.</param>
    public static string DescribeQuietHoursChange(QuietHours before, QuietHours after)
    {
        var week = QuietHoursFormBuilder.Week;
        var set = week
            .Where(day => after.On(day) is not null && TimesOn(after, day) != TimesOn(before, day))
            .ToList();
        var cleared = week.Where(day => before.On(day) is not null && after.On(day) is null).ToList();

        List<string> changes = [];

        if (set.Count > 0) changes.Add($"Set {DescribeDays(set)}.");
        if (cleared.Count > 0) changes.Add($"Cleared {DescribeDays(cleared)}.");
        if (before.TimeZoneId != after.TimeZoneId)
            changes.Add($"Time zone was {QuietHoursFormBuilder.DescribeTimeZone(before.TimeZoneId)}.");

        return changes.Count == 0 ? "No changes." : $"Saved. {string.Join(" ", changes)}";
    }

    /// <summary>Creates the part of the panel about the company addiction alert.</summary>
    private static ComponentSectionProperties CreateAddictionSection(int threshold)
    {
        var change = new ButtonProperties(ChangeAddictionThresholdButtonId, "Change threshold", ButtonStyle.Primary);

        return new ComponentSectionProperties(change,
        [
            new TextDisplayProperties(
                $"**Company addiction**\nThe alert is sent when your addiction reaches {threshold}, then daily " +
                "until it drops below. Snooze doesn't apply. Turn it on with `/reminders`.")
        ]);
    }

    /// <summary>
    /// Creates the part of the panel about the daily report. The button that changes its detail is there only while
    /// the report is on.
    /// </summary>
    private static List<IComponentContainerComponentProperties> CreateDailyReportSection(
        DailyReportSettings dailyReport)
    {
        var button = dailyReport.IsOn
            ? new ButtonProperties(TurnOffDailyReportButtonId, "Turn off", ButtonStyle.Secondary)
            : new ButtonProperties(TurnOnDailyReportButtonId, "Turn on", ButtonStyle.Primary);
        var version = dailyReport.IsDetailed ? "detailed" : "summary";
        var summary = dailyReport.IsOn
            ? $"On, {version}. Sent by direct message after the Torn day ends, at 00:05 TCT, or when your quiet " +
              "hours end. Run `/daily-report` to see the latest one again."
            : "Off. Turn it on for a daily direct message about your networth, training, crimes and fights.";

        List<IComponentContainerComponentProperties> section =
        [
            new ComponentSectionProperties(button,
            [
                new TextDisplayProperties($"**Daily report**\n{summary}")
            ])
        ];

        if (dailyReport.IsOn)
        {
            section.Add(new ActionRowProperties(
            [
                new ButtonProperties(ChangeDailyReportDetailButtonId, "Change detail", ButtonStyle.Primary)
            ]));
        }

        return section;
    }

    /// <summary>Gets when a day's quiet period starts and ends, or <see langword="null"/> if it has none.</summary>
    private static (TimeOnly From, TimeOnly Until)? TimesOn(QuietHours quietHours, DayOfWeek day) =>
        quietHours.On(day) is { } period ? (period.From, period.Until) : null;

    /// <summary>
    /// Creates the part of the panel about quiet hours. With none set, it's only a line saying so and the button that
    /// sets them.
    /// </summary>
    private static List<IComponentContainerComponentProperties> CreateQuietHoursSection(
        QuietHours quietHours, DateTimeOffset now)
    {
        var hasQuietHours = quietHours.Periods.Count > 0;
        var summary = hasQuietHours
            ? $"Times are in {QuietHoursFormBuilder.DescribeTimeZone(quietHours.TimeZoneId)}."
            : "Off. Reminders arrive at any time.";
        var setHours = new ButtonProperties(SetQuietHoursButtonId, "Set hours", ButtonStyle.Primary);

        List<IComponentContainerComponentProperties> section =
        [
            new ComponentSectionProperties(setHours,
            [
                new TextDisplayProperties($"**Quiet hours**\n{summary}")
            ])
        ];

        if (hasQuietHours)
        {
            section.Add(new TextDisplayProperties(ListWeek(quietHours)));
            section.Add(new TextDisplayProperties($"-# {DescribeNextQuietTime(quietHours, now)}"));
            section.Add(new ActionRowProperties(
            [
                new ButtonProperties(ClearQuietHoursButtonId, "Clear hours", ButtonStyle.Secondary)
            ]));
        }

        return section;
    }

    /// <summary>Lists the week's quiet hours, with neighboring days that match on one line.</summary>
    private static string ListWeek(QuietHours quietHours)
    {
        var lines = GroupNeighbouringDays(day => quietHours.On(day) is { } period
                ? QuietHoursFormBuilder.DescribeTimes(period.From, period.Until)
                : "None")
            .Select(group => $"**{NameDays(group.Days)}**  {group.Value}");

        return string.Join("\n", lines);
    }

    /// <summary>
    /// Says when the quiet time under way ends, or when the next one starts. Discord shows the moment on the reader's
    /// own clock.
    /// </summary>
    private static string DescribeNextQuietTime(QuietHours quietHours, DateTimeOffset now) =>
        quietHours.EndsAt(now) is { } end
            ? $"Quiet now, until {ToDiscordTime(end)}."
            : $"Next quiet hours start {ToDiscordTime(quietHours.NextStartAfter(now)!.Value)}.";

    /// <summary>Writes a moment as Discord's timestamp, which shows its date and time.</summary>
    private static string ToDiscordTime(DateTimeOffset time) => $"<t:{time.ToUnixTimeSeconds()}:f>";

    /// <summary>Names some days of the week, such as "Mon to Thu, Sat".</summary>
    private static string DescribeDays(IReadOnlyCollection<DayOfWeek> days) =>
        string.Join(", ", GroupNeighbouringDays(days.Contains)
            .Where(group => group.Value)
            .Select(group => NameDays(group.Days)));

    /// <summary>Splits the week, from Monday, into runs of neighboring days that have the same value.</summary>
    private static List<(List<DayOfWeek> Days, T Value)> GroupNeighbouringDays<T>(Func<DayOfWeek, T> getValue)
    {
        List<(List<DayOfWeek> Days, T Value)> groups = [];

        foreach (var day in QuietHoursFormBuilder.Week)
        {
            var value = getValue(day);

            if (groups.Count > 0 && Equals(groups[^1].Value, value))
                groups[^1].Days.Add(day);
            else
                groups.Add(([day], value));
        }

        return groups;
    }

    /// <summary>Names a run of neighboring days: "Fri", "Sat, Sun" or "Mon to Thu".</summary>
    private static string NameDays(List<DayOfWeek> days)
    {
        var names = days.Select(day => day.ToString()[..3]).ToList();

        return names.Count > 2 ? $"{names[0]} to {names[^1]}" : string.Join(", ", names);
    }

    /// <summary>Puts how reminders repeat into words. The time between repeats is left out if there are none.</summary>
    private static string DescribeSnooze(SnoozeSettings snooze)
    {
        var interval = SnoozeFormBuilder.DescribeInterval(snooze.Interval);

        return snooze.Repeats switch
        {
            0 => "Off. Each reminder is sent once.",
            1 => $"Repeats once if you take no action, {interval} after the reminder.",
            _ => $"Repeats {snooze.Repeats} times if you take no action, {interval} apart."
        };
    }
}
