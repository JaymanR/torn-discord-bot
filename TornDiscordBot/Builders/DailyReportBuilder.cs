using NetCord.Rest;
using TornDiscordBot.Models;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;
using static TornDiscordBot.Formatters.StatFormatter;
using static TornDiscordBot.Formatters.StatTableFormatter;

namespace TornDiscordBot.Builders;

/// <summary>Builds the daily report: what changed between two snapshots, in words.</summary>
public static class DailyReportBuilder
{
    /// <summary>How many of the networth parts that changed most are named.</summary>
    private const int NetworthPartsShown = 3;

    /// <summary>How many kinds of crime, and how many crime skills, are named.</summary>
    private const int CrimesShown = 4;

    /// <summary>
    /// Creates the report of what changed between two snapshots, either a summary of a few lines or every stat that
    /// changed, under headings. Anything that didn't change is left out, apart from networth and any company
    /// addiction.
    /// </summary>
    /// <param name="previous">The stats the report counts from.</param>
    /// <param name="latest">The stats the report counts to.</param>
    /// <param name="isDetailed">Whether to include every stat that changed instead of a summary.</param>
    /// <param name="includePrivate">
    /// Whether to include battle stats and the other <see cref="PersonalStats.Private"/> stats.
    /// </param>
    public static IReadOnlyList<IMessageComponentProperties> Create(
        StatsSnapshot previous, StatsSnapshot latest, bool isDetailed, bool includePrivate = true)
    {
        var changes = includePrivate
            ? new Changes(previous, latest)
            : new Changes(previous.Without(PersonalStats.Private), latest.Without(PersonalStats.Private));

        (string? Heading, IReadOnlyList<string?> Lines)[] sections = isDetailed
            ? Tables(
                ("Money", DescribeMoney(changes)),
                ("Training", DescribeTraining(changes)),
                ("Crimes", DescribeCrimes(changes)),
                ("Combat", DescribeCombat(changes)),
                ("Activity", DescribeActivity(changes)),
                ("Mishaps", DescribeMishaps(changes)))
            : [(null, DescribeSummary(changes))];

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties(
                $"## Daily report\n-# {ToDiscordTime(previous.TakenAt)} to {ToDiscordTime(latest.TakenAt)}"),
            .. ReplyBuilder.CreateSections(sections)
        ];

        if (contents.Count == 1)
            contents.Add(new TextDisplayProperties("Nothing changed."));

        if (!includePrivate)
            contents.Add(new TextDisplayProperties(
                "-# Private stats are left out here. Use `/daily-report` in a direct message with me to see them."));
        else if (latest.Get(PersonalStats.BattleStats) is null)
            contents.Add(new TextDisplayProperties(
                "-# Your API key can't read your private stats. Run `/verify-key` to see what to do."));

