using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;
using static TornDiscordBot.Formatters.StatFormatter;

namespace TornDiscordBot.Builders;

/// <summary>Builds the replies to a user who asked for their stats as Torn reports them now.</summary>
public static class StatsBuilder
{
    /// <summary>What's said when Torn didn't send any stats, unless the key's access is the reason.</summary>
    public const string UnavailableReply =
        "I couldn't get your stats from Torn. Try again in a moment, or run `/verify-key` to check your key.";

    /// <summary>Creates a private reply telling a user who isn't registered to register first.</summary>
    public static InteractionMessageProperties CreateNotRegisteredReply() => new()
    {
        Content = "Link your Torn API key with `/register` first, then run `/stats`.",
        Flags = MessageFlags.Ephemeral
    };

    /// <summary>
    /// Creates the contents of the reply: either a summary of a few lines or every stat, under headings. If Torn sent
    /// no stats, it says what's wrong instead.
    /// </summary>
    /// <param name="result">What Torn said when asked for the stats.</param>
    /// <param name="now">When Torn was asked.</param>
    /// <param name="isDetailed">Whether to include every stat instead of a summary.</param>
    /// <param name="includePrivate">
    /// Whether to include battle stats and the other <see cref="PersonalStats.Private"/> stats.
    /// </param>
    public static IReadOnlyList<IMessageComponentProperties> Create(
        PersonalStatsResult result, DateTimeOffset now, bool isDetailed, bool includePrivate)
    {
        if (result.Stats is null)
            return ReplyBuilder.CreateComponents(result.TornKeyStatus == TornKeyStatus.AccessLevelTooLow
                ? new Reply(Text: null, [WarningBuilder.MissingStatsAccess])
                : new Reply(UnavailableReply, []));

        var all = new StatsSnapshot(now, result.Stats);
        var stats = includePrivate ? all : all.Without(PersonalStats.Private);

        (string? Heading, IReadOnlyList<string?> Lines)[] sections = isDetailed
            ?
            [
                ("💰 Money", DescribeMoney(stats)),
                ("💪 Training", DescribeTraining(stats)),
                ("🔫 Crimes", DescribeCrimes(stats)),
                ("⚔️ Combat", DescribeCombat(stats)),
                ("🎯 Activity", DescribeActivity(stats)),
                ("🚑 Mishaps", DescribeMishaps(stats))
            ]
            : [(null, DescribeSummary(stats))];

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties($"## Stats\n-# {ToDiscordTime(now)}"),
            .. ReplyBuilder.CreateSections(sections)
        ];

        if (!includePrivate)
            contents.Add(new TextDisplayProperties(
                "-# Private stats are left out here. Use `/stats` in a direct message with me to see them."));

        List<IMessageComponentProperties> components = [new ComponentContainerProperties(contents)];

        if (includePrivate && result.IsMissingAccess)
            components.AddRange(ReplyBuilder.CreateComponents(
                new Reply(Text: null, [WarningBuilder.MissingStatsAccess])));

