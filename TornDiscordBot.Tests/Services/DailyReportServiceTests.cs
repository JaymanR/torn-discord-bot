using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NetCord.Rest;
using TornDiscordBot.Builders;
using TornDiscordBot.Data;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Models.Torn;
using TornDiscordBot.Security;
using TornDiscordBot.Services.ApiKey;
using TornDiscordBot.Services.DailyReports;

namespace TornDiscordBot.Tests.Services;

/// <summary>
/// Integration tests for the daily report, using a real temporary SQLite database, a controllable clock, and
/// stand-ins for Torn and Discord. The clock starts at noon on a Thursday.
/// </summary>
public sealed class DailyReportServiceTests : IAsyncLifetime
{
    private const string Key = "AbCdEfGh12345678";
    private const ulong UserId = 42;

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The first daily time after the start.</summary>
    private static readonly DateTimeOffset Midnight = new(2026, 1, 2, 0, 5, 0, TimeSpan.Zero);

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-daily-tests-{Guid.NewGuid():N}.db");
    private readonly TestClock _clock = new() { Now = Start };
    private readonly FakeTornClient _torn = new();
    private readonly FakeSender _sender;
    private ServiceProvider _services = null!;
    private RegisteredUserRepository _users = null!;
    private QuietHoursRepository _quietHours = null!;
    private DailyReportRepository _reports = null!;
    private DailyReportService _dailyReports = null!;

    public DailyReportServiceTests() => _sender = new FakeSender(_clock);

    public async Task InitializeAsync()
    {
        _services = new ServiceCollection()
            .AddDbContextFactory<BotDbContext>(o => o.UseSqlite($"Data Source={_databasePath}"))
            .BuildServiceProvider();
        var factory = _services.GetRequiredService<IDbContextFactory<BotDbContext>>();

        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        _users = new RegisteredUserRepository(factory, new SecretProtector(RandomNumberGenerator.GetBytes(32)));
        _quietHours = new QuietHoursRepository(factory);
        _reports = new DailyReportRepository(factory);
        var keyWarnings = new KeyWarningService(_users, _quietHours, _sender, _clock);
        _dailyReports = new DailyReportService(_reports, _users, _quietHours, _torn, _sender, keyWarnings, _clock,
            NullLogger<DailyReportService>.Instance);

        await _users.SaveTornApiKeyAsync(UserId, Key);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
            SqliteConnection.ClearPool(connection);

        File.Delete(_databasePath);
    }

    [Fact]
    public async Task TurnOnAsync_SavesTheStatsAndConfirmsByDirectMessage()
    {
        var start = await _dailyReports.TurnOnAsync(UserId);

        Assert.Equal(new DailyReportStart(TornKeyStatus.Valid), start);
        var report = await _reports.GetAsync(UserId);
        Assert.Equal(Start, report?.LatestSnapshot?.TakenAt);
        Assert.Equal(1000, report?.LatestSnapshot?.Get(PersonalStats.Networth));
        Assert.Equal(Midnight, report?.NextCheckAt);
        Assert.Single(_sender.Texts);
        Assert.Empty(_sender.Reports);
    }

    [Fact]
    public async Task TurnOnAsync_ReturnsNothing_WhenTheReportIsAlreadyOn()
    {
        await _dailyReports.TurnOnAsync(UserId);

        Assert.Null(await _dailyReports.TurnOnAsync(UserId));
        Assert.Equal(1, _torn.Requests);
    }

    [Fact]
    public async Task TurnOnAsync_DoesNothing_WhenTheUserIsNotRegistered()
    {
        await _users.DeleteAsync(UserId);

        Assert.Null(await _dailyReports.TurnOnAsync(UserId));
        Assert.False(await _reports.IsOnAsync(UserId));
    }

    [Fact]
    public async Task TurnOnAsync_SaysWhenTheMessageIsBlockedAndTheKeyLacksAccess()
    {
        _torn.Failure = TornKeyStatus.AccessLevelTooLow;
        _sender.IsBlocked = true;

        var start = await _dailyReports.TurnOnAsync(UserId);

        Assert.Equal(
            new DailyReportStart(TornKeyStatus.AccessLevelTooLow, IsMissingStatsAccess: true, IsMessageBlocked: true),
            start);
    }

