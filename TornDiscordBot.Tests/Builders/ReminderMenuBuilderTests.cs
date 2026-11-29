using TornDiscordBot.Builders;
using TornDiscordBot.Entities;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the reminder menu and the message shown with it.</summary>
public sealed class ReminderMenuBuilderTests
{
    [Fact]
    public void CreateMenu_OffersEveryReminderType()
    {
        var menu = ReminderMenuBuilder.CreateMenu([]);

        Assert.Equal(
            Enum.GetValues<ReminderType>().Select(type => type.ToString()),
            menu.Options.Select(option => option.Value));
    }

    [Theory]
    [InlineData(ReminderType.DrugCooldown)]
    [InlineData(ReminderType.BoosterCooldown)]
    [InlineData(ReminderType.EnergyFull)]
    [InlineData(ReminderType.NerveFull)]
    public void CreateMenu_SelectsOnlyRemindersThatAreOn(ReminderType on)
    {
        var menu = ReminderMenuBuilder.CreateMenu([on]);

        var selected = Assert.Single(menu.Options, option => option.Default);
        Assert.Equal(on.ToString(), selected.Value);
    }

    [Fact]
    public void CreateMenu_SelectsNothing_WhenNoRemindersAreOn()
    {
        Assert.DoesNotContain(ReminderMenuBuilder.CreateMenu([]).Options, option => option.Default);
    }

    [Fact]
    public void CreateMenu_AllowsSelectingNothing()
    {
        Assert.Equal(0, ReminderMenuBuilder.CreateMenu([]).MinValues);
    }

    [Fact]
    public void Summarize_NamesTheRemindersOnAndHowTheyAreSent()
    {
        var summary = ReminderMenuBuilder.Summarize([ReminderType.DrugCooldown]);

        Assert.Contains("Drug cooldown", summary);
        Assert.Contains("direct message", summary);
    }

    [Fact]
    public void Summarize_SaysWhenNoRemindersAreOn()
    {
        Assert.StartsWith("You have no reminders on.", ReminderMenuBuilder.Summarize([]));
    }
}
