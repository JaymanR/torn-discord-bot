using System.Text.RegularExpressions;
using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the daily report.</summary>
public sealed class DailyReportBuilderTests
{
    private static readonly DateTimeOffset From = new(2026, 1, 1, 0, 5, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(1);

    private const ulong UserId = 42;

    [Fact]
    public void Report_StartsWithThePeriodItCovers()
    {
        var texts = Write(new() { [PersonalStats.BattleStats] = 1 }, new() { [PersonalStats.BattleStats] = 1 });

        Assert.Equal(
            $"## Daily report\n-# <t:{From.ToUnixTimeSeconds()}:f> to <t:{To.ToUnixTimeSeconds()}:f>", texts[0]);
    }

    [Fact]
    public void Report_ShowsTheNetworthChange_AndThePartsThatChangedMost()
    {
        var texts = Write(
            new()
            {
                [PersonalStats.Networth] = 1_237_600_000,
                ["networth.wallet"] = 1_000_000,
                ["networth.inventory"] = 5_000_000,
                ["networth.stock_market"] = 20_000_000,
                ["networth.bank"] = 100,
                ["networth.points"] = 50
            },
            new()
            {
                [PersonalStats.Networth] = 1_250_000_000,
                ["networth.wallet"] = 500_000,
                ["networth.inventory"] = 8_300_000,
                ["networth.stock_market"] = 29_100_000,
                ["networth.bank"] = 200,
                ["networth.points"] = 50
            });

        Assert.Contains(
            Section("Money",
                Box("Networth: $1.25b", "Networth change: +$12.4m"),
                Group("Biggest changes", "Stocks: +$9.1m", "Inventory: +$3.3m", "Wallet: -$500k")),
            texts);
    }

    [Theory]
    [InlineData(0, "$0", "$0")]
    [InlineData(950, "$950", "+$950")]
    [InlineData(1_500, "$1.5k", "+$1.5k")]
    [InlineData(999_999, "$1m", "+$1m")]
    [InlineData(-2_340_000_000, "-$2.34b", "-$2.34b")]
    public void Report_ShortensMoney(long latest, string total, string change)
    {
        var texts = Write(new() { [PersonalStats.Networth] = 0 }, new() { [PersonalStats.Networth] = latest });

        Assert.Contains(Section("Money", Box($"Networth: {total}", $"Networth change: {change}")), texts);
    }

    [Fact]
    public void Report_ShowsStatGainsWithPercentages_AndWhatWasUsed()
    {
        var texts = Write(
            new()
            {
                [PersonalStats.BattleStats] = 6_000_000,
                [PersonalStats.Strength] = 2_000_000,
                [PersonalStats.Defense] = 4_000_000,
                [PersonalStats.ManualLabor] = 100,
                [PersonalStats.Xanax] = 10,
                [PersonalStats.EnergyRefills] = 4,
                [PersonalStats.EnergyDrinks] = 7
            },
            new()
            {
                [PersonalStats.BattleStats] = 6_048_000,
                [PersonalStats.Strength] = 2_048_000,
                [PersonalStats.Defense] = 4_000_000,
                [PersonalStats.ManualLabor] = 110,
                [PersonalStats.Xanax] = 13,
                [PersonalStats.EnergyRefills] = 5,
                [PersonalStats.EnergyDrinks] = 9
            });

        Assert.Contains(
            Section("Training",
                Box("Battle stats: +48,000 (+0.8%)", "Strength: +48,000 (+2.4%)"),
                Group("Work stats", "Manual labor: +10"),
                Group("Used", "Xanax: 3", "Energy refills: 1", "Energy drinks: 2")),
            texts);
    }

    [Fact]
    public void Report_CountsCrimes_AndNamesTheKindsAndSkillsThatRoseMost()
    {
        var texts = Write(
            new()
            {
                [PersonalStats.Offenses] = 1000,
                ["crimes.offenses.theft"] = 500,
                ["crimes.offenses.fraud"] = 200,
                ["crimes.offenses.cybercrime"] = 50,
                ["crimes.skills.bootlegging"] = 40
            },
            new()
            {
                [PersonalStats.Offenses] = 1064,
                ["crimes.offenses.theft"] = 520,
                ["crimes.offenses.fraud"] = 230,
                ["crimes.offenses.cybercrime"] = 64,
                ["crimes.skills.bootlegging"] = 42
            });

        Assert.Contains(
            Section("Crimes",
                Box("Crimes: 64"),
                Group("By kind", "Fraud: 30", "Theft: 20", "Cybercrime: 14"),
                Group("Skill gains", "Bootlegging: +2")),
            texts);
    }

    [Fact]
    public void Report_CountsCrimesForAPlayerOnTheOriginalCrimes()
    {
        var texts = Write(
            new() { [PersonalStats.OriginalCrimes] = 10 }, new() { [PersonalStats.OriginalCrimes] = 11 });

        Assert.Contains(Section("Crimes", Box("Crimes: 1")), texts);
    }

    [Fact]
    public void Report_ShowsFights_Activity_AndMishaps()
    {
        string[] stats =
        [
            PersonalStats.AttacksWon, PersonalStats.AttacksLost, PersonalStats.DefendsLost, PersonalStats.TimePlayed,
            PersonalStats.BountiesCollected, PersonalStats.BountyRewards, PersonalStats.Overdoses
        ];
        var previous = stats.ToDictionary(stat => stat, _ => 0L);
        previous[PersonalStats.Elo] = 1500;
        previous[PersonalStats.ActivityStreak] = 24;
        var latest = new Dictionary<string, long>
        {
            [PersonalStats.AttacksWon] = 7,
            [PersonalStats.AttacksLost] = 1,
            [PersonalStats.DefendsLost] = 3,
            [PersonalStats.TimePlayed] = 12_000,
            [PersonalStats.BountiesCollected] = 1,
            [PersonalStats.BountyRewards] = 500_000,
            [PersonalStats.Overdoses] = 1,
            [PersonalStats.Elo] = 1488,
            [PersonalStats.ActivityStreak] = 25
        };

        var texts = Write(previous, latest);

        Assert.Contains(
            Section("Combat",
                Box("Elo: -12"), Group("Attacks", "Won: 7", "Lost: 1"), Group("Defends", "Lost: 3")),
            texts);
        Assert.Contains(
            Section("Activity", Box(
                "Time played: 3h 20m", "Activity streak: 25 days", "Bounties collected: 1", "Bounty rewards: $500k")),
            texts);
        Assert.Contains(Section("Mishaps", Box("Overdoses: 1")), texts);
    }

    [Theory]
    [InlineData(12L, 15L, "Company addiction: 15 (+3)")]
    [InlineData(15L, 15L, "Company addiction: 15")]
    [InlineData(15L, 0L, "Company addiction: 0 (-15)")]
    [InlineData(null, 4L, "Company addiction: 4")]
    public void Report_ShowsCompanyAddiction_AndHowItChanged(long? before, long after, string expected)
    {
        var previous = new Dictionary<string, long> { [PersonalStats.BattleStats] = 1 };
        if (before is { } points) previous[PersonalStats.CompanyAddiction] = points;
        var latest = new Dictionary<string, long>
        {
            [PersonalStats.BattleStats] = 1,
            [PersonalStats.CompanyAddiction] = after
        };

        var texts = Write(previous, latest);

        Assert.Contains(Section("Mishaps", Box(expected)), texts);
    }

    [Theory]
    [InlineData(0L, 0L)]
    [InlineData(5L, null)]
    public void Report_LeavesCompanyAddictionOut_WhenThereIsNothingToShow(long before, long? after)
    {
        var previous = new Dictionary<string, long>
        {
            [PersonalStats.BattleStats] = 1,
            [PersonalStats.CompanyAddiction] = before
        };
        var latest = new Dictionary<string, long> { [PersonalStats.BattleStats] = 1 };
        if (after is { } points) latest[PersonalStats.CompanyAddiction] = points;

        var texts = Write(previous, latest);

        Assert.Equal("Nothing changed.", texts[^1]);
    }

    [Fact]
    public void Report_SaysWhenNothingChanged()
    {
        var stats = new Dictionary<string, long>
        {
            [PersonalStats.BattleStats] = 100,
            [PersonalStats.ActivityStreak] = 3
        };

        var texts = Write(stats, stats);

        Assert.Equal("Nothing changed.", texts[^1]);
        Assert.Equal(2, texts.Count);
    }

    [Fact]
    public void Report_SaysWhenTheKeyCannotReadPrivateStats()
    {
        var texts = Write(new() { [PersonalStats.Networth] = 1 }, new() { [PersonalStats.Networth] = 2 });

        Assert.StartsWith("-# Your API key can't read your private stats.", texts[^1]);
    }

    [Fact]
    public void PrivateStats_CoverEveryStatThatTornDoesNotShowToEveryone()
    {
        var privatePrefixes = new[] { "battle_stats.", "jobs.stats.", "investments.", "networth." };
        var expected = PersonalStats.All
            .Where(stat => stat != PersonalStats.Networth && privatePrefixes.Any(stat.StartsWith))
            .Append(PersonalStats.CompanyAddiction);

        Assert.Equal(expected.Order(), PersonalStats.Private.Order());
    }

    [Fact]
    public void Summary_HasOneTableWithARowForEachThingWorthKnowingDayToDay()
    {
        string[] counted =
        [
            PersonalStats.Networth, PersonalStats.Offenses, PersonalStats.AttacksWon, PersonalStats.DefendsLost,
            PersonalStats.Xanax, PersonalStats.EnergyRefills, PersonalStats.Overdoses
        ];
        var previous = counted.ToDictionary(stat => stat, _ => 0L);
        var latest = counted.ToDictionary(stat => stat, _ => 1L);
        previous[PersonalStats.BattleStats] = 1000;
        latest[PersonalStats.BattleStats] = 1010;
        previous[PersonalStats.CompanyAddiction] = 4;
        latest[PersonalStats.CompanyAddiction] = 6;

        var texts = Write(previous, latest, isDetailed: false);

        Assert.Equal(2, texts.Count); // the heading and the summary
        Assert.Equal(
            Box(
                "Networth: $1", "Networth change: +$1", "Battle stats: +10 (+1%)", "Crimes: 1", "Attacks won: 1",
                "Defends lost: 1", "Xanax: 1", "Energy refills: 1", "Company addiction: 6 (+2)", "Overdoses: 1"),
            texts[1]);
    }

    [Fact]
    public void Summary_LeavesOutTheDetail()
    {
        string[] detail =
        [
            "networth.wallet", PersonalStats.Strength, PersonalStats.ManualLabor, "crimes.offenses.theft",
            "crimes.skills.arson", PersonalStats.Elo, PersonalStats.TimePlayed, PersonalStats.TimesJailed
        ];
        var previous = detail.ToDictionary(stat => stat, _ => 0L);
        var latest = detail.ToDictionary(stat => stat, _ => 5L);
        previous[PersonalStats.BattleStats] = latest[PersonalStats.BattleStats] = 1;

        var texts = Write(previous, latest, isDetailed: false);

        Assert.Equal("Nothing changed.", texts[^1]);
    }

    [Theory]
    [InlineData(false, "Show details", "report-show-details")]
    [InlineData(true, "Show summary", "report-show-summary")]
    public void Report_EndsWithAButtonThatSwitchesVersion_NamingWhoseReportItIs(
        bool isDetailed, string label, string id)
    {
        var stats = new Dictionary<string, long>();

        var button = GetButton(DailyReportBuilder.Create(
            UserId, new StatsSnapshot(From, stats), new StatsSnapshot(To, stats), isDetailed));

        Assert.Equal(label, button.Label);
        Assert.Equal($"{id}:42:{To.ToUnixTimeMilliseconds()}", button.CustomId);
    }

    /// <summary>Gets the button at the end of a report.</summary>
    internal static ButtonProperties GetButton(IEnumerable<IMessageComponentProperties> report)
    {
        var container = Assert.IsType<ComponentContainerProperties>(Assert.Single(report));
        var row = Assert.IsType<ActionRowProperties>(container.Components.Last());

        return Assert.IsType<ButtonProperties>(Assert.Single(row.Components));
    }

    /// <summary>Creates a report between two sets of stats and gets its pieces of text, in order.</summary>
    private static List<string> Write(Dictionary<string, long> previous, Dictionary<string, long> latest)
    {
        return Write(previous, latest, isDetailed: true);
    }

    /// <summary>Creates either version of a report between two sets of stats and gets its pieces of text.</summary>
    private static List<string> Write(
        Dictionary<string, long> previous, Dictionary<string, long> latest, bool isDetailed) =>
        GetTexts(DailyReportBuilder.Create(
            UserId, new StatsSnapshot(From, previous), new StatsSnapshot(To, latest), isDetailed));

    /// <summary>A section under its heading, written the way <see cref="GetTexts"/> gets it.</summary>
    internal static string Section(string heading, params string[] tables) =>
        $"**{heading}**\n{string.Join("\n", tables)}";

    /// <summary>A table's rows in their code block.</summary>
    internal static string Box(params string[] rows) => $"```\n{string.Join("\n", rows)}\n```";

    /// <summary>A table under a heading of its own.</summary>
    internal static string Group(string heading, params string[] rows) => $"**{heading}**\n{Box(rows)}";

    /// <summary>
    /// Gets a report's pieces of text, in order. The spaces that line up a table's columns are written as a colon, so
    /// that tests of what a report says don't depend on how wide the columns are.
    /// </summary>
    internal static List<string> GetTexts(IEnumerable<IMessageComponentProperties> report)
    {
        var container = Assert.IsType<ComponentContainerProperties>(Assert.Single(report));

        return container.Components
            .OfType<TextDisplayProperties>()
            .Select(text => Regex.Replace(text.Content, @"(?<=\S) {2,}(?=\S)", ": "))
            .ToList();
    }
}
