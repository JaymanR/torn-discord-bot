using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the form for choosing how reminders repeat.</summary>
public sealed class SnoozeFormBuilderTests
{
    [Fact]
    public void CreateForm_OffersTheChoices()
    {
        var (repeats, intervals) = GetChoices(SnoozeSettings.Default);

        Assert.Equal(["Never", "Once", "2 times", "3 times", "5 times"], repeats.Select(option => option.Label));
        Assert.Equal(["0", "1", "2", "3", "5"], repeats.Select(option => option.Value));
        Assert.Equal(
            ["5 minutes", "15 minutes", "30 minutes", "1 hour", "2 hours"],
            intervals.Select(option => option.Label));
        Assert.Equal(["5", "15", "30", "60", "120"], intervals.Select(option => option.Value));
    }

    [Theory]
    [InlineData(1, 15)]
    [InlineData(0, 5)]
    [InlineData(5, 120)]
    public void CreateForm_SelectsTheCurrentSettings(int repeats, int minutes)
    {
        var (repeatOptions, intervalOptions) =
            GetChoices(new SnoozeSettings(repeats, TimeSpan.FromMinutes(minutes)));

        Assert.Equal(repeats.ToString(), Assert.Single(repeatOptions, option => option.Default).Value);
        Assert.Equal(minutes.ToString(), Assert.Single(intervalOptions, option => option.Default).Value);
    }

    private static (List<RadioGroupOptionProperties> Repeats, List<RadioGroupOptionProperties> Intervals)
        GetChoices(SnoozeSettings current)
    {
        var radios = SnoozeFormBuilder.CreateForm(current).Components!
            .Select(component => Assert.IsType<LabelProperties>(component).Component)
            .Select(component => Assert.IsType<RadioGroupProperties>(component))
            .ToDictionary(group => group.CustomId, group => group.Options!.ToList());

        return (radios[SnoozeFormBuilder.RepeatsId], radios[SnoozeFormBuilder.IntervalId]);
    }
}
