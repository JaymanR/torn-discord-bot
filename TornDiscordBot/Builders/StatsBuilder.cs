using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;
using static TornDiscordBot.Formatters.StatFormatter;
using static TornDiscordBot.Formatters.StatTableFormatter;

namespace TornDiscordBot.Builders;

/// <summary>Builds the replies to a user who asked for their stats as Torn reports them now.</summary>
public static class StatsBuilder
{
    /// <summary>
    /// The start of the ID Discord sends back when the button that shows every stat is pressed. The rest names the
    /// user who ran the command.
    /// </summary>
    public const string ShowDetailsButtonId = "stats-show-details";

    /// <summary>
    /// The start of the ID Discord sends back when the button that goes back to the summary is pressed. The rest names
    /// the user who ran the command.
    /// </summary>
    public const string ShowSummaryButtonId = "stats-show-summary";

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
    /// Creates a private reply telling a user that only the person who ran the command can use its button.
    /// </summary>
    public static InteractionMessageProperties CreateNotOwnerReply() => new()
    {
        Content = "Only the person who ran this can change it. Run `/stats` to see your own.",
        Flags = MessageFlags.Ephemeral
    };

    /// <summary>
    /// Creates the contents of the reply: either a summary of a few lines or every stat, under headings, with a button
    /// that switches to the other. If Torn sent no stats, it says what's wrong instead.
    /// </summary>
    /// <param name="result">What Torn said when asked for the stats.</param>
    /// <param name="userId">The user who ran the command, and so can use the button.</param>
    /// <param name="now">When Torn was asked.</param>
    /// <param name="isDetailed">Whether to include every stat instead of a summary.</param>
    /// <param name="includePrivate">
    /// Whether to include battle stats and the other <see cref="PersonalStats.Private"/> stats.
    /// </param>
    public static IReadOnlyList<IMessageComponentProperties> Create(
        PersonalStatsResult result, ulong userId, DateTimeOffset now, bool isDetailed, bool includePrivate)
    {
        if (result.Stats is null)
            return ReplyBuilder.CreateComponents(result.TornKeyStatus == TornKeyStatus.AccessLevelTooLow
                ? new Reply(Text: null, [WarningBuilder.MissingStatsAccess])
                : new Reply(UnavailableReply, []));

        var all = new StatsSnapshot(now, result.Stats);
        var stats = includePrivate ? all : all.Without(PersonalStats.Private);

        (string? Heading, IReadOnlyList<string?> Lines)[] sections = isDetailed
            ? Tables(
                ("Money", DescribeMoney(stats)),
                ("Training", DescribeTraining(stats)),
                ("Crimes", DescribeCrimes(stats)),
                ("Combat", DescribeCombat(stats)),
                ("Activity", DescribeActivity(stats)),
                ("Mishaps", DescribeMishaps(stats)))
            : [(null, DescribeSummary(stats))];

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties($"## Stats\n-# {ToDiscordTime(now)}"),
            .. ReplyBuilder.CreateSections(sections)
        ];

        if (!includePrivate)
            contents.Add(new TextDisplayProperties(
                "-# Private stats are left out here. Use `/stats` in a direct message with me to see them."));

        contents.Add(new ActionRowProperties([CreateSwitchButton(userId, isDetailed)]));

        List<IMessageComponentProperties> components = [new ComponentContainerProperties(contents)];

        if (includePrivate && result.IsMissingAccess)
            components.AddRange(ReplyBuilder.CreateComponents(
                new Reply(Text: null, [WarningBuilder.MissingStatsAccess])));

