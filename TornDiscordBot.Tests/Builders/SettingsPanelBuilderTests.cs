using NetCord;
using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the settings panel and the description of changes made from it.</summary>
public sealed class SettingsPanelBuilderTests
{
    [Theory]
    [InlineData(0, 15, "Off. Each reminder is sent once.")]
    [InlineData(1, 15, "Repeats once if you take no action, 15 minutes after the reminder.")]
    [InlineData(1, 60, "Repeats once if you take no action, 1 hour after the reminder.")]
    [InlineData(3, 30, "Repeats 3 times if you take no action, 30 minutes apart.")]
    [InlineData(5, 120, "Repeats 5 times if you take no action, 2 hours apart.")]
    public void Panel_SaysHowRemindersRepeat(int repeats, int minutes, string expected)
    {
        var contents = GetContents(new SnoozeSettings(repeats, TimeSpan.FromMinutes(minutes)));

        var section = Assert.Single(contents.OfType<ComponentSectionProperties>());
        var text = Assert.IsType<TextDisplayProperties>(Assert.Single(section.Components!));
        Assert.Equal($"**Snooze**\n{expected}", text.Content);
    }

    [Fact]
    public void Panel_HasAButtonThatChangesSnooze()
    {
        var section = Assert.Single(GetContents(SnoozeSettings.Default).OfType<ComponentSectionProperties>());

        var button = Assert.IsType<ButtonProperties>(section.Accessory);
        Assert.Equal(SettingsPanelBuilder.ChangeSnoozeButtonId, button.CustomId);
        Assert.Equal("Change snooze", button.Label);
    }

    [Fact]
    public void Panel_ShowsANoticeUnderTheSettings()
    {
        var contents = GetContents(SnoozeSettings.Default, "No changes.");

        Assert.Equal("-# No changes.", Assert.IsType<TextDisplayProperties>(contents[^1]).Content);
    }

    [Fact]
    public void CreateReply_IsPrivate()
    {
        var reply = SettingsPanelBuilder.CreateReply(SnoozeSettings.Default);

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

    private static List<IComponentContainerComponentProperties> GetContents(
        SnoozeSettings snooze, string? notice = null)
    {
        var components = SettingsPanelBuilder.CreateComponents(snooze, notice);

        return Assert.IsType<ComponentContainerProperties>(Assert.Single(components)).Components!.ToList();
    }
}
