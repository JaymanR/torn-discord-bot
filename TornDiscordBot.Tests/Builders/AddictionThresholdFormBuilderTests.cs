using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the addiction threshold form and for reading what is typed in it.</summary>
public sealed class AddictionThresholdFormBuilderTests
{
    [Fact]
    public void CreateForm_IsFilledInWithTheCurrentThreshold()
    {
        var form = AddictionThresholdFormBuilder.CreateForm(15);

        var label = Assert.IsType<LabelProperties>(Assert.Single(form.Components!));
        var input = Assert.IsType<TextInputProperties>(label.Component);
        Assert.Equal("15", input.Value);
        Assert.Equal(3, input.MaxLength);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData(" 10 ", 10)]
    [InlineData("100", 100)]
    public void TryParse_ReadsAWholeNumberInRange(string text, int expected)
    {
        Assert.True(AddictionThreshold.TryParse(text, out var threshold));
        Assert.Equal(expected, threshold);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("101")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("ten")]
    [InlineData("")]
    public void TryParse_RejectsAnythingElse(string text)
    {
        Assert.False(AddictionThreshold.TryParse(text, out _));
    }
}
