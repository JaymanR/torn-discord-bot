using TornDiscordBot.Models;
using static TornDiscordBot.Formatters.StatTableFormatter;

namespace TornDiscordBot.Tests.Formatters;

/// <summary>Tests for writing stats as a table of two columns.</summary>
public sealed class StatTableFormatterTests
{
    [Fact]
    public void Tables_LineTheValuesUpOnTheRight()
    {
        var tables = Write(Row("Networth", "$1,250,000"), Row("Mugged", "$5"));

        Assert.Equal(
            "```\n" +
            "Networth  $1,250,000\n" +
            "Mugged            $5\n" +
            "```",
            Assert.Single(tables));
    }

    [Fact]
    public void Tables_GiveEachHeadingItsOwnBlock_WithNothingIndented()
    {
        var tables = Write(
            Row("Elo", "1,500"),
            Group("Attacks", Row("Won", "7"), Row("Lost", "1")),
            Group("Defends", Row("Won", "3")));

        Assert.Equal(
            [
                "```\nElo  1,500\n```",
                "**Attacks**\n```\nWon      7\nLost     1\n```",
                "**Defends**\n```\nWon      3\n```"
            ],
            tables);
    }

    [Fact]
    public void Tables_ShareOneColumnOfValuesAcrossSections()
    {
        var sections = Tables(
            ("Money", [Row("Item market sales", "$1,319,887,634")]),
            ("Training", [Group("Used", Row("Xanax", "100"))]));

        Assert.Equal(["Money", "Training"], sections.Select(section => section.Heading));
        var money = Assert.Single(sections[0].Lines)!.Split('\n')[1];
        var used = Assert.Single(sections[1].Lines)!.Split('\n')[2];
        Assert.Equal(money.Length, used.Length);
        Assert.EndsWith("  100", used);
    }

    [Fact]
    public void Tables_EndTheColumnWithinTheWidestLine_LeavingOnlyALongerStatPastIt()
    {
        var tables = Write(
            Row("A name far too long for any phone", "$99,999,999,999"),
            Row("Speed", "100"));

        var lines = Assert.Single(tables)!.Split('\n');
        Assert.Equal("A name far too long for any phone  $99,999,999,999", lines[1]);
        Assert.Equal(33, lines[2].Length);
    }

    [Fact]
    public void Tables_LeaveOutWhatHasNoValue_AndHeadingsWithNothingUnderThem()
    {
        var tables = Write(Row("Elo", null), Group("Attacks", Row("Won", null)), Group("Defends", Row("Won", "1")));

        Assert.Equal(["**Defends**\n```\nWon  1\n```"], tables);
    }

    [Fact]
    public void Tables_PutNotesAfterTheColumnOfValues()
    {
        var tables = Write(Row("Strength", "+48,000", "(+2.4%)"), Row("Xanax", "3"), Row("Speed", "+5", ""));

        Assert.Equal(
            "```\n" +
            "Strength  +48,000 (+2.4%)\n" +
            "Xanax           3\n" +
            "Speed          +5\n" +
            "```",
            Assert.Single(tables));
    }

    [Fact]
    public void Tables_HaveNoLinesForASectionWithoutRows()
    {
        Assert.Empty(Write(null, null));
    }

    /// <summary>Writes rows as the only section, and gets its tables.</summary>
    private static IReadOnlyList<string?> Write(params StatRow?[] rows) =>
        Assert.Single(Tables(("Section", rows))).Lines;
}