        return components;
    }

    /// <summary>Creates the button that switches from the version shown to the other one.</summary>
    private static ButtonProperties CreateSwitchButton(ulong userId, bool isDetailed)
    {
        var (id, label) = isDetailed
            ? (ShowSummaryButtonId, "Show summary")
            : (ShowDetailsButtonId, "Show details");

        return new ButtonProperties($"{id}:{userId}", label, ButtonStyle.Secondary);
    }

    /// <summary>
    /// Writes the summary, a line for each thing most worth knowing: networth, battle stats, crimes, fights, what was
    /// used to train, and addiction and overdoses.
    /// </summary>
    private static IReadOnlyList<string?> DescribeSummary(StatsSnapshot stats) =>
    [
        Prefix("💰", Prefix("Networth", DescribeNetworthTotal(stats))),
        Prefix("💪", Prefix("Battle stats", DescribeBattleStatsTotal(stats))),
        Prefix("🔫", Prefix("Crimes", DescribeCrimeTotal(stats))),
        Prefix("⚔️", DescribeAttacks(stats)),
        Prefix("🛡️", DescribeDefends(stats)),
        Prefix("💊", Join(
            DescribeXanax(stats),
            DescribeEnergyRefills(stats),
            DescribeNerveRefills(stats))),
        Prefix("🚑", Join(
            Show(stats, PersonalStats.CompanyAddiction, points => $"Company addiction {Number(points)}"),
            DescribeOverdoses(stats)))
    ];

    /// <summary>Gets the rows about networth and money made.</summary>
    private static IReadOnlyList<StatRow?> DescribeMoney(StatsSnapshot stats) =>
    [
        Row("Networth", Show(stats, PersonalStats.Networth, FullMoney)),
        Row("Mugged", Show(stats, PersonalStats.MoneyMugged, FullMoney)),
        Row("Bazaar profit", Show(stats, PersonalStats.BazaarProfit, FullMoney)),
        Row("Item market sales", Show(stats, PersonalStats.ItemMarketRevenue, FullMoney)),
        Row("Stock profit", Show(stats, PersonalStats.StockProfit, FullMoney)),
        Group("Networth breakdown", DescribeEach(stats, PersonalStats.NetworthParts, FullMoney))
    ];

    /// <summary>Gets the rows about stats and what has been used to train.</summary>
    private static IReadOnlyList<StatRow?> DescribeTraining(StatsSnapshot stats) =>
    [
        Row("Battle stats", Show(stats, PersonalStats.BattleStats, Number)),
        Row("Strength", Show(stats, PersonalStats.Strength, Number)),
        Row("Defense", Show(stats, PersonalStats.Defense, Number)),
        Row("Speed", Show(stats, PersonalStats.Speed, Number)),
        Row("Dexterity", Show(stats, PersonalStats.Dexterity, Number)),
        Group("Work stats",
            Row("Manual labor", Show(stats, PersonalStats.ManualLabor, Number)),
            Row("Intelligence", Show(stats, PersonalStats.Intelligence, Number)),
            Row("Endurance", Show(stats, PersonalStats.Endurance, Number))),
        Group("Used",
            Row("Xanax", Show(stats, PersonalStats.Xanax, Number)),
            Row("Energy refills", Show(stats, PersonalStats.EnergyRefills, Number)),
            Row("Nerve refills", Show(stats, PersonalStats.NerveRefills, Number)),
            Row("Energy drinks", Show(stats, PersonalStats.EnergyDrinks, Number)),
            Row("Candy", Show(stats, PersonalStats.Candy, Number)),
            Row("Boosters", Show(stats, PersonalStats.Boosters, Number)),
            Row("Stat enhancers", Show(stats, PersonalStats.StatEnhancers, Number)),
            Row("Company trains", Show(stats, PersonalStats.TrainsReceived, Number)))
    ];

    /// <summary>Gets the rows about crimes and crime skills.</summary>
    private static IReadOnlyList<StatRow?> DescribeCrimes(StatsSnapshot stats) =>
    [
        Row("Crimes", CountCrimes(stats) is { } total ? Number(total) : null),
        Group("By kind", DescribeEach(stats, PersonalStats.CrimeTypes, Number)),
        Group("Skills", DescribeEach(stats, PersonalStats.CrimeSkills, Number))
    ];

    /// <summary>Gets the rows about fights.</summary>
    private static IReadOnlyList<StatRow?> DescribeCombat(StatsSnapshot stats) =>
    [
        Row("Elo", Show(stats, PersonalStats.Elo, Number)),
        Row("Respect", Show(stats, PersonalStats.Respect, Number)),
        Row("Ranked war hits", Show(stats, PersonalStats.RankedWarHits, Number)),
        Group("Attacks",
            Row("Won", Show(stats, PersonalStats.AttacksWon, Number)),
            Row("Lost", Show(stats, PersonalStats.AttacksLost, Number)),
            Row("Assists", Show(stats, PersonalStats.AttackAssists, Number))),
        Group("Defends",
            Row("Won", Show(stats, PersonalStats.DefendsWon, Number)),
            Row("Lost", Show(stats, PersonalStats.DefendsLost, Number)))
    ];

    /// <summary>Gets the rows about everything else the player has done.</summary>
    private static IReadOnlyList<StatRow?> DescribeActivity(StatsSnapshot stats) =>
    [
        Row("Time played", Show(stats, PersonalStats.TimePlayed,
            seconds => Duration(TimeSpan.FromSeconds(seconds)))),
        Row("Activity streak", Show(stats, PersonalStats.ActivityStreak, days => Count(days, "day"))),
        Row("Busts", Show(stats, PersonalStats.Busts, Number)),
        Row("Revives", Show(stats, PersonalStats.Revives, Number)),
        Row("Bounties collected", Show(stats, PersonalStats.BountiesCollected, Number)),
        Row("Bounty rewards", Show(stats, PersonalStats.BountyRewards, FullMoney)),
        Row("Missions", Show(stats, PersonalStats.Missions, Number)),
        Row("Mission credits", Show(stats, PersonalStats.MissionCredits, Number)),
        Row("Races entered", Show(stats, PersonalStats.RacesEntered, Number)),
        Row("Races won", Show(stats, PersonalStats.RacesWon, Number)),
        Row("Trips", Show(stats, PersonalStats.Trips, Number)),
        Row("Items bought abroad", Show(stats, PersonalStats.ItemsBoughtAbroad, Number))
    ];

    /// <summary>Gets the rows about company addiction and what has gone wrong.</summary>
    private static IReadOnlyList<StatRow?> DescribeMishaps(StatsSnapshot stats) =>
    [
        Row("Company addiction", Show(stats, PersonalStats.CompanyAddiction, Number)),
        Row("Overdoses", Show(stats, PersonalStats.Overdoses, Number)),
        Row("Rehabs", Show(stats, PersonalStats.Rehabs, Number)),
        Row("Rehab fees", Show(stats, PersonalStats.RehabFees, FullMoney)),
        Row("Hospitalized", Show(stats, PersonalStats.TimesHospitalized, Number)),
        Row("Jailed", Show(stats, PersonalStats.TimesJailed, Number))
    ];

    private static string? DescribeNetworthTotal(StatsSnapshot stats) =>
        Show(stats, PersonalStats.Networth, total => $"**{FullMoney(total)}**");

    private static string? DescribeBattleStatsTotal(StatsSnapshot stats) =>
        Show(stats, PersonalStats.BattleStats, total => $"**{Number(total)}**");

    private static string? DescribeCrimeTotal(StatsSnapshot stats) =>
        CountCrimes(stats) is { } total ? $"**{Number(total)}**" : null;

    /// <summary>Gets how many crimes have been committed, on whichever version of crimes the player is on.</summary>
    private static long? CountCrimes(StatsSnapshot stats) =>
        stats.Get(PersonalStats.Offenses) ?? stats.Get(PersonalStats.OriginalCrimes);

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

    private static string? DescribeOverdoses(StatsSnapshot stats) =>
        Show(stats, PersonalStats.Overdoses, count => $"Overdoses {Number(count)}");

    /// <summary>Writes about a stat if Torn sent it.</summary>
    private static string? Show(StatsSnapshot stats, string stat, Func<long, string> write) =>
        stats.Get(stat) is { } value ? write(value) : null;

    /// <summary>Gets a row for each stat of a group, leaving out those at zero.</summary>
    private static StatRow?[] DescribeEach(
        StatsSnapshot stats, IReadOnlyList<(string Path, string Label)> group, Func<long, string> write) =>
    [
        .. group.Select(item => stats.Get(item.Path) is { } value and not 0
            ? Row(item.Label, write(value))
            : null)
    ];
}
