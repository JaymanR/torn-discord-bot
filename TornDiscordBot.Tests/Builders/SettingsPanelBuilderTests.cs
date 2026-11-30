using NetCord;
using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the settings panel and the description of changes made from it.</summary>
public sealed class SettingsPanelBuilderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero); // a Thursday

    [Theory]
    [InlineData(0, 15, "Off. Each reminder is sent once.")]
    [InlineData(1, 15, "Repeats once if you take no action, 15 minutes after the reminder.")]
    [InlineData(1, 60, "Repeats once if you take no action, 1 hour after the reminder.")]
    [InlineData(3, 30, "Repeats 3 times if you take no action, 30 minutes apart.")]
    [InlineData(5, 120, "Repeats 5 times if you take no action, 2 hours apart.")]
    public void Panel_SaysHowRemindersRepeat(int repeats, int minutes, string expected)
    {
        var contents = GetContents(new SnoozeSettings(repeats, TimeSpan.FromMinutes(minutes)));

        var section = GetSection(contents, SettingsPanelBuilder.ChangeSnoozeButtonId);
        Assert.Equal($"**Snooze**\n{expected}", GetText(section));
    }

    [Fact]
    public void Panel_HasAButtonThatChangesSnooze()
    {
        var section = GetSection(GetContents(), SettingsPanelBuilder.ChangeSnoozeButtonId);

        var button = Assert.IsType<ButtonProperties>(section.Accessory);
        Assert.Equal(SettingsPanelBuilder.ChangeSnoozeButtonId, button.CustomId);
        Assert.Equal("Change snooze", button.Label);
    }

    [Fact]
    public void Panel_ShowsANoticeUnderTheSettings()
    {
        var contents = GetContents(notice: "No changes.");

        Assert.Equal("-# No changes.", Assert.IsType<TextDisplayProperties>(contents[^1]).Content);
    }

    [Fact]
    public void CreateReply_IsPrivate()
    {
        var reply = SettingsPanelBuilder.CreateReply(
            SnoozeSettings.Default, QuietHours.Default, AddictionThreshold.Default,
            new DailyReportSettings(IsOn: false), Now);

        Assert.Equal(MessageFlags.Ephemeral | MessageFlags.IsComponentsV2, reply.Flags);
    }

    [Fact]
    public void DescribeSnoozeChange_SaysWhatTheSettingsWere()
    {
        var after = new SnoozeSettings(3, TimeSpan.FromMinutes(30));

        var description = SettingsPanelBuilder.DescribeSnoozeChange(SnoozeSettings.Default, after);

        Assert.Equal("Saved. Before: Repeats once if you take no action, 15 minutes after the reminder.", description);
    }

    [Theory]
    [InlineData(1, 15, 15)]
    [InlineData(0, 15, 30)] // without repeats, the time between them makes no difference
    public void DescribeSnoozeChange_SaysWhenNothingChanged(int repeats, int minutesBefore, int minutesAfter)
    {
        var description = SettingsPanelBuilder.DescribeSnoozeChange(
            new SnoozeSettings(repeats, TimeSpan.FromMinutes(minutesBefore)),
            new SnoozeSettings(repeats, TimeSpan.FromMinutes(minutesAfter)));

        Assert.Equal("No changes.", description);
    }

    [Fact]
    public void Panel_SaysWhenThereAreNoQuietHours()
    {
        var contents = GetContents();

        var section = GetSection(contents, SettingsPanelBuilder.SetQuietHoursButtonId);
        Assert.Equal("**Quiet hours**\nOff. Reminders arrive at any time.", GetText(section));
        Assert.Empty(contents.OfType<ActionRowProperties>());
    }

    [Fact]
    public void Panel_ListsTheWeek_WithMatchingNeighbouringDaysTogether()
    {
        var quietHours = new QuietHours("America/New_York", [])
            .WithDays(
                [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday],
                new TimeOnly(23, 0), new TimeOnly(7, 0))
            .WithDays([DayOfWeek.Saturday, DayOfWeek.Sunday], new TimeOnly(1, 0), new TimeOnly(9, 0));

        var contents = GetContents(quietHours: quietHours);

        var section = GetSection(contents, SettingsPanelBuilder.SetQuietHoursButtonId);
        Assert.Equal("**Quiet hours**\nTimes are in US Eastern (New York).", GetText(section));
        Assert.Contains(
            "**Mon to Thu**  23:00 – 07:00\n**Fri**  None\n**Sat, Sun**  01:00 – 09:00",
            contents.OfType<TextDisplayProperties>().Select(text => text.Content));
        var row = Assert.Single(contents.OfType<ActionRowProperties>());
        var button = Assert.IsType<ButtonProperties>(Assert.Single(row.Components!));
        Assert.Equal(SettingsPanelBuilder.ClearQuietHoursButtonId, button.CustomId);
    }

    [Theory]
    [InlineData(11, 13, "-# Quiet now, until <t:{0}:f>.")]
    [InlineData(13, 15, "-# Next quiet hours start <t:{0}:f>.")]
    public void Panel_SaysWhenQuietHoursEndOrNextStart(int from, int until, string expected)
    {
        var quietHours = QuietHours.Default.WithDays(
            [DayOfWeek.Thursday], new TimeOnly(from, 0), new TimeOnly(until, 0));

        var contents = GetContents(quietHours: quietHours);

        var moment = new DateTimeOffset(2026, 1, 1, 13, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        Assert.Contains(
            string.Format(expected, moment),
            contents.OfType<TextDisplayProperties>().Select(text => text.Content));
    }

    [Fact]
    public void DescribeQuietHoursChange_NamesTheDaysSetAndCleared_AndTheEarlierTimeZone()
    {
        var before = QuietHours.Default.WithDays(
            [DayOfWeek.Saturday, DayOfWeek.Sunday], new TimeOnly(1, 0), new TimeOnly(9, 0));
        var after = before
                .WithoutDays([DayOfWeek.Saturday, DayOfWeek.Sunday])
                .WithDays(
                    [DayOfWeek.Wednesday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Friday],
                    new TimeOnly(23, 0), new TimeOnly(7, 0))
            with { TimeZoneId = "Europe/London" };

        var description = SettingsPanelBuilder.DescribeQuietHoursChange(before, after);

        Assert.Equal(
            "Saved. Set Mon to Wed, Fri. Cleared Sat, Sun. Time zone was Torn time (UTC).", description);
    }

    [Fact]
    public void DescribeQuietHoursChange_SaysWhenNothingChanged()
    {
        var before = QuietHours.Default.WithDays(
            [DayOfWeek.Monday], new TimeOnly(23, 0), new TimeOnly(7, 0));
        var after = before.WithDays([DayOfWeek.Monday], new TimeOnly(23, 0), new TimeOnly(7, 0));

        var description = SettingsPanelBuilder.DescribeQuietHoursChange(before, after);

        Assert.Equal("No changes.", description);
    }

    [Fact]
    public void Panel_ShowsTheAddictionThreshold_WithAButtonThatChangesIt()
    {
        var contents = GetContents(addictionThreshold: 15);

        var section = GetSection(contents, SettingsPanelBuilder.ChangeAddictionThresholdButtonId);
        Assert.Equal(
            "**Company addiction**\nThe alert is sent when your addiction reaches 15, then daily until it drops " +
            "below. Snooze doesn't apply. Turn it on with `/reminders`.",
            GetText(section));
    }

    [Theory]
    [InlineData(10, 10, "No changes.")]
    [InlineData(10, 15, "Saved. The threshold was 10.")]
    public void DescribeAddictionThresholdChange_SaysWhatChanged(int before, int after, string expected)
    {
        Assert.Equal(expected, SettingsPanelBuilder.DescribeAddictionThresholdChange(before, after));
    }

    [Theory]
    [InlineData(false, SettingsPanelBuilder.TurnOnDailyReportButtonId, "Turn on", "**Daily report**\nOff.")]
    [InlineData(true, SettingsPanelBuilder.TurnOffDailyReportButtonId, "Turn off", "**Daily report**\nOn, summary.")]
    public void Panel_SaysWhetherTheDailyReportIsOn_WithAButtonThatSwitchesIt(
        bool isOn, string buttonId, string label, string start)
    {
        var contents = GetContents(isDailyReportOn: isOn);

        var section = GetSection(contents, buttonId);
        Assert.Equal(label, Assert.IsType<ButtonProperties>(section.Accessory).Label);
        Assert.StartsWith(start, GetText(section));
    }

    [Fact]
    public void Panel_OffersToChangeTheDetail_WhileTheDailyReportIsOn()
    {
        var contents = GetContents(isDailyReportOn: true, isDailyReportDetailed: true);

        Assert.StartsWith(
            "**Daily report**\nOn, detailed.",
            GetText(GetSection(contents, SettingsPanelBuilder.TurnOffDailyReportButtonId)));
        var row = Assert.Single(contents.OfType<ActionRowProperties>());
        var button = Assert.IsType<ButtonProperties>(Assert.Single(row.Components!));
        Assert.Equal(SettingsPanelBuilder.ChangeDailyReportDetailButtonId, button.CustomId);
    }

    [Theory]
    [InlineData(false, false, "No changes.")]
    [InlineData(false, true, "Saved. You'll get the detailed report.")]
    [InlineData(true, false, "Saved. You'll get the summary.")]
    public void DescribeDailyReportDetailChange_SaysWhatChanged(bool before, bool after, string expected)
    {
        Assert.Equal(expected, SettingsPanelBuilder.DescribeDailyReportDetailChange(before, after));
    }

    [Fact]
    public void Panel_ShowsWarningsInBoxesUnderIt()
    {
        var components = SettingsPanelBuilder.CreateComponents(
            SnoozeSettings.Default, QuietHours.Default, AddictionThreshold.Default,
            new DailyReportSettings(IsOn: true), Now,
            warnings: [DailyReportBuilder.MissingStatsAccessWarning]);

        Assert.Equal(2, components.Count);
        var box = Assert.IsType<ComponentContainerProperties>(components[1]);
        Assert.Contains(
            DailyReportBuilder.MissingStatsAccessWarning.Title,
            box.Components!.OfType<TextDisplayProperties>().Single().Content);
    }

    private static List<IComponentContainerComponentProperties> GetContents(
        SnoozeSettings? snooze = null, QuietHours? quietHours = null, string? notice = null,
        int addictionThreshold = AddictionThreshold.Default, bool isDailyReportOn = false,
        bool isDailyReportDetailed = false)
    {
        var dailyReport = new DailyReportSettings(isDailyReportOn, isDailyReportDetailed);
        var components = SettingsPanelBuilder.CreateComponents(
            snooze ?? SnoozeSettings.Default, quietHours ?? QuietHours.Default, addictionThreshold, dailyReport,
            Now, notice);

        return Assert.IsType<ComponentContainerProperties>(Assert.Single(components)).Components!.ToList();
    }

    /// <summary>Gets the section of the panel that has the given button.</summary>
    private static ComponentSectionProperties GetSection(
        List<IComponentContainerComponentProperties> contents, string buttonId) =>
        Assert.Single(contents.OfType<ComponentSectionProperties>(),
            section => Assert.IsType<ButtonProperties>(section.Accessory).CustomId == buttonId);

    private static string GetText(ComponentSectionProperties section) =>
        Assert.IsType<TextDisplayProperties>(Assert.Single(section.Components!)).Content;
}
