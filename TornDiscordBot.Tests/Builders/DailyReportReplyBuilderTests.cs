using NetCord;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the messages about turning the daily report on and asking to see it again.</summary>
public sealed class DailyReportReplyBuilderTests
{
    private static readonly DateTimeOffset From = new(2026, 1, 1, 0, 5, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(1);

    [Theory]
    [InlineData(TornKeyStatus.Valid, "Daily report on.")]
    [InlineData(TornKeyStatus.Unavailable, "Daily report on. I couldn't reach Torn, so I'll try again shortly.")]
    public void DescribeStart_SaysWhetherTornCouldBeReached(TornKeyStatus status, string expected)
    {
        Assert.Equal(expected, DailyReportReplyBuilder.DescribeStart(new DailyReportStart(status)));
    }

    [Theory]
    [InlineData(TornKeyStatus.Valid, false, false, new string[0])]
    [InlineData(TornKeyStatus.Valid, true, false, new[] { "Your API key can't read all your stats" })]
    [InlineData(TornKeyStatus.Invalid, false, false, new[] { "Your daily report won't arrive" })]
    [InlineData(TornKeyStatus.Valid, false, true, new[] { "I couldn't send you a direct message" })]
    public void CreateStartWarnings_WarnsAboutWhatWouldStopTheReport(
        TornKeyStatus status, bool isMissingAccess, bool isBlocked, string[] expected)
    {
        var warnings = DailyReportReplyBuilder.CreateStartWarnings(
            new DailyReportStart(status, isMissingAccess, isBlocked));

        Assert.Equal(expected, warnings.Select(warning => warning.Title));
    }

    [Fact]
    public void LatestReply_IsVisibleToOthers_AndLeavesPrivateStatsOutOfAServer()
    {
        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: true, ReportWithPrivateStats(), isDetailed: true, isDirectMessage: false);

        Assert.Equal(MessageFlags.IsComponentsV2, reply.Flags);
        var texts = DailyReportBuilderTests.GetTexts(reply.Components!);
        var all = string.Join("\n", texts);
        Assert.Contains("Networth change: +$1k", all);
        Assert.Contains("Crimes: 1", all);
        Assert.DoesNotContain("Battle stats", all);
        Assert.DoesNotContain("Strength", all);
        Assert.DoesNotContain("Work stats", all);
        Assert.DoesNotContain("Stock", all);
        Assert.DoesNotContain("Wallet", all);
        Assert.DoesNotContain("addiction", all);
        Assert.StartsWith("-# Private stats are left out here.", texts[^1]);
    }

    [Fact]
    public void LatestReply_HeadsTheTrainingSectionAsItemsUsed_InAServer()
    {
        var report = new DailyReport
        {
            PreviousSnapshot = new StatsSnapshot(From, new Dictionary<string, long> { [PersonalStats.Xanax] = 1 }),
            LatestSnapshot = new StatsSnapshot(To, new Dictionary<string, long> { [PersonalStats.Xanax] = 4 })
        };

        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: true, report, isDetailed: true, isDirectMessage: false);