        return [new ComponentContainerProperties(contents)];
    }

    /// <summary>
    /// Writes the summary, a line for each thing most worth knowing from day to day: networth, battle stats, crimes,
    /// fights, what was used to train, and addiction and overdoses.
    /// </summary>
    private static IReadOnlyList<string?> DescribeSummary(Changes changes) =>
    [
        Prefix("💰", Prefix("Networth", DescribeNetworthChange(changes))),
        Prefix("💪", Prefix("Battle stats", DescribeBattleStatsGain(changes))),
        Prefix("🔫", DescribeCrimeCount(changes)),
        Prefix("⚔️", DescribeAttacks(changes)),
        Prefix("🛡️", DescribeDefends(changes)),
        Prefix("💊", Join(
            DescribeXanax(changes),
            DescribeEnergyRefills(changes),
            DescribeNerveRefills(changes))),
        Prefix("🚑", Join(DescribeCompanyAddiction(changes), DescribeOverdoses(changes)))
    ];

    /// <summary>Gets the rows about networth and money made.</summary>
    private static IReadOnlyList<StatRow?> DescribeMoney(Changes changes)
    {
        var biggest = PersonalStats.NetworthParts
            .Select(part => (part.Label, Change: changes.Of(part.Path) ?? 0))
            .Where(part => part.Change != 0)
            .OrderByDescending(part => Math.Abs(part.Change))
            .Take(NetworthPartsShown)
            .Select(part => Row(part.Label, SignedMoney(part.Change)))
            .ToArray();

        return
        [
            Row("Networth", changes.Now(PersonalStats.Networth) is { } total ? Money(total) : null),
            Row("Networth change", changes.Of(PersonalStats.Networth) is { } change ? SignedMoney(change) : null),
            Row("Mugged", changes.Gained(PersonalStats.MoneyMugged, Money)),
            Row("Bazaar profit", changes.Changed(PersonalStats.BazaarProfit, SignedMoney)),
            Row("Item market sales", changes.Gained(PersonalStats.ItemMarketRevenue, Money)),
            Row("Stock profit", changes.Changed(PersonalStats.StockProfit, SignedMoney)),
            Group("Biggest changes", biggest)
        ];
    }

    /// <summary>Gets the rows about stats gained and what was used to train.</summary>
    private static IReadOnlyList<StatRow?> DescribeTraining(Changes changes) =>
    [
        DescribeStatRow(changes, "Battle stats", PersonalStats.BattleStats),
        DescribeStatRow(changes, "Strength", PersonalStats.Strength),
        DescribeStatRow(changes, "Defense", PersonalStats.Defense),
        DescribeStatRow(changes, "Speed", PersonalStats.Speed),
        DescribeStatRow(changes, "Dexterity", PersonalStats.Dexterity),
        Group("Work stats",
            Row("Manual labor", changes.Changed(PersonalStats.ManualLabor, Signed)),
            Row("Intelligence", changes.Changed(PersonalStats.Intelligence, Signed)),
            Row("Endurance", changes.Changed(PersonalStats.Endurance, Signed))),
        Group("Used",
            Row("Xanax", changes.Gained(PersonalStats.Xanax, Number)),
            Row("Energy refills", changes.Gained(PersonalStats.EnergyRefills, Number)),
            Row("Nerve refills", changes.Gained(PersonalStats.NerveRefills, Number)),
            Row("Energy drinks", changes.Gained(PersonalStats.EnergyDrinks, Number)),
            Row("Candy", changes.Gained(PersonalStats.Candy, Number)),
            Row("Boosters", changes.Gained(PersonalStats.Boosters, Number)),
            Row("Stat enhancers", changes.Gained(PersonalStats.StatEnhancers, Number)),
            Row("Company trains", changes.Gained(PersonalStats.TrainsReceived, Number)))
    ];

    /// <summary>Gets the rows about crimes committed and crime skills gained.</summary>
    private static IReadOnlyList<StatRow?> DescribeCrimes(Changes changes)
    {
        var total = CountCrimes(changes);

        return
        [
            Row("Crimes", total > 0 ? Number(total) : null),
            Group("By kind", DescribeLargest(changes, PersonalStats.CrimeTypes, Number)),
            Group("Skill gains", DescribeLargest(changes, PersonalStats.CrimeSkills, Signed))
        ];
    }

    /// <summary>Gets a row for each of the stats of a group that went up the most.</summary>
    private static StatRow?[] DescribeLargest(
        Changes changes, IReadOnlyList<(string Path, string Label)> stats, Func<long, string> write) =>
    [
        .. stats
            .Select(stat => (stat.Label, Gain: changes.Of(stat.Path) ?? 0))
            .Where(stat => stat.Gain > 0)
            .OrderByDescending(stat => stat.Gain)
            .Take(CrimesShown)
            .Select(stat => Row(stat.Label, write(stat.Gain)))
    ];

    /// <summary>Gets the rows about fights.</summary>
    private static IReadOnlyList<StatRow?> DescribeCombat(Changes changes) =>
    [
        Row("Elo", changes.Changed(PersonalStats.Elo, Signed)),
        Row("Respect", changes.Changed(PersonalStats.Respect, Signed)),
        Row("Ranked war hits", changes.Gained(PersonalStats.RankedWarHits, Number)),
        Group("Attacks",
            Row("Won", changes.Gained(PersonalStats.AttacksWon, Number)),
            Row("Lost", changes.Gained(PersonalStats.AttacksLost, Number)),
            Row("Assists", changes.Gained(PersonalStats.AttackAssists, Number))),
        Group("Defends",
            Row("Won", changes.Gained(PersonalStats.DefendsWon, Number)),
            Row("Lost", changes.Gained(PersonalStats.DefendsLost, Number)))
    ];

    /// <summary>Gets the rows about everything else the player got done.</summary>
    private static IReadOnlyList<StatRow?> DescribeActivity(Changes changes)
    {
        var played = changes.Gained(PersonalStats.TimePlayed,
            seconds => Duration(TimeSpan.FromSeconds(seconds)));
        var streak = changes.Now(PersonalStats.ActivityStreak) is { } days and > 0 ? Count(days, "day") : null;

        // The streak is where it stands now rather than a change, so it isn't enough to show the section by itself.
        return
        [
            Row("Time played", played),
            Row("Activity streak", played is null ? null : streak),
            Row("Busts", changes.Gained(PersonalStats.Busts, Number)),
            Row("Revives", changes.Gained(PersonalStats.Revives, Number)),
            Row("Bounties collected", changes.Gained(PersonalStats.BountiesCollected, Number)),
            Row("Bounty rewards", changes.Gained(PersonalStats.BountyRewards, Money)),
            Row("Missions", changes.Gained(PersonalStats.Missions, Number)),
            Row("Mission credits", changes.Gained(PersonalStats.MissionCredits, Number)),
            Row("Races entered", changes.Gained(PersonalStats.RacesEntered, Number)),
            Row("Races won", changes.Gained(PersonalStats.RacesEntered,
                _ => Number(changes.Of(PersonalStats.RacesWon) ?? 0))),
            Row("Trips", changes.Gained(PersonalStats.Trips, Number)),
            Row("Items bought abroad", changes.Gained(PersonalStats.ItemsBoughtAbroad, Number))
        ];
    }

    /// <summary>Gets the rows about what went wrong, and where company addiction stands.</summary>
    private static IReadOnlyList<StatRow?> DescribeMishaps(Changes changes) =>
    [
        ReadCompanyAddiction(changes) is { } addiction
            ? Row("Company addiction", addiction.Points, addiction.Change)
            : null,
        Row("Overdoses", changes.Gained(PersonalStats.Overdoses, Number)),
        Row("Rehabs", changes.Gained(PersonalStats.Rehabs, Number)),
        Row("Rehab fees", changes.Gained(PersonalStats.RehabFees, Money)),
        Row("Hospitalized", changes.Gained(PersonalStats.TimesHospitalized, Number)),
        Row("Jailed", changes.Gained(PersonalStats.TimesJailed, Number))
    ];

    /// <summary>Writes how networth has changed, and where it stands.</summary>
    /// <returns>The words, or <see langword="null"/> if either snapshot doesn't have networth.</returns>
    private static string? DescribeNetworthChange(Changes changes)
    {
        if (changes.Of(PersonalStats.Networth) is not { } change ||
            changes.Now(PersonalStats.Networth) is not { } total)
            return null;

        return change == 0
            ? $"unchanged at {Money(total)}"
            : $"**{SignedMoney(change)}**, now {Money(total)}";
    }

    /// <summary>Writes the change to total battle stats, if there was one.</summary>
    private static string? DescribeBattleStatsGain(Changes changes) =>
        changes.Changed(PersonalStats.BattleStats,
            gain => $"**{Signed(gain)}**{Percent(changes, PersonalStats.BattleStats, gain)}");

    /// <summary>Gets the row for a stat's change, with the percentage after it, if it changed.</summary>
    private static StatRow? DescribeStatRow(Changes changes, string label, string stat) =>
        changes.Of(stat) is { } gain and not 0
            ? Row(label, Signed(gain), Percent(changes, stat, gain).TrimStart())
            : null;

    /// <summary>Gets how many crimes were committed, on whichever version of crimes the player is on.</summary>
    private static long CountCrimes(Changes changes) =>
        changes.Of(PersonalStats.Offenses) ?? changes.Of(PersonalStats.OriginalCrimes) ?? 0;

    /// <summary>Writes how many crimes were committed, if any were.</summary>
    private static string? DescribeCrimeCount(Changes changes)
    {
        var total = CountCrimes(changes);

        return total > 0 ? $"**{Number(total)}** {(total == 1 ? "crime" : "crimes")}" : null;
    }

    /// <summary>Writes the attacks made, if there were any.</summary>
    private static string? DescribeAttacks(Changes changes) => Prefix("Attacks:", Join(
        changes.Gained(PersonalStats.AttacksWon, count => $"{Number(count)} won"),
        changes.Gained(PersonalStats.AttacksLost, count => $"{Number(count)} lost"),
        changes.Gained(PersonalStats.AttackAssists, count => Count(count, "assist"))));

    /// <summary>Writes the attacks defended against, if there were any.</summary>
    private static string? DescribeDefends(Changes changes) => Prefix("Defends:", Join(
        changes.Gained(PersonalStats.DefendsWon, count => $"{Number(count)} won"),
        changes.Gained(PersonalStats.DefendsLost, count => $"{Number(count)} lost")));

    private static string? DescribeXanax(Changes changes) =>
        changes.Gained(PersonalStats.Xanax, count => $"{Number(count)} Xanax");

    private static string? DescribeEnergyRefills(Changes changes) =>
        changes.Gained(PersonalStats.EnergyRefills, count => Count(count, "energy refill"));

    private static string? DescribeNerveRefills(Changes changes) =>
        changes.Gained(PersonalStats.NerveRefills, count => Count(count, "nerve refill"));

    private static string? DescribeOverdoses(Changes changes) =>
        changes.Gained(PersonalStats.Overdoses, count => $"Overdoses {Number(count)}");

    /// <summary>Writes the company addiction and how it has changed, if there's anything to write.</summary>
    private static string? DescribeCompanyAddiction(Changes changes) =>
        ReadCompanyAddiction(changes) is { } addiction
            ? $"Company addiction {addiction.Points} {addiction.Change}".TrimEnd()
            : null;

    /// <summary>
    /// Gets the company addiction in words, and its change in brackets. There's nothing to say while it stays at zero.
    /// </summary>
    /// <returns>
    /// The words, with an empty change if there was none, or <see langword="null"/> if there's nothing to say.
    /// </returns>
    private static (string Points, string Change)? ReadCompanyAddiction(Changes changes)
    {
        if (changes.Now(PersonalStats.CompanyAddiction) is not { } points) return null;

        var change = changes.Of(PersonalStats.CompanyAddiction) ?? 0;
        if (points == 0 && change == 0) return null;

        return (Number(points), change == 0 ? "" : $"({Signed(change)})");
    }

    /// <summary>Writes a gain as a share of the earlier value in brackets, or nothing if that was zero.</summary>
    private static string Percent(Changes changes, string stat, long gain) =>
        changes.Before(stat) is { } before and > 0 ? $" ({SignedPercent(gain, before)})" : "";

    /// <summary>The two snapshots a report compares.</summary>
    private sealed record Changes(StatsSnapshot Previous, StatsSnapshot Latest)
    {
        public long? Before(string stat) => Previous.Get(stat);

        public long? Now(string stat) => Latest.Get(stat);

        /// <summary>Gets a stat's change, or <see langword="null"/> if either snapshot doesn't have it.</summary>
        public long? Of(string stat) => Latest.ChangeSince(Previous, stat);

        /// <summary>Writes about a stat only if it went up.</summary>
        public string? Gained(string stat, Func<long, string> write) =>
            Of(stat) is { } change and > 0 ? write(change) : null;

        /// <summary>Writes about a stat only if it went up or down.</summary>
        public string? Changed(string stat, Func<long, string> write) =>
            Of(stat) is { } change and not 0 ? write(change) : null;
    }
}
