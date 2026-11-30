using NetCord;
using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Stats;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the replies showing a player's stats as they are now.</summary>
public sealed class StatsBuilderTests
{
    private const ulong UserId = 42;

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Summary_ShowsTheNumbersAsTheyAre()
    {
        var texts = Write(new()
        {
            [PersonalStats.Networth] = 1_250_000_000,
            [PersonalStats.BattleStats] = 6_048_000,
            [PersonalStats.Strength] = 2_000_000,
            [PersonalStats.Offenses] = 1064,
            [PersonalStats.AttacksWon] = 512,
            [PersonalStats.AttacksLost] = 30,
            [PersonalStats.DefendsWon] = 40,
            [PersonalStats.DefendsLost] = 0,
            [PersonalStats.Xanax] = 313,
            [PersonalStats.EnergyRefills] = 80,
            [PersonalStats.NerveRefills] = 1,
            [PersonalStats.CompanyAddiction] = 15,
            [PersonalStats.Overdoses] = 4
        });

        Assert.Equal(
            [
                $"## Stats\n-# <t:{Now.ToUnixTimeSeconds()}:f>",
                Box(
                    "Networth: $1,250,000,000", "Battle stats: 6,048,000", "Crimes: 1,064", "Attacks won: 512",
                    "Attacks lost: 30", "Defends won: 40", "Defends lost: 0", "Xanax: 313", "Energy refills: 80",
                    "Nerve refills: 1", "Company addiction: 15", "Overdoses: 4")
            ],
            texts);
    }

    [Fact]
    public void Detail_ShowsEveryStatUnderHeadings_LeavingOutEmptyPartsOfAGroup()
    {
        var texts = Write(
            new()
            {
                [PersonalStats.Networth] = 5_000,
                ["networth.wallet"] = 6_000,
                ["networth.bank"] = 0,
                ["networth.loans"] = -1_000,
                [PersonalStats.BattleStats] = 10,
                [PersonalStats.Strength] = 10,
                [PersonalStats.Offenses] = 12,
                ["crimes.offenses.theft"] = 12,
                ["crimes.offenses.fraud"] = 0,
                ["crimes.skills.arson"] = 3,
                [PersonalStats.TimePlayed] = 4_509_000,
                [PersonalStats.BountiesCollected] = 2,
                [PersonalStats.BountyRewards] = 750_000,
                [PersonalStats.RacesEntered] = 50,
                [PersonalStats.RacesWon] = 20,
                [PersonalStats.TimesJailed] = 5
            },
            isDetailed: true);

        Assert.Equal(
            [
                Section("Money",
                    Box("Networth: $5,000"), Group("Networth breakdown", "Wallet: $6,000", "Loans: -$1,000")),
                Section("Training", Box("Battle stats: 10", "Strength: 10")),
                Section("Crimes",
                    Box("Crimes: 12"), Group("By kind", "Theft: 12"), Group("Skills", "Arson: 3")),
                Section("Activity", Box(
                    "Time played: 52d 4h", "Bounties collected: 2", "Bounty rewards: $750,000", "Races entered: 50",
                    "Races won: 20")),
                Section("Mishaps", Box("Jailed: 5"))
            ],
            texts.Skip(1));
    }