    [Fact]
    public async Task SendsTheReportJustAfterTheTornDayEnds_EveryDay()
    {
        await _dailyReports.TurnOnAsync(UserId);

        await RunUntilAsync(Midnight.AddDays(2));

        Assert.Equal([Midnight, Midnight.AddDays(1), Midnight.AddDays(2)], _sender.Reports);
        Assert.Equal(4, _torn.Requests);
    }

    [Fact]
    public async Task EachReport_CountsFromTheStatsOfTheOneBefore()
    {
        await _dailyReports.TurnOnAsync(UserId);

        _torn.Networth = 1500;
        await RunUntilAsync(Midnight);
        _torn.Networth = 1200;
        await RunUntilAsync(Midnight.AddDays(1));

        var report = await _reports.GetAsync(UserId);
        Assert.Equal(1500, report?.PreviousSnapshot?.Get(PersonalStats.Networth));
        Assert.Equal(1200, report?.LatestSnapshot?.Get(PersonalStats.Networth));
        Assert.False(report?.IsReportPending);
    }

    [Fact]
    public async Task EachSnapshot_HasTheCompanyAddictionOfThatDay()
    {
        _torn.Addiction = 5;
        await _dailyReports.TurnOnAsync(UserId);

        _torn.Addiction = 8;
        await RunUntilAsync(Midnight);

        var report = await _reports.GetAsync(UserId);
        Assert.Equal(5, report?.PreviousSnapshot?.Get(PersonalStats.CompanyAddiction));
        Assert.Equal(8, report?.LatestSnapshot?.Get(PersonalStats.CompanyAddiction));
    }

