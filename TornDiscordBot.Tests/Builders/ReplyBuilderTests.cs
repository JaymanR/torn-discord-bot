using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for replies with warnings in them.</summary>
public sealed class ReplyBuilderTests
{
    private static readonly Warning Plain = new("Something is wrong", "Here's what to do.", []);

    [Fact]
    public void CreateComponents_PutsEachWarningInItsOwnColoredBox_UnderTheText()
    {
        var components = ReplyBuilder.CreateComponents(new Reply("Saved.", [Plain, Plain]));

        Assert.Equal(3, components.Count);
        Assert.Equal("Saved.", Assert.IsType<TextDisplayProperties>(components[0]).Content);
        Assert.All(components.Skip(1), component =>
            Assert.NotNull(Assert.IsType<ComponentContainerProperties>(component).AccentColor));
    }

    [Fact]
    public void CreateComponents_TitlesTheWarningInBold()
    {
        var components = ReplyBuilder.CreateComponents(new Reply(Text: null, [Plain]));

        var box = Assert.IsType<ComponentContainerProperties>(Assert.Single(components));
        var text = Assert.IsType<TextDisplayProperties>(Assert.Single(box.Components));
        Assert.Equal("**⚠️ Something is wrong**\nHere's what to do.", text.Content);
    }

    [Fact]
    public void CreateComponents_ShowsAWarningsLinksAsButtons()
    {
        var warning = Plain with
        {
            Links =
            [
                new MessageLink("Help", "https://example.com/help"),
                new MessageLink("More", "https://example.com")
            ]
        };

        var components = ReplyBuilder.CreateComponents(new Reply(Text: null, [warning]));

        var box = Assert.IsType<ComponentContainerProperties>(Assert.Single(components));
        var row = Assert.IsType<ActionRowProperties>(box.Components.Last());
        var buttons = row.Components.Select(Assert.IsType<LinkButtonProperties>);
        Assert.Equal(
            [("Help", "https://example.com/help"), ("More", "https://example.com")],
            buttons.Select(button => (button.Label!, button.Url)));
    }

    [Fact]
    public void CreateComponents_IsOnlyTheText_WithoutWarnings()
    {
        var components = ReplyBuilder.CreateComponents(new Reply("Saved.", []));

        Assert.IsType<TextDisplayProperties>(Assert.Single(components));
    }
}