        var texts = DailyReportBuilderTests.GetTexts(reply.Components!);
        Assert.Contains(
            DailyReportBuilderTests.Section("Items used", DailyReportBuilderTests.Box("Xanax: 3")), texts);
        Assert.DoesNotContain("Training", string.Join("\n", texts));
    }

    [Fact]
    public void LatestReply_HasThePrivateStats_InADirectMessage()
    {
        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: true, ReportWithPrivateStats(), isDetailed: true, isDirectMessage: true);

        Assert.Equal(MessageFlags.IsComponentsV2, reply.Flags);
        var all = string.Join("\n", DailyReportBuilderTests.GetTexts(reply.Components!));
        Assert.Contains("Battle stats", all);
        Assert.Contains("Strength", all);
        Assert.Contains("Work stats", all);
        Assert.Contains("Stock profit", all);
        Assert.Contains("Wallet", all);
        Assert.Contains("Company addiction", all);
        Assert.DoesNotContain("Private stats are left out", all);
    }

    [Fact]
    public void LatestReply_TellsAnUnregisteredUserToRegister()
    {
        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: false, report: null, isDetailed: false, isDirectMessage: false);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/register", reply.Content);
    }

    [Fact]
    public void LatestReply_SaysWhenTheReportIsOff()
    {
        var reply = DailyReportReplyBuilder.CreateLatestReply(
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

        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: true, report, isDetailed: false, isDirectMessage: true);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.StartsWith("There's no report yet.", reply.Content);
    }

    [Fact]
    public void Summary_LeavesPrivateStatsOutOfAServer()
    {
        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: true, ReportWithPrivateStats(), isDetailed: false, isDirectMessage: false);

        var all = string.Join("\n", DailyReportBuilderTests.GetTexts(reply.Components!));
        Assert.Contains("Networth", all);
        Assert.DoesNotContain("Battle stats", all);
        Assert.DoesNotContain("addiction", all);
    }

    [Fact]
    public void LatestReply_HasAButtonForTheUserWhoseReportItIs()
    {
        var report = ReportWithPrivateStats();

        var reply = DailyReportReplyBuilder.CreateLatestReply(
            isRegistered: true, report, isDetailed: true, isDirectMessage: false);

        var button = DailyReportBuilderTests.GetButton(reply.Components!);
        Assert.Equal($"report-show-summary:7:{To.ToUnixTimeMilliseconds()}", button.CustomId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SwitchedReport_ShowsTheChosenVersion(bool isDetailed)
    {
        var report = ReportWithPrivateStats();

        var components = DailyReportReplyBuilder.CreateSwitchedReport(
            report, To.ToUnixTimeMilliseconds(), isDetailed, isDirectMessage: true);

        var all = string.Join("\n", DailyReportBuilderTests.GetTexts(components!));
        Assert.Equal(isDetailed, all.Contains("**Money**"));
        Assert.Contains("Battle stats", all);
    }

    [Fact]
    public void SwitchedReport_LeavesPrivateStatsOutOfAServer()
    {
        var components = DailyReportReplyBuilder.CreateSwitchedReport(
            ReportWithPrivateStats(), To.ToUnixTimeMilliseconds(), isDetailed: true, isDirectMessage: false);

        var all = string.Join("\n", DailyReportBuilderTests.GetTexts(components!));
        Assert.DoesNotContain("Battle stats", all);
    }

    [Fact]
    public void SwitchedReport_IsNothing_WhenNewerStatsHaveBeenSaved()
    {
        var components = DailyReportReplyBuilder.CreateSwitchedReport(
            ReportWithPrivateStats(), From.ToUnixTimeMilliseconds(), isDetailed: true, isDirectMessage: true);

        Assert.Null(components);
    }

    [Fact]
    public void SwitchedReport_IsNothing_WhenTheReportIsOff()
    {
        var components = DailyReportReplyBuilder.CreateSwitchedReport(
            report: null, To.ToUnixTimeMilliseconds(), isDetailed: true, isDirectMessage: true);

        Assert.Null(components);
    }

    [Fact]
    public void CannotSwitchReply_SaysPrivatelyThatTheReportIsOff()
    {
        var reply = DailyReportReplyBuilder.CreateCannotSwitchReply(report: null);

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/settings", reply.Content);
    }

    [Fact]
    public void CannotSwitchReply_SaysPrivatelyThatTheStatsAreNoLongerSaved()
    {
        var reply = DailyReportReplyBuilder.CreateCannotSwitchReply(ReportWithPrivateStats());

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("no longer saved", reply.Content);
        Assert.Contains("/daily-report", reply.Content);
    }

    [Fact]
    public void NotOwnerReply_IsPrivate()
    {
        var reply = DailyReportReplyBuilder.CreateNotOwnerReply();

        Assert.Equal(MessageFlags.Ephemeral, reply.Flags);
        Assert.Contains("/daily-report", reply.Content);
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
            DiscordUserId = 7,
            PreviousSnapshot = new StatsSnapshot(From, stats.ToDictionary(stat => stat, _ => 0L)),
            LatestSnapshot = new StatsSnapshot(To, stats.ToDictionary(
                stat => stat, stat => stat == PersonalStats.Offenses ? 1L : 1000L))
        };
    }
}