    [Fact]
    public void Crimes_AreCountedForAPlayerOnTheOriginalCrimes()
    {
        var texts = Write(new() { [PersonalStats.BattleStats] = 1, [PersonalStats.OriginalCrimes] = 7 });

        Assert.Contains("Crimes: 7", texts[1]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrivateStats_AreLeftOutAnywhereButADirectMessage(bool isDetailed)
    {
        var stats = PersonalStats.All.Append(PersonalStats.CompanyAddiction).ToDictionary(stat => stat, _ => 5L);

        var components = Create(stats, isDetailed, includePrivate: false);

        var texts = GetTexts(Assert.Single(components));
        var all = string.Join("\n", texts);
        Assert.Contains("Networth", all);
        foreach (var hidden in new[] { "Battle stats", "Strength", "Work stats", "addiction", "Wallet", "Stock" })
            Assert.DoesNotContain(hidden, all);
        Assert.StartsWith("-# Private stats are left out here.", texts[^1]);
    }

    [Fact]
    public void ServerDetail_HeadsTheTrainingSectionAsItemsUsed()
    {
        var stats = new Dictionary<string, long>
        {
            [PersonalStats.BattleStats] = 10,
            [PersonalStats.Xanax] = 3
        };

        var texts = GetTexts(Assert.Single(Create(stats, isDetailed: true, includePrivate: false)));

        Assert.Contains(Section("Items used", Box("Xanax: 3")), texts);
        Assert.DoesNotContain("Training", string.Join("\n", texts));
    }

    [Fact]
    public void ADirectMessage_WarnsWhenTheKeyCannotReadPrivateStats()
    {
        var components = Create(new() { [PersonalStats.Networth] = 1 });

        Assert.Equal(2, components.Count);
        Assert.Contains(WarningBuilder.MissingStatsAccess.Title, GetTexts(components[1])[0]);
    }

    [Fact]
    public void AServerReply_DoesNotWarnAboutPrivateStats()
    {
        var components = Create(new() { [PersonalStats.Networth] = 1 }, includePrivate: false);

        Assert.Single(components);
    }

    [Fact]
    public void EveryStatAtOnce_FitsInOneMessage()
    {
        // Counts are 32-bit numbers in Torn's responses, while amounts of money can be far larger.
        var stats = PersonalStats.All.Append(PersonalStats.CompanyAddiction)
            .ToDictionary(stat => stat, stat => stat.StartsWith("networth.") ? 999_999_999_999_999L : int.MaxValue);

        var components = Create(stats, isDetailed: true);

        // Discord allows 4,000 characters of text in a message made of components.
        Assert.InRange(GetTexts(Assert.Single(components)).Sum(text => text.Length), 1, 4000);
    }

    [Fact]
    public void Detail_KeepsItsTablesNarrowEnoughForAPhone()
    {
        // Amounts just under ten billion for money, and in the millions for everything counted.
        var stats = PersonalStats.All.Append(PersonalStats.CompanyAddiction).ToDictionary(
            stat => stat,
            stat => stat.StartsWith("networth.") || stat == PersonalStats.ItemMarketRevenue
                ? 9_999_999_999L
                : 9_999_999L);

        var components = Create(stats, isDetailed: true);

        var lines = Assert.IsType<ComponentContainerProperties>(Assert.Single(components)).Components
            .OfType<TextDisplayProperties>()
            .SelectMany(text => text.Content.Split('\n'))
            .Where(line => !line.StartsWith('-')) // the time under the heading
            .ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.InRange(line.Length, 0, 33));
    }

    [Theory]
    [InlineData(TornKeyStatus.Invalid)]
    [InlineData(TornKeyStatus.Unavailable)]
    [InlineData(TornKeyStatus.Valid)]
    public void Create_SaysWhenTornSendsNoStats(TornKeyStatus status)
    {
        var components = StatsBuilder.Create(
            new PersonalStatsResult(status), UserId, Now, isDetailed: false, includePrivate: true);

        var text = Assert.IsType<TextDisplayProperties>(Assert.Single(components));
        Assert.Equal(StatsBuilder.UnavailableReply, text.Content);
    }

    [Fact]
    public void Create_WarnsWhenTheKeyCannotReadAnyStats()
    {
        var components = StatsBuilder.Create(
            new PersonalStatsResult(TornKeyStatus.AccessLevelTooLow), UserId, Now,
            isDetailed: false, includePrivate: false);

        Assert.Contains(WarningBuilder.MissingStatsAccess.Title, GetTexts(Assert.Single(components))[0]);
    }

    [Theory]
    [InlineData(false, true, "Show details", "stats-show-details:42")]
    [InlineData(false, false, "Show details", "stats-show-details:42")]
    [InlineData(true, true, "Show summary", "stats-show-summary:42")]
    [InlineData(true, false, "Show summary", "stats-show-summary:42")]
    public void Create_EndsWithAButtonThatSwitchesVersion_NamingWhoRanTheCommand(
        bool isDetailed, bool includePrivate, string label, string id)
    {
        var components = Create(new() { [PersonalStats.Networth] = 1 }, isDetailed, includePrivate);

        var box = Assert.IsType<ComponentContainerProperties>(components[0]);
        var row = Assert.IsType<ActionRowProperties>(box.Components.Last());
        var button = Assert.IsType<ButtonProperties>(Assert.Single(row.Components));
        Assert.Equal(label, button.Label);
        Assert.Equal(id, button.CustomId);
    }

    [Fact]
    public void Summary_HasAMenuForPickingWhatToCompareWith_NamingWhoRanTheCommand()
    {
        var menu = GetMenu(Create(new() { [PersonalStats.Networth] = 1 }));

        Assert.NotNull(menu);
        Assert.Equal("stats-compare:42", menu.CustomId);
        Assert.Equal(
            [
                "Current", "Compare with 1 day ago", "Compare with 1 week ago",
                "Compare with 1 month ago", "Compare with 3 months ago", "Compare with 1 year ago"
            ],
            menu.Options.Select(option => option.Label));
        Assert.Equal(
            [null, StatsPeriod.Day, StatsPeriod.Week, StatsPeriod.Month, StatsPeriod.ThreeMonths, StatsPeriod.Year],
            menu.Options.Select(option => StatsBuilder.ReadPeriod(option.Value)));
        Assert.Equal("Current", Assert.Single(menu.Options, option => option.Default).Label);
    }

    [Fact]
    public void Detail_HasNoMenu_AndIgnoresAComparison()
    {
        var stats = new Dictionary<string, long> { [PersonalStats.Networth] = 5_000_000 };
        var components = Create(stats, isDetailed: true, comparison: Compare(new() { [PersonalStats.Networth] = 1 }));

        Assert.Null(GetMenu(components));
        var texts = GetTexts(components[0]);
        Assert.DoesNotContain("Changes since", texts[0]);
        Assert.DoesNotContain("Then", texts[1]);
        Assert.Contains("Networth: $5,000,000", texts[1]);
        Assert.DoesNotContain("+", texts[1]);
    }

    [Fact]
    public void Comparison_ShowsWhatEachStatWas_WhatItIs_AndThePercentageItChangedBy()
    {
        var earlier = Now.AddDays(-7);
        var components = Create(
            new()
            {
                [PersonalStats.Networth] = 12_482_113_000,
                [PersonalStats.BattleStats] = 1_214_556_000,
                [PersonalStats.Offenses] = 41_220,
                [PersonalStats.AttacksWon] = 4512,
                [PersonalStats.AttacksLost] = 301,
                [PersonalStats.Xanax] = 388,
                [PersonalStats.CompanyAddiction] = 12,
                [PersonalStats.Overdoses] = 9
            },
            comparison: Compare(
                new()
                {
                    [PersonalStats.Networth] = 12_800_000_000,
                    [PersonalStats.BattleStats] = 1_166_345_670,
                    [PersonalStats.Offenses] = 40_580,
                    [PersonalStats.AttacksWon] = 4400,
                    [PersonalStats.AttacksLost] = 301,
                    [PersonalStats.Xanax] = 374
                },
                earlier));

        Assert.Equal(
            [
                $"## Stats\n-# <t:{Now.ToUnixTimeSeconds()}:f>\n-# Changes since <t:{earlier.ToUnixTimeSeconds()}:f>",
                // Torn keeps no history of addiction, and sent none for overdoses.
                """
                ```
                            Then      Now  Change
                Networth  $12.8b  $12.48b  -2.48%
                Battle     1.17b    1.21b  +4.13%
                Crimes    40,580   41,220  +1.58%
                Atk won    4,400    4,512  +2.55%
                Atk lost     301      301      0%
                Xanax        374      388  +3.74%
                Addiction      -       12       -
                Overdoses      -        9       -
                ```
                """.ReplaceLineEndings("\n")
            ],
            Assert.IsType<ComponentContainerProperties>(Assert.Single(components)).Components
                .OfType<TextDisplayProperties>()
                .Select(text => text.Content));
        Assert.Equal("Compare with 1 week ago", Assert.Single(GetMenu(components)!.Options, o => o.Default).Label);
    }

    [Theory]
    [InlineData(100, 100, "0%")]
    [InlineData(100_001, 100_000, "+0%")]
    [InlineData(1099, 1000, "+9.9%")]
    [InlineData(150, 100, "+50%")]
    [InlineData(50, 100, "-50%")]
    [InlineData(450, 100, "+350%")]
    [InlineData(5000, 100, "999%+")]
    [InlineData(5, 0, " -")]
    public void Comparison_WritesThePercentageToSuitItsSize(long now, long before, string expected)
    {
        var components = Create(
            new() { [PersonalStats.Xanax] = now },
            comparison: Compare(new() { [PersonalStats.Xanax] = before }));

        var row = GetTexts(components[0])[1].Split('\n')[2];
        Assert.EndsWith(expected, row);
    }

    [Fact]
    public void Comparison_CountsCrimesForAPlayerOnTheOriginalCrimes()
    {
        var components = Create(
            new() { [PersonalStats.OriginalCrimes] = 70 },
            comparison: Compare(new() { [PersonalStats.OriginalCrimes] = 60 }));

        Assert.Matches(@"Crimes +60 +70 +\+16\.7%", GetTexts(components[0])[1].Replace(": ", "  "));
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(999_949L)]
    [InlineData(500_000_000_000L)]
    public void Comparison_KeepsItsTableNarrowEnoughForAPhone(long before)
    {
        // Counts just short of being written in millions, and networth in the hundreds of billions.
        var current = PersonalStats.All.Append(PersonalStats.CompanyAddiction).ToDictionary(
            stat => stat,
            stat => stat == PersonalStats.Networth ? 123_450_000_000L : 999_949L);
        var earlier = current.ToDictionary(
            stat => stat.Key,
            stat => stat.Key == PersonalStats.Networth ? Math.Max(before, 234_560_000_000L) : before);

        var components = Create(current, comparison: Compare(earlier));

        var lines = Assert.IsType<ComponentContainerProperties>(Assert.Single(components)).Components
            .OfType<TextDisplayProperties>()
            .SelectMany(text => text.Content.Split('\n'))
            .Where(line => !line.StartsWith('#') && !line.StartsWith('-'))
            .ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, line => Assert.InRange(line.Length, 0, 33));
    }

