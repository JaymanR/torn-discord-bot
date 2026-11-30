using NetCord;
using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the daily report and the messages about turning it on.</summary>
public sealed class DailyReportBuilderTests
{
    private static readonly DateTimeOffset From = new(2026, 1, 1, 0, 5, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(1);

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
            "**💰 Money**\n" +
            "Networth **+$12.4m**, now $1.25b\n" +
            "Biggest changes: Stocks +$9.1m, Inventory +$3.3m, Wallet -$500k",
            texts);
    }

    [Theory]
    [InlineData(0, "Networth unchanged at $0")]
    [InlineData(950, "Networth **+$950**, now $950")]
    [InlineData(1_500, "Networth **+$1.5k**, now $1.5k")]
    [InlineData(999_999, "Networth **+$1m**, now $1m")]
    [InlineData(-2_340_000_000, "Networth **-$2.34b**, now -$2.34b")]
    public void Report_ShortensMoney(long latest, string expected)
    {
        var texts = Write(new() { [PersonalStats.Networth] = 0 }, new() { [PersonalStats.Networth] = latest });

        Assert.Contains($"**💰 Money**\n{expected}", texts);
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
            "**💪 Training**\n" +
            "Battle stats **+48,000** (+0.8%)\n" +
            "Strength +48,000 (+2.4%)\n" +
            "Work stats: Manual labor +10\n" +
            "Used: 3 Xanax · 1 energy refill · 2 energy drinks",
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
            "**🔫 Crimes**\n" +
            "**64** crimes: Fraud 30 · Theft 20 · Cybercrime 14\n" +
            "Skill gains: Bootlegging +2",
            texts);
    }

    [Fact]
    public void Report_CountsCrimesForAPlayerOnTheOriginalCrimes()
    {
        var texts = Write(
            new() { [PersonalStats.OriginalCrimes] = 10 }, new() { [PersonalStats.OriginalCrimes] = 11 });

        Assert.Contains("**🔫 Crimes**\n**1** crime", texts);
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

        Assert.Contains("**⚔️ Combat**\nAttacks: 7 won · 1 lost\nDefends: 3 lost\nElo -12", texts);
        Assert.Contains(
            "**🎯 Activity**\nTime played 3h 20m · Activity streak 25 days\nBounties collected 1 ($500k)", texts);
        Assert.Contains("**🚑 Mishaps**\nOverdoses 1", texts);
    }

    [Theory]
    [InlineData(12L, 15L, "Company addiction 15 (+3)")]
    [InlineData(15L, 15L, "Company addiction 15")]
    [InlineData(15L, 0L, "Company addiction 0 (-15)")]
    [InlineData(null, 4L, "Company addiction 4")]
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

        Assert.Contains($"**🚑 Mishaps**\n{expected}", texts);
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

    [Theory]
    [InlineData(TornKeyStatus.Valid, "Daily report on.")]
    [InlineData(TornKeyStatus.Unavailable, "Daily report on. I couldn't reach Torn, so I'll try again shortly.")]
    public void DescribeStart_SaysWhetherTornCouldBeReached(TornKeyStatus status, string expected)
    {
        Assert.Equal(expected, DailyReportBuilder.DescribeStart(new DailyReportStart(status)));
    }

    [Theory]
    [InlineData(TornKeyStatus.Valid, false, false, new string[0])]
    [InlineData(TornKeyStatus.Valid, true, false, new[] { "Your API key can't read all your stats" })]
    [InlineData(TornKeyStatus.Invalid, false, false, new[] { "Your daily report won't arrive" })]
    [InlineData(TornKeyStatus.Valid, false, true, new[] { "I couldn't send you a direct message" })]
    public void CreateStartWarnings_WarnsAboutWhatWouldStopTheReport(
        TornKeyStatus status, bool isMissingAccess, bool isBlocked, string[] expected)
    {
        var warnings = DailyReportBuilder.CreateStartWarnings(
            new DailyReportStart(status, isMissingAccess, isBlocked));

        Assert.Equal(expected, warnings.Select(warning => warning.Title));
    }

    [Fact]
    public void LatestReply_IsVisibleToOthers_AndLeavesPrivateStatsOutOfAServer()
    {
        var reply = DailyReportBuilder.CreateLatestReply(
            isRegistered: true, ReportWithPrivateStats(), isDetailed: true, isDirectMessage: false);

        Assert.Equal(MessageFlags.IsComponentsV2, reply.Flags);
        var texts = GetTexts(reply.Components!);
        var all = string.Join("\n", texts);
        Assert.Contains("Networth **+$1k**", all);
        Assert.Contains("**1** crime", all);
        Assert.DoesNotContain("Battle stats", all);
        Assert.DoesNotContain("Strength", all);
        Assert.DoesNotContain("Work stats", all);
        Assert.DoesNotContain("Stock", all);
        Assert.DoesNotContain("Wallet", all);
        Assert.DoesNotContain("addiction", all);
        Assert.StartsWith("-# Private stats are left out here.", texts[^1]);
    }

    [Fact]
    public void LatestReply_HasThePrivateStats_InADirectMessage()
    {
        var reply = DailyReportBuilder.CreateLatestReply(
            isRegistered: true, ReportWithPrivateStats(), isDetailed: true, isDirectMessage: true);

        Assert.Equal(MessageFlags.IsComponentsV2, reply.Flags);
        var all = string.Join("\n", GetTexts(reply.Components!));
        Assert.Contains("Battle stats", all);
        Assert.Contains("Strength", all);
        Assert.Contains("Work stats", all);
        Assert.Contains("Stock profit", all);
        Assert.Contains("Wallet", all);
        Assert.Contains("Company addiction", all);
        Assert.DoesNotContain("Private stats are left out", all);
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
    public void LatestReply_TellsAnUnregisteredUserToRegister()
    {
        var reply = DailyReportBuilder.CreateLatestReply(
            isRegistered: false, report: null, isDetailed: false, isDirectMessage: false);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/register", reply.Content);
    }

    [Fact]
    public void LatestReply_SaysWhenTheReportIsOff()
    {
        var reply = DailyReportBuilder.CreateLatestReply(
            isRegistered: true, report: null, isDetailed: false, isDirectMessage: false);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/settings", reply.Content);
    }

    [Fact]
    public void LatestReply_SaysWhenThereIsNoReportYet()
    {
        var report = new DailyReport
        {
            LatestSnapshot = new StatsSnapshot(From, new Dictionary<string, long>())
        };

        var reply = DailyReportBuilder.CreateLatestReply(
            isRegistered: true, report, isDetailed: false, isDirectMessage: true);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.StartsWith("There's no report yet.", reply.Content);
    }

    [Fact]
    public void Summary_HasOneLineForEachThingWorthKnowingDayToDay()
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
            "💰 Networth **+$1**, now $1\n" +
            "💪 Battle stats **+10** (+1%)\n" +
            "🔫 **1** crime\n" +
            "⚔️ Attacks: 1 won\n" +
            "🛡️ Defends: 1 lost\n" +
            "💊 1 Xanax · 1 energy refill\n" +
            "🚑 Company addiction 6 (+2) · Overdoses 1",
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

    [Fact]
    public void Summary_LeavesPrivateStatsOutOfAServer()
    {
        var reply = DailyReportBuilder.CreateLatestReply(
            isRegistered: true, ReportWithPrivateStats(), isDetailed: false, isDirectMessage: false);

        var all = string.Join("\n", GetTexts(reply.Components!));
        Assert.Contains("Networth", all);
        Assert.DoesNotContain("Battle stats", all);
        Assert.DoesNotContain("addiction", all);
    }

    /// <summary>A report in which public and private stats have all gone up.</summary>
    private static DailyReport ReportWithPrivateStats()
    {
        string[] stats =
        [
            PersonalStats.Networth, PersonalStats.Offenses, PersonalStats.BattleStats, PersonalStats.Strength,
            PersonalStats.ManualLabor, PersonalStats.StockProfit, PersonalStats.CompanyAddiction, "networth.wallet"
        ];

        return new DailyReport
        {
            PreviousSnapshot = new StatsSnapshot(From, stats.ToDictionary(stat => stat, _ => 0L)),
            LatestSnapshot = new StatsSnapshot(To, stats.ToDictionary(
                stat => stat, stat => stat == PersonalStats.Offenses ? 1L : 1000L))
        };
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
            new StatsSnapshot(From, previous), new StatsSnapshot(To, latest), isDetailed));

    /// <summary>Gets a report's pieces of text, in order.</summary>
    private static List<string> GetTexts(IEnumerable<IMessageComponentProperties> report)
    {
        var container = Assert.IsType<ComponentContainerProperties>(Assert.Single(report));

        return container.Components.OfType<TextDisplayProperties>().Select(text => text.Content).ToList();
    }
}