        return components;
    }

    /// <summary>
    /// Writes the summary, a line for each thing most worth knowing: networth, battle stats, crimes, fights, what was
    /// used to train, and addiction and overdoses.
    /// </summary>
    private static IReadOnlyList<string?> DescribeSummary(StatsSnapshot stats) =>
    [
        Prefix("💰", DescribeNetworth(stats)),
        Prefix("💪", DescribeBattleStats(stats)),
        Prefix("🔫", DescribeCrimeCount(stats)),
        Prefix("⚔️", DescribeAttacks(stats)),
        Prefix("🛡️", DescribeDefends(stats)),
        Prefix("💊", Join(
            DescribeXanax(stats),
            DescribeEnergyRefills(stats),
            DescribeNerveRefills(stats))),
        Prefix("🚑", Join(DescribeCompanyAddiction(stats), DescribeOverdoses(stats)))
    ];

    /// <summary>Writes the lines about networth and money made.</summary>
    private static IReadOnlyList<string?> DescribeMoney(StatsSnapshot stats) =>
    [
        DescribeNetworth(stats),
        DescribeEach(stats, PersonalStats.NetworthParts, FullMoney),
        Join(
            Show(stats, PersonalStats.MoneyMugged, amount => $"Mugged {FullMoney(amount)}"),
            Show(stats, PersonalStats.BazaarProfit, amount => $"Bazaar profit {FullMoney(amount)}"),
            Show(stats, PersonalStats.ItemMarketRevenue, amount => $"Item market sales {FullMoney(amount)}"),
            Show(stats, PersonalStats.StockProfit, amount => $"Stock profit {FullMoney(amount)}"))
    ];

    /// <summary>Writes the lines about stats and what has been used to train.</summary>
    private static IReadOnlyList<string?> DescribeTraining(StatsSnapshot stats) =>
    [
        DescribeBattleStats(stats),
        Join(
            Show(stats, PersonalStats.Strength, value => $"Strength {Number(value)}"),
            Show(stats, PersonalStats.Defense, value => $"Defense {Number(value)}"),
            Show(stats, PersonalStats.Speed, value => $"Speed {Number(value)}"),
            Show(stats, PersonalStats.Dexterity, value => $"Dexterity {Number(value)}")),
        Prefix("Work stats:", Join(
            Show(stats, PersonalStats.ManualLabor, value => $"Manual labor {Number(value)}"),
            Show(stats, PersonalStats.Intelligence, value => $"Intelligence {Number(value)}"),
            Show(stats, PersonalStats.Endurance, value => $"Endurance {Number(value)}"))),
        Prefix("Used:", Join(
            DescribeXanax(stats),
            DescribeEnergyRefills(stats),
            DescribeNerveRefills(stats),
            Show(stats, PersonalStats.EnergyDrinks, count => Count(count, "energy drink")),
            Show(stats, PersonalStats.Candy, count => $"{Number(count)} candy"),
            Show(stats, PersonalStats.Boosters, count => Count(count, "booster")),
            Show(stats, PersonalStats.StatEnhancers, count => Count(count, "stat enhancer")),
            Show(stats, PersonalStats.TrainsReceived, count => Count(count, "company train"))))
    ];

    /// <summary>Writes the lines about crimes and crime skills.</summary>
    private static IReadOnlyList<string?> DescribeCrimes(StatsSnapshot stats) =>
    [
        DescribeCrimeCount(stats),
        Prefix("By kind:", DescribeEach(stats, PersonalStats.CrimeTypes, Number)),
        Prefix("Skills:", DescribeEach(stats, PersonalStats.CrimeSkills, Number))
    ];

    /// <summary>Writes the lines about fights.</summary>
    private static IReadOnlyList<string?> DescribeCombat(StatsSnapshot stats) =>
    [
        DescribeAttacks(stats),
        DescribeDefends(stats),
        Join(
            Show(stats, PersonalStats.Elo, elo => $"Elo {Number(elo)}"),
            Show(stats, PersonalStats.Respect, respect => $"Respect {Number(respect)}"),
            Show(stats, PersonalStats.RankedWarHits, count => $"Ranked war hits {Number(count)}"))
    ];

    /// <summary>Writes the lines about everything else the player has done.</summary>
    private static IReadOnlyList<string?> DescribeActivity(StatsSnapshot stats) =>
    [
        Join(
            Show(stats, PersonalStats.TimePlayed,
                seconds => $"Time played {Duration(TimeSpan.FromSeconds(seconds))}"),
            Show(stats, PersonalStats.ActivityStreak, days => $"Activity streak {Count(days, "day")}")),
        Join(
            Show(stats, PersonalStats.Busts, count => $"Busts {Number(count)}"),
            Show(stats, PersonalStats.Revives, count => $"Revives {Number(count)}"),
            Show(stats, PersonalStats.BountiesCollected, count =>
                $"Bounties collected {Number(count)}{InBrackets(stats, PersonalStats.BountyRewards)}"),
            Show(stats, PersonalStats.Missions, count => $"Missions {Number(count)}"),
            Show(stats, PersonalStats.MissionCredits, count => $"Mission credits {Number(count)}"),
            Show(stats, PersonalStats.RacesEntered, count =>
                $"Races {Number(stats.Get(PersonalStats.RacesWon) ?? 0)} won of {Number(count)}"),
            Show(stats, PersonalStats.Trips, count => $"Trips {Number(count)}"),
            Show(stats, PersonalStats.ItemsBoughtAbroad, count => $"Items bought abroad {Number(count)}"))
    ];

    /// <summary>Writes the lines about company addiction and what has gone wrong.</summary>
    private static IReadOnlyList<string?> DescribeMishaps(StatsSnapshot stats) =>
    [
        DescribeCompanyAddiction(stats),
        Join(
            DescribeOverdoses(stats),
            Show(stats, PersonalStats.Rehabs, count =>
                $"Rehabs {Number(count)}{InBrackets(stats, PersonalStats.RehabFees)}"),
            Show(stats, PersonalStats.TimesHospitalized, count => $"Hospitalized {Number(count)}"),
            Show(stats, PersonalStats.TimesJailed, count => $"Jailed {Number(count)}"))
    ];

    private static string? DescribeNetworth(StatsSnapshot stats) =>
        Show(stats, PersonalStats.Networth, total => $"Networth **{FullMoney(total)}**");

    private static string? DescribeBattleStats(StatsSnapshot stats) =>
        Show(stats, PersonalStats.BattleStats, total => $"Battle stats **{Number(total)}**");

    /// <summary>Writes how many crimes have been committed, on whichever version of crimes the player is on.</summary>
    private static string? DescribeCrimeCount(StatsSnapshot stats) =>
        (stats.Get(PersonalStats.Offenses) ?? stats.Get(PersonalStats.OriginalCrimes)) is { } total
            ? $"Crimes **{Number(total)}**"
            : null;

    private static string? DescribeAttacks(StatsSnapshot stats) => Prefix("Attacks:", Join(
        Show(stats, PersonalStats.AttacksWon, count => $"{Number(count)} won"),
        Show(stats, PersonalStats.AttacksLost, count => $"{Number(count)} lost"),
        Show(stats, PersonalStats.AttackAssists, count => Count(count, "assist"))));

    private static string? DescribeDefends(StatsSnapshot stats) => Prefix("Defends:", Join(
        Show(stats, PersonalStats.DefendsWon, count => $"{Number(count)} won"),
        Show(stats, PersonalStats.DefendsLost, count => $"{Number(count)} lost")));

    private static string? DescribeXanax(StatsSnapshot stats) =>
        Show(stats, PersonalStats.Xanax, count => $"{Number(count)} Xanax");

    private static string? DescribeEnergyRefills(StatsSnapshot stats) =>
        Show(stats, PersonalStats.EnergyRefills, count => Count(count, "energy refill"));

    private static string? DescribeNerveRefills(StatsSnapshot stats) =>
        Show(stats, PersonalStats.NerveRefills, count => Count(count, "nerve refill"));

    private static string? DescribeCompanyAddiction(StatsSnapshot stats) =>
        Show(stats, PersonalStats.CompanyAddiction, points => $"Company addiction {Number(points)}");

    private static string? DescribeOverdoses(StatsSnapshot stats) =>
        Show(stats, PersonalStats.Overdoses, count => $"Overdoses {Number(count)}");

    /// <summary>Writes about a stat if Torn sent it.</summary>
    private static string? Show(StatsSnapshot stats, string stat, Func<long, string> write) =>
        stats.Get(stat) is { } value ? write(value) : null;

    /// <summary>Writes each stat of a group on one line, leaving out those at zero.</summary>
    private static string? DescribeEach(
        StatsSnapshot stats, IReadOnlyList<(string Path, string Label)> group, Func<long, string> write) =>
        Join(
        [
            .. group.Select(item => stats.Get(item.Path) is { } value and not 0
                ? $"{item.Label} {write(value)}"
                : null)
        ]);

    /// <summary>Writes an amount of money in brackets, or nothing if there isn't any.</summary>
    private static string InBrackets(StatsSnapshot stats, string stat) =>
        stats.Get(stat) is { } amount and > 0 ? $" ({FullMoney(amount)})" : "";
}
