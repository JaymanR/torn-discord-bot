using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Stats;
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

    /// <summary>
    /// The start of the ID Discord sends back when something is picked from the menu of times to compare with. The rest
    /// names the user who ran the command.
    /// </summary>
    public const string CompareMenuId = "stats-compare";

    /// <summary>The menu's value for showing the current stats without comparing them.</summary>
    private const string NoComparisonValue = "none";

    /// <summary>What can be compared with, in the order the menu lists them.</summary>
    private static readonly IReadOnlyList<(StatsPeriod Period, string Label)> Periods =
    [
        (StatsPeriod.Day, "Compare with 1 day ago"),
        (StatsPeriod.Week, "Compare with 1 week ago"),
        (StatsPeriod.Month, "Compare with 1 month ago"),
        (StatsPeriod.ThreeMonths, "Compare with 3 months ago"),
        (StatsPeriod.Year, "Compare with 1 year ago")
    ];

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
    /// Creates a private reply saying why the current stats couldn't be compared with earlier ones.
    /// </summary>
    /// <param name="tornKeyStatus">What asking Torn for the earlier stats showed about the key.</param>
    public static InteractionMessageProperties CreateNoComparisonReply(TornKeyStatus tornKeyStatus) =>
        tornKeyStatus switch
        {
            TornKeyStatus.AccessLevelTooLow => new InteractionMessageProperties
            {
                Components = ReplyBuilder.CreateComponents(
                    new Reply(Text: null, [WarningBuilder.MissingStatsAccess])),
                Flags = MessageFlags.Ephemeral | MessageFlags.IsComponentsV2
            },
            TornKeyStatus.Valid => new InteractionMessageProperties
            {
                Content = "Torn didn't send any of your stats from then. Try a more recent time.",
                Flags = MessageFlags.Ephemeral
            },
            _ => new InteractionMessageProperties
            {
                Content = "I couldn't get your earlier stats from Torn. Try again in a moment.",
                Flags = MessageFlags.Ephemeral
            }
        };

    /// <summary>Reads what was picked from the menu of times to compare with.</summary>
    /// <param name="value">The value of the option that was picked.</param>
    /// <returns>How far back to compare with, or <see langword="null"/> for no comparison.</returns>
    public static StatsPeriod? ReadPeriod(string value) =>
        Enum.TryParse<StatsPeriod>(value, out var period) ? period : null;

    /// <summary>Gets the stats whose earlier values are needed to compare a summary of the current ones.</summary>
    /// <param name="current">The stats Torn reports now.</param>
    /// <param name="includePrivate">
    /// Whether the reply includes battle stats and the other <see cref="PersonalStats.Private"/> stats.
    /// </param>
    public static IReadOnlyList<string> GetComparedStats(
        IReadOnlyDictionary<string, long> current, bool includePrivate) =>
    [
        .. PersonalStats.HistoryNames.Keys.Where(stat =>
            current.ContainsKey(stat) && (includePrivate || !PersonalStats.Private.Contains(stat)))
    ];

    /// <summary>
    /// Creates the contents of the reply: either a short summary in one table or every stat in tables under headings,
    /// with a button that switches to the other. The summary also has a menu for comparing it with an earlier time. If
    /// Torn sent no stats, it says what's wrong instead.
    /// </summary>
    /// <param name="result">What Torn said when asked for the stats.</param>
    /// <param name="userId">The user who ran the command, and so can use the button.</param>
    /// <param name="now">When Torn was asked.</param>
    /// <param name="isDetailed">Whether to include every stat instead of a summary.</param>
    /// <param name="includePrivate">
    /// Whether to include battle stats and the other <see cref="PersonalStats.Private"/> stats.
    /// </param>
    /// <param name="comparison">
    /// The earlier stats to compare the summary with, if any. The detailed version ignores them.
    /// </param>
    public static IReadOnlyList<IMessageComponentProperties> Create(
        PersonalStatsResult result, ulong userId, DateTimeOffset now, bool isDetailed, bool includePrivate,
        StatsComparison? comparison = null)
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
                includePrivate
                    ? ("Training", DescribeTraining(stats))
                    : ("Items used", DescribeItemsUsed(stats)),
                ("Crimes", DescribeCrimes(stats)),
                ("Combat", DescribeCombat(stats)),
                ("Activity", DescribeActivity(stats)),
                ("Mishaps", DescribeMishaps(stats)))
            : comparison is null
                ? Tables((null, DescribeSummary(stats)))
                : [(null, [ComparisonTable(DescribeComparison(stats, comparison.Earlier))])];

        var heading = $"## Stats\n-# {ToDiscordTime(now)}";

        if (!isDetailed && comparison is not null)
            heading += $"\n-# Changes since {ToDiscordTime(comparison.Earlier.TakenAt)}";

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties(heading),
            .. ReplyBuilder.CreateSections(sections)
        ];

        if (!includePrivate)
            contents.Add(new TextDisplayProperties(
                "-# Private stats are left out here. Use `/stats` in a direct message with me to see them."));

        if (!isDetailed)
            contents.Add(CreateCompareMenu(userId, comparison?.Period));

        contents.Add(ReplyBuilder.CreateViewSwitch(
            isDetailed, $"{ShowDetailsButtonId}:{userId}", $"{ShowSummaryButtonId}:{userId}"));

        List<IMessageComponentProperties> components = [new ComponentContainerProperties(contents)];

        if (includePrivate && result.IsMissingAccess)
            components.AddRange(ReplyBuilder.CreateComponents(
                new Reply(Text: null, [WarningBuilder.MissingStatsAccess])));

        return components;
    }

    /// <summary>Creates the menu for picking what to compare the summary with, showing the current choice.</summary>
    private static StringMenuProperties CreateCompareMenu(ulong userId, StatsPeriod? selected) =>
        new($"{CompareMenuId}:{userId}",
        [
            new StringMenuSelectOptionProperties("Current", NoComparisonValue)
            {
                Default = selected is null
            },
            .. Periods.Select(option => new StringMenuSelectOptionProperties(option.Label, option.Period.ToString())
            {
                Default = option.Period == selected
            })
        ]);

    /// <summary>
    /// Gets the summary's rows, for what's most worth knowing: networth, battle stats, crimes, fights, what was used to
    /// train, and addiction and overdoses.
    /// </summary>
    private static IReadOnlyList<StatRow?> DescribeSummary(StatsSnapshot stats) =>
    [
        DescribeNetworth(stats),
        DescribeBattleStats(stats),
        DescribeCrimeCount(stats),
        Row("Attacks won", Show(stats, PersonalStats.AttacksWon, Number)),
        Row("Attacks lost", Show(stats, PersonalStats.AttacksLost, Number)),
        Row("Attack assists", Show(stats, PersonalStats.AttackAssists, Number)),
        Row("Defends won", Show(stats, PersonalStats.DefendsWon, Number)),
        Row("Defends lost", Show(stats, PersonalStats.DefendsLost, Number)),
        DescribeXanax(stats),
        DescribeEnergyRefills(stats),
        DescribeNerveRefills(stats),
        DescribeCompanyAddiction(stats),
        DescribeOverdoses(stats)
    ];

    /// <summary>
    /// Gets the summary's rows for comparing with earlier stats: what each was, what it is now and the percentage it
    /// changed by. Names and large amounts are shortened to leave room for the columns.
    /// </summary>
    private static IReadOnlyList<ComparedStatRow?> DescribeComparison(StatsSnapshot stats, StatsSnapshot earlier)
    {
        var crimes = stats.Get(PersonalStats.Offenses) is null
            ? PersonalStats.OriginalCrimes
            : PersonalStats.Offenses;

        return
        [
            Compare("Networth", PersonalStats.Networth, Money),
            Compare("Battle", PersonalStats.BattleStats),
            Compare("Crimes", crimes),
            Compare("Atk won", PersonalStats.AttacksWon),
            Compare("Atk lost", PersonalStats.AttacksLost),
            Compare("Assists", PersonalStats.AttackAssists),
            Compare("Def won", PersonalStats.DefendsWon),
            Compare("Def lost", PersonalStats.DefendsLost),
            Compare("Xanax", PersonalStats.Xanax),
            Compare("E refills", PersonalStats.EnergyRefills),
            Compare("N refills", PersonalStats.NerveRefills),
            Compare("Addiction", PersonalStats.CompanyAddiction), // Torn keeps no earlier values of it
            Compare("Overdoses", PersonalStats.Overdoses)
        ];

        // Gets a stat's row, if Torn sent it now.
        ComparedStatRow? Compare(string label, string stat, Func<long, string>? write = null)
        {
            if (stats.Get(stat) is not { } now) return null;

            write ??= ShortNumber;

            return earlier.Get(stat) is { } before
                ? new ComparedStatRow(label, write(now), write(before), ShortPercent(now - before, before))
                : new ComparedStatRow(label, write(now));
        }
    }

    /// <summary>Gets the rows about networth and money made.</summary>
    private static IReadOnlyList<StatRow?> DescribeMoney(StatsSnapshot stats) =>
    [
        DescribeNetworth(stats),
        Row("Mugged", Show(stats, PersonalStats.MoneyMugged, FullMoney)),
        Row("Bazaar profit", Show(stats, PersonalStats.BazaarProfit, FullMoney)),
        Row("Item market sales", Show(stats, PersonalStats.ItemMarketRevenue, FullMoney)),
        Row("Stock profit", Show(stats, PersonalStats.StockProfit, FullMoney)),
        Group("Networth breakdown", DescribeEach(stats, PersonalStats.NetworthParts, FullMoney))
    ];

    /// <summary>Gets the rows about stats and what has been used to train.</summary>
    private static IReadOnlyList<StatRow?> DescribeTraining(StatsSnapshot stats) =>
    [
        DescribeBattleStats(stats),
        Row("Strength", Show(stats, PersonalStats.Strength, Number)),
        Row("Defense", Show(stats, PersonalStats.Defense, Number)),
        Row("Speed", Show(stats, PersonalStats.Speed, Number)),
        Row("Dexterity", Show(stats, PersonalStats.Dexterity, Number)),
        Group("Work stats",
            Row("Manual labor", Show(stats, PersonalStats.ManualLabor, Number)),
            Row("Intelligence", Show(stats, PersonalStats.Intelligence, Number)),
            Row("Endurance", Show(stats, PersonalStats.Endurance, Number))),
        Group("Used", DescribeItemsUsed(stats))
    ];

    /// <summary>Gets the rows about what has been used to train.</summary>
    private static StatRow?[] DescribeItemsUsed(StatsSnapshot stats) =>
    [
        DescribeXanax(stats),
        DescribeEnergyRefills(stats),
        DescribeNerveRefills(stats),
        Row("Energy drinks", Show(stats, PersonalStats.EnergyDrinks, Number)),
        Row("Candy", Show(stats, PersonalStats.Candy, Number)),
        Row("Boosters", Show(stats, PersonalStats.Boosters, Number)),
        Row("Stat enhancers", Show(stats, PersonalStats.StatEnhancers, Number)),
        Row("Company trains", Show(stats, PersonalStats.TrainsReceived, Number))
    ];

    /// <summary>Gets the rows about crimes and crime skills.</summary>
    private static IReadOnlyList<StatRow?> DescribeCrimes(StatsSnapshot stats) =>
    [
        DescribeCrimeCount(stats),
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
        DescribeCompanyAddiction(stats),
        DescribeOverdoses(stats),
        Row("Rehabs", Show(stats, PersonalStats.Rehabs, Number)),
        Row("Rehab fees", Show(stats, PersonalStats.RehabFees, FullMoney)),
        Row("Hospitalized", Show(stats, PersonalStats.TimesHospitalized, Number)),
        Row("Jailed", Show(stats, PersonalStats.TimesJailed, Number))
    ];

    private static StatRow? DescribeNetworth(StatsSnapshot stats) =>
        Row("Networth", Show(stats, PersonalStats.Networth, FullMoney));

    private static StatRow? DescribeBattleStats(StatsSnapshot stats) =>
        Row("Battle stats", Show(stats, PersonalStats.BattleStats, Number));

    /// <summary>Gets the row for the crimes committed, on whichever version of crimes the player is on.</summary>
    private static StatRow? DescribeCrimeCount(StatsSnapshot stats) =>
        Row("Crimes",
            Show(stats, PersonalStats.Offenses, Number) ?? Show(stats, PersonalStats.OriginalCrimes, Number));

    private static StatRow? DescribeXanax(StatsSnapshot stats) =>
        Row("Xanax", Show(stats, PersonalStats.Xanax, Number));

    private static StatRow? DescribeEnergyRefills(StatsSnapshot stats) =>
        Row("Energy refills", Show(stats, PersonalStats.EnergyRefills, Number));

    private static StatRow? DescribeNerveRefills(StatsSnapshot stats) =>
        Row("Nerve refills", Show(stats, PersonalStats.NerveRefills, Number));

    private static StatRow? DescribeCompanyAddiction(StatsSnapshot stats) =>
        Row("Company addiction", Show(stats, PersonalStats.CompanyAddiction, Number));

    private static StatRow? DescribeOverdoses(StatsSnapshot stats) =>
        Row("Overdoses", Show(stats, PersonalStats.Overdoses, Number));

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