    [Fact]
    public void ComparedStats_AreTheSummarysThatTornSentNow_AndHasHistoryFor()
    {
        var current = PersonalStats.All
            .Except([PersonalStats.OriginalCrimes])
            .Append(PersonalStats.CompanyAddiction)
            .ToDictionary(stat => stat, _ => 1L);

        var inDirectMessage = StatsBuilder.GetComparedStats(current, includePrivate: true);
        var inServer = StatsBuilder.GetComparedStats(current, includePrivate: false);

        Assert.Equal(12, inDirectMessage.Count);
        Assert.All(inDirectMessage, stat => Assert.Contains(stat, PersonalStats.All));
        Assert.DoesNotContain(PersonalStats.CompanyAddiction, inDirectMessage);
        Assert.Equal(inDirectMessage.Except([PersonalStats.BattleStats]), inServer);
    }

    [Theory]
    [InlineData(TornKeyStatus.Valid, "from then")]
    [InlineData(TornKeyStatus.Unavailable, "Try again")]
    [InlineData(TornKeyStatus.Invalid, "Try again")]
    public void NoComparisonReply_PrivatelySaysWhy(TornKeyStatus status, string expected)
    {
        var reply = StatsBuilder.CreateNoComparisonReply(status);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains(expected, reply.Content);
    }

