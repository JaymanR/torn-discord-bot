using NetCord.Rest;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;
using static TornDiscordBot.Formatters.StatFormatter;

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
            ?
            [
                ("💰 Money", DescribeMoney(changes)),
                ("💪 Training", DescribeTraining(changes)),
                ("🔫 Crimes", DescribeCrimes(changes)),
                ("⚔️ Combat", DescribeCombat(changes)),
                ("🎯 Activity", DescribeActivity(changes)),
                ("🚑 Mishaps", DescribeMishaps(changes))
            ]
            : [(null, DescribeSummary(changes))];

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties(
                $"## Daily report\n-# {ToDiscordTime(previous.TakenAt)} to {ToDiscordTime(latest.TakenAt)}")
        ];

        foreach (var (heading, lines) in sections)
        {
            var written = lines.OfType<string>().ToList();
            if (written.Count == 0) continue;

            contents.Add(new ComponentSeparatorProperties());
            var text = string.Join("\n", written);
            contents.Add(new TextDisplayProperties(heading is null ? text : $"**{heading}**\n{text}"));
        }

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
        Prefix("💰", DescribeNetworth(changes)),
        Prefix("💪", DescribeBattleStats(changes)),
        Prefix("🔫", DescribeCrimeCount(changes)),
        Prefix("⚔️", DescribeAttacks(changes)),
        Prefix("🛡️", DescribeDefends(changes)),
        Prefix("💊", Join(
            DescribeXanax(changes),
            DescribeEnergyRefills(changes),
            DescribeNerveRefills(changes))),
        Prefix("🚑", Join(DescribeCompanyAddiction(changes), DescribeOverdoses(changes)))
    ];

    /// <summary>Writes the lines about networth and money made.</summary>
    private static IReadOnlyList<string?> DescribeMoney(Changes changes)
    {
        var biggest = PersonalStats.NetworthParts
            .Select(part => (part.Label, Change: changes.Of(part.Path) ?? 0))
            .Where(part => part.Change != 0)
            .OrderByDescending(part => Math.Abs(part.Change))
            .Take(NetworthPartsShown)
            .Select(part => $"{part.Label} {SignedMoney(part.Change)}")
            .ToList();

        return
        [
            DescribeNetworth(changes),
            biggest.Count > 0 ? $"Biggest changes: {string.Join(", ", biggest)}" : null,
            Join(
                changes.Gained(PersonalStats.MoneyMugged, mugged => $"Mugged {Money(mugged)}"),
                changes.Changed(PersonalStats.BazaarProfit, profit => $"Bazaar profit {SignedMoney(profit)}"),
                changes.Gained(PersonalStats.ItemMarketRevenue, revenue => $"Item market sales {Money(revenue)}"),
                changes.Changed(PersonalStats.StockProfit, profit => $"Stock profit {SignedMoney(profit)}"))
        ];
    }

    /// <summary>Writes the networth and how it has changed.</summary>
    /// <returns>The line, or <see langword="null"/> if either snapshot doesn't have networth.</returns>
    private static string? DescribeNetworth(Changes changes)
    {
        if (changes.Of(PersonalStats.Networth) is not { } change ||
            changes.Now(PersonalStats.Networth) is not { } total)
            return null;

        return change == 0
            ? $"Networth unchanged at {Money(total)}"
            : $"Networth **{SignedMoney(change)}**, now {Money(total)}";
    }

    /// <summary>Writes the change to total battle stats, if there was one.</summary>
    private static string? DescribeBattleStats(Changes changes) =>
        changes.Changed(PersonalStats.BattleStats,
            gain => $"Battle stats **{Signed(gain)}**{Percent(changes, PersonalStats.BattleStats, gain)}");

    private static string? DescribeXanax(Changes changes) =>
        changes.Gained(PersonalStats.Xanax, count => $"{Number(count)} Xanax");

    private static string? DescribeEnergyRefills(Changes changes) =>
        changes.Gained(PersonalStats.EnergyRefills, count => Count(count, "energy refill"));

    private static string? DescribeNerveRefills(Changes changes) =>
        changes.Gained(PersonalStats.NerveRefills, count => Count(count, "nerve refill"));

    /// <summary>Writes the lines about stats gained and what was used to train.</summary>
    private static IReadOnlyList<string?> DescribeTraining(Changes changes)
    {
        var used = Join(
            DescribeXanax(changes),
            DescribeEnergyRefills(changes),
            DescribeNerveRefills(changes),
            changes.Gained(PersonalStats.EnergyDrinks, count => Count(count, "energy drink")),
            changes.Gained(PersonalStats.Candy, count => $"{Number(count)} candy"),
            changes.Gained(PersonalStats.Boosters, count => Count(count, "booster")),
            changes.Gained(PersonalStats.StatEnhancers, count => Count(count, "stat enhancer")),
            changes.Gained(PersonalStats.TrainsReceived, count => Count(count, "company train")));

        var workStats = Join(
            changes.Changed(PersonalStats.ManualLabor, gain => $"Manual labor {Signed(gain)}"),
            changes.Changed(PersonalStats.Intelligence, gain => $"Intelligence {Signed(gain)}"),
            changes.Changed(PersonalStats.Endurance, gain => $"Endurance {Signed(gain)}"));

        return
        [
            DescribeBattleStats(changes),
            Join(
                DescribeBattleStat(changes, PersonalStats.Strength, "Strength"),
                DescribeBattleStat(changes, PersonalStats.Defense, "Defense"),
                DescribeBattleStat(changes, PersonalStats.Speed, "Speed"),
                DescribeBattleStat(changes, PersonalStats.Dexterity, "Dexterity")),
            workStats is null ? null : $"Work stats: {workStats}",
            used is null ? null : $"Used: {used}"
        ];
    }

    /// <summary>Writes the change to one battle stat, or returns <see langword="null"/> if it didn't change.</summary>
    private static string? DescribeBattleStat(Changes changes, string stat, string label) =>
        changes.Changed(stat, gain => $"{label} {Signed(gain)}{Percent(changes, stat, gain)}");

    /// <summary>Writes the lines about crimes committed and crime skills gained.</summary>
    private static IReadOnlyList<string?> DescribeCrimes(Changes changes)
    {
        var count = DescribeCrimeCount(changes);
        var types = DescribeLargest(changes, PersonalStats.CrimeTypes, Number);
        var skills = DescribeLargest(changes, PersonalStats.CrimeSkills, Signed);

        var crimes = count is null || types is null ? count : $"{count}: {types}";

        return [crimes, skills is null ? null : $"Skill gains: {skills}"];
    }

    /// <summary>Writes how many crimes were committed, if any were.</summary>
    private static string? DescribeCrimeCount(Changes changes)
    {
        var total = changes.Of(PersonalStats.Offenses) ?? changes.Of(PersonalStats.OriginalCrimes) ?? 0;

        return total > 0 ? $"**{Number(total)}** {(total == 1 ? "crime" : "crimes")}" : null;
    }

    /// <summary>
    /// Writes the stats of a group that went up the most, or returns <see langword="null"/> if none went up.
    /// </summary>
    private static string? DescribeLargest(
        Changes changes, IReadOnlyList<(string Path, string Label)> stats, Func<long, string> write) =>
        Join(
        [
            .. stats
                .Select(stat => (stat.Label, Gain: changes.Of(stat.Path) ?? 0))
                .Where(stat => stat.Gain > 0)
                .OrderByDescending(stat => stat.Gain)
                .Take(CrimesShown)
                .Select(stat => $"{stat.Label} {write(stat.Gain)}")
        ]);

    /// <summary>Writes the lines about fights.</summary>
    private static IReadOnlyList<string?> DescribeCombat(Changes changes)
    {
        return
        [
            DescribeAttacks(changes),
            DescribeDefends(changes),
            Join(
                changes.Changed(PersonalStats.Elo, change => $"Elo {Signed(change)}"),
                changes.Changed(PersonalStats.Respect, change => $"Respect {Signed(change)}"),
                changes.Gained(PersonalStats.RankedWarHits, count => $"Ranked war hits {Number(count)}"))
        ];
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

    /// <summary>Writes the lines about everything else the player got done.</summary>
    private static IReadOnlyList<string?> DescribeActivity(Changes changes)
    {
        var played = changes.Gained(PersonalStats.TimePlayed,
            seconds => $"Time played {Duration(TimeSpan.FromSeconds(seconds))}");
        var streak = changes.Now(PersonalStats.ActivityStreak) is { } days and > 0
            ? $"Activity streak {Count(days, "day")}"
            : null;

        // The streak is where it stands now rather than a change, so it isn't enough to show the section by itself.
        return
        [
            played is null ? null : Join(played, streak),
            Join(
                changes.Gained(PersonalStats.Busts, count => $"Busts {Number(count)}"),
                changes.Gained(PersonalStats.Revives, count => $"Revives {Number(count)}"),
                changes.Gained(PersonalStats.BountiesCollected, count =>
                    $"Bounties collected {Number(count)}{InBrackets(changes, PersonalStats.BountyRewards)}"),
                changes.Gained(PersonalStats.Missions, count => $"Missions {Number(count)}"),
                changes.Gained(PersonalStats.MissionCredits, count => $"Mission credits {Number(count)}"),
                changes.Gained(PersonalStats.RacesEntered, count =>
                    $"Races {Number(changes.Of(PersonalStats.RacesWon) ?? 0)} won of {Number(count)}"),
                changes.Gained(PersonalStats.Trips, count => $"Trips {Number(count)}"),
                changes.Gained(PersonalStats.ItemsBoughtAbroad, count => $"Items bought abroad {Number(count)}"))
        ];
    }

    /// <summary>Writes the lines about what went wrong, and where company addiction stands.</summary>
    private static IReadOnlyList<string?> DescribeMishaps(Changes changes) =>
    [
        DescribeCompanyAddiction(changes),
        Join(
            DescribeOverdoses(changes),
            changes.Gained(PersonalStats.Rehabs, count =>
                $"Rehabs {Number(count)}{InBrackets(changes, PersonalStats.RehabFees)}"),
            changes.Gained(PersonalStats.TimesHospitalized, count => $"Hospitalized {Number(count)}"),
            changes.Gained(PersonalStats.TimesJailed, count => $"Jailed {Number(count)}"))
    ];

    private static string? DescribeOverdoses(Changes changes) =>
        changes.Gained(PersonalStats.Overdoses, count => $"Overdoses {Number(count)}");

    /// <summary>
    /// Writes the company addiction and how it has changed. There's nothing to write while it stays at zero.
    /// </summary>
    /// <returns>The line, or <see langword="null"/> if there's nothing to write.</returns>
    private static string? DescribeCompanyAddiction(Changes changes)
    {
        if (changes.Now(PersonalStats.CompanyAddiction) is not { } points) return null;

        var change = changes.Of(PersonalStats.CompanyAddiction) ?? 0;
        if (points == 0 && change == 0) return null;

        var changed = change == 0 ? "" : $" ({Signed(change)})";

        return $"Company addiction {Number(points)}{changed}";
    }

    /// <summary>Writes a gain in money in brackets, or nothing if there wasn't one.</summary>
    private static string InBrackets(Changes changes, string stat) =>
        changes.Of(stat) is { } amount and > 0 ? $" ({Money(amount)})" : "";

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