    [Fact]
    public async Task TheReportIsStillSent_WhenCompanyAddictionCannotBeRead()
    {
        _torn.Addiction = null;
        await _dailyReports.TurnOnAsync(UserId);

        await RunUntilAsync(Midnight);

        Assert.Equal([Midnight], _sender.Reports);
        var latest = (await _reports.GetAsync(UserId))?.LatestSnapshot;
        Assert.Null(latest?.Get(PersonalStats.CompanyAddiction));
        Assert.Equal(1000, latest?.Get(PersonalStats.Networth));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task SendsTheSummary_UnlessTheUserChoseTheDetailedReport(bool isDetailed, bool expectsHeadings)
    {
        await _dailyReports.TurnOnAsync(UserId);
        await _reports.ToggleDetailedAsync(UserId, isDetailed);

        _torn.Networth = 1500;
        await RunUntilAsync(Midnight);

        Assert.Equal(expectsHeadings, _sender.LastReport.Contains("**Money**"));
        Assert.Contains("+$500", _sender.LastReport);
    }

    [Fact]
    public async Task TheChoiceOfDetail_IsKeptWhileTheReportIsOff()
    {
        Assert.False(await _reports.IsDetailedAsync(UserId));
        await _dailyReports.TurnOnAsync(UserId);
        await _reports.ToggleDetailedAsync(UserId, true);

        await _reports.DeleteAsync(UserId);

        Assert.True(await _reports.IsDetailedAsync(UserId));
    }

    [Fact]
    public async Task TheButtonOfASentReport_CanSwitchItUsingTheSavedStats()
    {
        await _dailyReports.TurnOnAsync(UserId);
        await RunUntilAsync(Midnight);

        var parts = _sender.LastButtonId.Split(':');
        var switched = DailyReportReplyBuilder.CreateSwitchedReport(
            await _reports.GetAsync(UserId), long.Parse(parts[2]), isDetailed: true, isDirectMessage: true);

        Assert.Equal(["report-show-details", $"{UserId}"], parts[..2]);
        Assert.NotNull(switched);
    }

    [Fact]
    public async Task HoldsTheReportDuringQuietHours_KeepingTheStatsFromMidnight()
    {
        await _quietHours.SaveAsync(UserId, QuietHours.Default.WithDays(
            [DayOfWeek.Thursday], new TimeOnly(23, 0), new TimeOnly(7, 0)));
        await _dailyReports.TurnOnAsync(UserId);

        await RunUntilAsync(Midnight.AddHours(12));

        Assert.Equal([new DateTimeOffset(2026, 1, 2, 7, 0, 0, TimeSpan.Zero)], _sender.Reports);
        Assert.Equal(Midnight, (await _reports.GetAsync(UserId))?.LatestSnapshot?.TakenAt);
        Assert.Equal(2, _torn.Requests);
    }

    [Fact]
    public async Task AReportStillHeldAtTheNextDailyTime_IsReplaced()
    {
        // Quiet from Thursday 23:00 right through to Saturday 07:00.
        await _quietHours.SaveAsync(UserId, QuietHours.Default
            .WithDays([DayOfWeek.Thursday], new TimeOnly(23, 0), new TimeOnly(23, 0))
            .WithDays([DayOfWeek.Friday], new TimeOnly(23, 0), new TimeOnly(7, 0)));
        await _dailyReports.TurnOnAsync(UserId);

        await RunUntilAsync(Midnight.AddHours(36));

        Assert.Equal([new DateTimeOffset(2026, 1, 3, 7, 0, 0, TimeSpan.Zero)], _sender.Reports);
        Assert.Equal(Midnight, (await _reports.GetAsync(UserId))?.PreviousSnapshot?.TakenAt);
    }

    [Fact]
    public async Task AsksAgainEveryFiveMinutes_WhileTornIsUnavailable()
    {
        await _dailyReports.TurnOnAsync(UserId);
        _torn.Failure = TornKeyStatus.Unavailable;
        await RunUntilAsync(Midnight.AddMinutes(12));

        _torn.Failure = null;
        await RunUntilAsync(Midnight.AddHours(2));

        Assert.Equal([Midnight.AddMinutes(15)], _sender.Reports);
    }

    [Fact]
    public async Task WarnsOnceAboutARejectedKey_AndReportsWhenItWorksAgain()
    {
        await _dailyReports.TurnOnAsync(UserId);
        _torn.Failure = TornKeyStatus.Invalid;
        await RunUntilAsync(Midnight.AddMinutes(95));

        _torn.Failure = null;
        await RunUntilAsync(Midnight.AddHours(3));

        Assert.Equal(2, _sender.Texts.Count); // the confirmation and one warning
        Assert.Equal([Midnight.AddMinutes(120)], _sender.Reports);
        Assert.Equal(6, _torn.Requests); // turned on, four rejections half an hour apart, then success
    }

    [Fact]
    public async Task WhenTurnedOnWhileTornIsUnavailable_TheFirstStatsAreOnlySaved()
    {
        _torn.Failure = TornKeyStatus.Unavailable;
        await _dailyReports.TurnOnAsync(UserId);

        _torn.Failure = null;
        await RunUntilAsync(Start.AddHours(1));

        Assert.Equal(Start.AddMinutes(5), (await _reports.GetAsync(UserId))?.LatestSnapshot?.TakenAt);
        Assert.Empty(_sender.Reports);
    }

    [Fact]
    public async Task ABlockedReport_IsTriedAgainEveryHour_WithoutAskingTornAgain()
    {
        await _dailyReports.TurnOnAsync(UserId);
        _sender.IsBlocked = true;
        await RunUntilAsync(Midnight.AddMinutes(90));

        _sender.IsBlocked = false;
        await RunUntilAsync(Midnight.AddHours(5));

        Assert.Equal([Midnight.AddHours(2)], _sender.Reports);
        Assert.Equal(2, _torn.Requests);
    }

    [Fact]
    public async Task AReportThatFailsToSend_IsTriedAgain_WithoutAskingTornAgain()
    {
        await _dailyReports.TurnOnAsync(UserId);
        _sender.IsFailing = true;
        await RunUntilAsync(Midnight.AddMinutes(7));

        _sender.IsFailing = false;
        await RunUntilAsync(Midnight.AddHours(1));

        Assert.Equal([Midnight.AddMinutes(10)], _sender.Reports);
        Assert.Equal(2, _torn.Requests);
    }

    [Fact]
    public async Task MakingAReportDueEarly_DoesNotReadStatsBeforeTheDailyTime()
    {
        await _dailyReports.TurnOnAsync(UserId);

        _clock.Now = Start.AddHours(1);
        await _reports.MakeDueAsync(UserId); // what registering a key does
        await _dailyReports.ProcessDueAsync();

        Assert.Equal(1, _torn.Requests);
        Assert.Empty(_sender.Reports);
        Assert.Equal(Midnight, (await _reports.GetAsync(UserId))?.NextCheckAt);
    }

    [Fact]
    public async Task TurningTheReportOff_StopsIt()
    {
        await _dailyReports.TurnOnAsync(UserId);

        await _reports.DeleteAsync(UserId);
        await RunUntilAsync(Midnight.AddDays(1));

        Assert.Empty(_sender.Reports);
        Assert.Equal(1, _torn.Requests);
    }

    [Fact]
    public async Task ForgettingTheUser_DeletesTheirSavedStats()
    {
        await _dailyReports.TurnOnAsync(UserId);

        await _users.DeleteAsync(UserId);

        Assert.Null(await _reports.GetAsync(UserId));
    }

    /// <summary>Processes due reports once a minute, from the clock's time up to and including the given one.</summary>
    private async Task RunUntilAsync(DateTimeOffset end)
    {
        for (; _clock.Now <= end; _clock.Now += TimeSpan.FromMinutes(1))
            await _dailyReports.ProcessDueAsync();
    }

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Reports a chosen networth and company addiction, or a chosen failure.</summary>
    private sealed class FakeTornClient : ITornClient
    {
        public long Networth { get; set; } = 1000;
        public TornKeyStatus? Failure { get; set; }
        public int Requests { get; private set; }

        /// <summary>The company addiction, or <see langword="null"/> if Torn doesn't say.</summary>
        public int? Addiction { get; set; } = 0;

        public Task<PersonalStatsResult> GetPersonalStatsAsync(string apiKey)
        {
            Requests++;

            if (Failure is { } failure)
                return Task.FromResult(new PersonalStatsResult(failure));

            var stats = new Dictionary<string, long>
            {
                [PersonalStats.Networth] = Networth,
                [PersonalStats.BattleStats] = 500
            };
            return Task.FromResult(new PersonalStatsResult(TornKeyStatus.Valid, stats));
        }

        public Task<PersonalStatsHistoryResult> GetPersonalStatsAtDateAsync(
            string apiKey, DateTimeOffset date, IReadOnlyCollection<string> stats) =>
            throw new NotSupportedException();

        public Task<TornKeyStatus> ValidateKeyAsync(string apiKey) => throw Unused();

        public Task<CooldownsResult> GetCooldownsAsync(string apiKey) => throw Unused();

        public Task<BarsResult> GetBarsAsync(string apiKey) => throw Unused();

        public Task<CompanyAddictionResult> GetCompanyAddictionAsync(string apiKey) =>
            Task.FromResult(Addiction is { } points
                ? new CompanyAddictionResult(TornKeyStatus.Valid, points)
                : new CompanyAddictionResult(TornKeyStatus.AccessLevelTooLow));

        private static NotSupportedException Unused() =>
            new("The daily report only uses personal stats and company addiction.");
    }

    /// <summary>
    /// Records the plain messages sent and when each report was sent. Sending can be blocked, and sending a report can
    /// fail.
    /// </summary>
    private sealed class FakeSender(TestClock clock) : IMessageSenderService
    {
        public bool IsBlocked { get; set; }
        public bool IsFailing { get; set; }
        public List<string> Texts { get; } = [];
        public List<DateTimeOffset> Reports { get; } = [];

        /// <summary>The words of the report sent most recently.</summary>
        public string LastReport { get; private set; } = "";

        /// <summary>The ID of the button under the report sent most recently.</summary>
        public string LastButtonId { get; private set; } = "";

        public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
            IReadOnlyList<MessageLink>? links = null, MessageAction? action = null)
        {
            if (IsBlocked) return Task.FromResult(false);

            Texts.Add(message);
            return Task.FromResult(true);
        }

        public Task<bool> TrySendDirectComponentsAsync(ulong userId,
            IReadOnlyList<IMessageComponentProperties> components)
        {
            if (IsFailing)
                return Task.FromException<bool>(new HttpRequestException("Discord is unavailable"));

            if (IsBlocked) return Task.FromResult(false);

            Reports.Add(clock.Now);
            LastReport = string.Join("\n", components
                .OfType<ComponentContainerProperties>()
                .SelectMany(container => container.Components)
                .OfType<TextDisplayProperties>()
                .Select(text => text.Content));
            LastButtonId = components
                .OfType<ComponentContainerProperties>()
                .SelectMany(container => container.Components)
                .OfType<ActionRowProperties>()
                .SelectMany(row => row.Components)
                .OfType<ButtonProperties>()
                .Single().CustomId;
            return Task.FromResult(true);
        }

        public Task SendMessageInChannelAsync(ulong channelId, string message) =>
            throw new NotSupportedException("Reports are sent by direct message.");
    }
}
