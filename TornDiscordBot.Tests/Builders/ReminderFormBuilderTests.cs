using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the reminder form and the description of changes made with it.</summary>
public sealed class ReminderFormBuilderTests
{
    [Fact]
    public void CreateForm_OffersEveryReminderType()
    {
        var checkboxes = GetCheckboxes([]);

        Assert.Equal(
            Enum.GetValues<ReminderType>().Select(type => type.ToString()),
            checkboxes.Options!.Select(option => option.Value));
    }

    [Theory]
    [InlineData(ReminderType.DrugCooldown)]
    [InlineData(ReminderType.BoosterCooldown)]
    [InlineData(ReminderType.EnergyFull)]
    [InlineData(ReminderType.NerveFull)]
    [InlineData(ReminderType.CompanyAddiction)]
    public void CreateForm_TicksOnlyRemindersThatAreOn(ReminderType on)
    {
        var checkboxes = GetCheckboxes([on]);

        var ticked = Assert.Single(checkboxes.Options!, option => option.Default);
        Assert.Equal(on.ToString(), ticked.Value);
    }

    [Fact]
    public void CreateForm_AllowsUntickingEverything()
    {
        var checkboxes = GetCheckboxes([]);

        Assert.DoesNotContain(checkboxes.Options!, option => option.Default);
        Assert.Equal(0, checkboxes.MinValues);
        Assert.False(checkboxes.Required);
    }

    [Fact]
    public void DescribeChanges_ListsWhatWasTurnedOnAndOffAndWhatStayedOn()
    {
        var description = ReminderFormBuilder.DescribeChanges(
            before: [ReminderType.DrugCooldown, ReminderType.BoosterCooldown],
            after: [ReminderType.EnergyFull, ReminderType.DrugCooldown]);

        Assert.Equal("Turned on: Energy full\nTurned off: Booster cooldown\nStill on: Drug cooldown", description);
    }

    [Fact]
    public void DescribeChanges_ListsOnlyWhatApplies_InTheFormsOrder()
    {
        var description = ReminderFormBuilder.DescribeChanges(
            before: [], after: [ReminderType.NerveFull, ReminderType.DrugCooldown]);

        Assert.Equal("Turned on: Drug cooldown, Nerve full", description);
    }

    [Fact]
    public void DescribeChanges_SaysWhenNothingChanged()
    {
        var description = ReminderFormBuilder.DescribeChanges(
            before: [ReminderType.DrugCooldown], after: [ReminderType.DrugCooldown]);

        Assert.Equal("No changes.\nStill on: Drug cooldown", description);
    }

    [Fact]
    public void DescribeChanges_SaysWhenNothingChangedAndNoRemindersAreOn()
    {
        var description = ReminderFormBuilder.DescribeChanges(before: [], after: []);

        Assert.Equal("No changes. You have no reminders on.", description);
    }

    private static CheckboxGroupProperties GetCheckboxes(IReadOnlyCollection<ReminderType> enabled)
    {
        var label = Assert.IsType<LabelProperties>(Assert.Single(ReminderFormBuilder.CreateForm(enabled).Components!));

        return Assert.IsType<CheckboxGroupProperties>(label.Component);
    }
}