    [Fact]
    public void NoComparisonReply_WarnsWhenTheKeyCannotReadTheStats()
    {
        var reply = StatsBuilder.CreateNoComparisonReply(TornKeyStatus.AccessLevelTooLow);

        Assert.Equal(MessageFlags.Ephemeral | MessageFlags.IsComponentsV2, reply.Flags);
        Assert.Contains(
            WarningBuilder.MissingStatsAccess.Title, GetTexts(Assert.Single(reply.Components!))[0]);
    }

    [Fact]
    public void NotOwnerReply_IsPrivate()
    {
        var reply = StatsBuilder.CreateNotOwnerReply();

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/stats", reply.Content);
    }

    [Fact]
    public void NotRegisteredReply_IsPrivate()
    {
        var reply = StatsBuilder.CreateNotRegisteredReply();

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/register", reply.Content);
    }

    /// <summary>Creates a reply in a direct message and gets the pieces of text about the stats, in order.</summary>
    private static List<string> Write(Dictionary<string, long> stats, bool isDetailed = false) =>
        GetTexts(Create(stats, isDetailed)[0]);

    /// <summary>Creates the reply for stats that Torn sent.</summary>
    private static IReadOnlyList<IMessageComponentProperties> Create(
        Dictionary<string, long> stats, bool isDetailed = false, bool includePrivate = true,
        StatsComparison? comparison = null) =>
        StatsBuilder.Create(
            new PersonalStatsResult(TornKeyStatus.Valid, stats), UserId, Now, isDetailed, includePrivate, comparison);

    /// <summary>Compares with stats from a week ago, or from the given time.</summary>
    private static StatsComparison Compare(Dictionary<string, long> earlier, DateTimeOffset? takenAt = null) =>
        new(StatsPeriod.Week, new StatsSnapshot(takenAt ?? Now.AddDays(-7), earlier));

    /// <summary>Gets the menu under the stats, if there is one.</summary>
    private static StringMenuProperties? GetMenu(IReadOnlyList<IMessageComponentProperties> reply) =>
        Assert.IsType<ComponentContainerProperties>(reply[0]).Components
            .OfType<StringMenuProperties>()
            .SingleOrDefault();

    private static string Section(string heading, params string[] tables) =>
        DailyReportBuilderTests.Section(heading, tables);

    private static string Box(params string[] rows) => DailyReportBuilderTests.Box(rows);

    private static string Group(string heading, params string[] rows) =>
        DailyReportBuilderTests.Group(heading, rows);

    /// <summary>Gets a box's pieces of text as <see cref="DailyReportBuilderTests.GetTexts"/> does.</summary>
    private static List<string> GetTexts(IMessageComponentProperties box) =>
        DailyReportBuilderTests.GetTexts([box]);
}
