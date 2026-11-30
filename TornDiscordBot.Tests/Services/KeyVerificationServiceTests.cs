using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetCord.Rest;
using TornDiscordBot.Data;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Torn;
using TornDiscordBot.Security;
using TornDiscordBot.Services.ApiKey;

namespace TornDiscordBot.Tests.Services;

/// <summary>
/// Tests for <see cref="KeyVerificationService"/> with a real temporary SQLite database and a stand-in for Torn.
/// </summary>
public sealed class KeyVerificationServiceTests : IAsyncLifetime
{
    private const ulong UserId = 42;

    private static readonly DateTimeOffset Later = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-verify-tests-{Guid.NewGuid():N}.db");
    private readonly FakeTornClient _torn = new();
    private ServiceProvider _services = null!;
    private RegisteredUserRepository _users = null!;
    private ReminderRepository _reminders = null!;
    private DailyReportRepository _dailyReports = null!;
    private KeyVerificationService _keyVerificationService = null!;

    public async Task InitializeAsync()
    {
        _services = new ServiceCollection()
            .AddDbContextFactory<BotDbContext>(o => o.UseSqlite($"Data Source={_databasePath};Pooling=False"))
            .BuildServiceProvider();
        var factory = _services.GetRequiredService<IDbContextFactory<BotDbContext>>();

        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        _users = new RegisteredUserRepository(factory, new SecretProtector(RandomNumberGenerator.GetBytes(32)));
        _reminders = new ReminderRepository(factory);
        _dailyReports = new DailyReportRepository(factory);
        var keyWarnings = new KeyWarningService(
            _users, new QuietHoursRepository(factory), new UnusedSender(), TimeProvider.System);
        _keyVerificationService = new KeyVerificationService(
            _users, _reminders, _dailyReports, _torn, keyWarnings);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        File.Delete(_databasePath);
    }

    [Fact]
    public async Task VerifyAsync_SaysWhenTheUserIsNotRegistered()
    {
        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.Equal(new KeyVerificationResult(KeyStatus: null), verification);
        Assert.Equal(0, _torn.Requests);
    }

    [Fact]
    public async Task VerifyAsync_ResumesRemindersAndClearsTheWarning_WhenTheKeyWorks()
    {
        await RegisterWithPostponedReminderAsync(ReminderType.DrugCooldown);

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.Equal(new KeyVerificationResult(TornKeyStatus.Valid, IsResumingReminders: true), verification);
        Assert.Single(await _reminders.GetDueAsync(UserId, Later));
        Assert.False(await _users.IsRejectedKeyWarningSentAsync(UserId));
    }

    [Fact]
    public async Task VerifyAsync_DoesNotReportResuming_WhenTheUserWasNeverWarned()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown]);

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.False(verification.IsResumingReminders);
    }

    [Fact]
    public async Task VerifyAsync_DoesNotReportResuming_WhenNoRemindersAreOn()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        await _users.SetRejectedKeyWarningSentAsync(UserId, true);

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.False(verification.IsResumingReminders);
    }

    [Theory]
    [InlineData(TornKeyStatus.Invalid)]
    [InlineData(TornKeyStatus.AccessLevelTooLow)]
    [InlineData(TornKeyStatus.Unavailable)]
    public async Task VerifyAsync_ChangesNothing_WhenTheKeyCannotBeUsed(TornKeyStatus status)
    {
        await RegisterWithPostponedReminderAsync(ReminderType.DrugCooldown);
        _torn.TornKeyStatus = status;

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.Equal(new KeyVerificationResult(status), verification);
        Assert.Empty(await _reminders.GetDueAsync(UserId, Later));
        Assert.True(await _users.IsRejectedKeyWarningSentAsync(UserId));
    }

    [Theory]
    [InlineData(TornKeyStatus.Invalid, true)]
    [InlineData(TornKeyStatus.Valid, false)]
    [InlineData(TornKeyStatus.AccessLevelTooLow, false)]
    [InlineData(TornKeyStatus.Unavailable, false)]
    public async Task IsKeyRejectedAsync_IsTrueOnlyForAKeyTornRejects(TornKeyStatus status, bool expected)
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        _torn.TornKeyStatus = status;

        var rejected = await _keyVerificationService.IsKeyRejectedAsync(UserId, [ReminderType.DrugCooldown]);

        Assert.Equal(expected, rejected);
    }

    [Fact]
    public async Task IsKeyRejectedAsync_IsStillTrue_AfterTheDirectMessageWarning()
    {
        await RegisterWithPostponedReminderAsync(ReminderType.CompanyAddiction);
        _torn.TornKeyStatus = TornKeyStatus.Invalid;

        var rejected = await _keyVerificationService.IsKeyRejectedAsync(UserId, [ReminderType.CompanyAddiction]);

        Assert.True(rejected);
    }

    [Fact]
    public async Task IsKeyRejectedAsync_DoesNotAskTorn_WhenNoRemindersAreOn()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        _torn.TornKeyStatus = TornKeyStatus.Invalid;

        var rejected = await _keyVerificationService.IsKeyRejectedAsync(UserId, []);

        Assert.False(rejected);
        Assert.Equal(0, _torn.Requests);
    }

    [Theory]
    [InlineData(ReminderType.EnergyFull)]
    [InlineData(ReminderType.NerveFull)]
    public async Task VerifyAsync_ReportsMissingBarsAccess_WhenABarReminderIsOn(ReminderType type)
    {
        await RegisterWithPostponedReminderAsync(type);
        _torn.BarsStatus = TornKeyStatus.AccessLevelTooLow;

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.True(verification.IsMissingBarsAccess);
    }

    [Fact]
    public async Task IsMissingBarsAccessAsync_DoesNotAskForBars_WhenNoReminderNeedsThem()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        _torn.BarsStatus = TornKeyStatus.AccessLevelTooLow;

        var missing = await _keyVerificationService.IsMissingBarsAccessAsync(
            UserId, [ReminderType.DrugCooldown, ReminderType.BoosterCooldown]);

        Assert.False(missing);
        Assert.Equal(0, _torn.Requests);
    }

    [Fact]
    public async Task VerifyAsync_ReportsMissingCompanyAccess_WhenTheAddictionAlertIsOn()
    {
        await RegisterWithPostponedReminderAsync(ReminderType.CompanyAddiction);
        _torn.AddictionStatus = TornKeyStatus.AccessLevelTooLow;

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.True(verification.IsMissingCompanyAccess);
    }

    [Fact]
    public async Task IsMissingCompanyAccessAsync_DoesNotAskTorn_WhenTheAlertIsOff()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        _torn.AddictionStatus = TornKeyStatus.AccessLevelTooLow;

        var missing = await _keyVerificationService.IsMissingCompanyAccessAsync(
            UserId, [ReminderType.DrugCooldown, ReminderType.EnergyFull]);

        Assert.False(missing);
        Assert.Equal(0, _torn.Requests);
    }

    [Fact]
    public async Task VerifyAsync_MakesTheDailyReportDue()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        await _dailyReports.AddAsync(new DailyReport { DiscordUserId = UserId, NextCheckAt = Later.AddMinutes(30) });

        await _keyVerificationService.VerifyAsync(UserId);

        Assert.Equal([UserId], await _dailyReports.GetDueUserIdsAsync(Later));
    }

    [Theory]
    [InlineData(TornKeyStatus.AccessLevelTooLow, false, true)]
    [InlineData(TornKeyStatus.Valid, false, true)] // only the public stats
    [InlineData(TornKeyStatus.Valid, true, false)]
    [InlineData(TornKeyStatus.Unavailable, false, false)]
    public async Task VerifyAsync_ReportsMissingStatsAccess_WhenTheDailyReportIsOn(
        TornKeyStatus status, bool hasBattleStats, bool expected)
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        await _dailyReports.AddAsync(new DailyReport { DiscordUserId = UserId });
        var stats = new Dictionary<string, long> { [PersonalStats.Networth] = 100 };
        if (hasBattleStats) stats[PersonalStats.BattleStats] = 10;
        _torn.PersonalStats = new PersonalStatsResult(status, status == TornKeyStatus.Valid ? stats : null);

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.Equal(expected, verification.IsMissingStatsAccess);
    }

    [Fact]
    public async Task VerifyAsync_DoesNotAskForStats_WhenTheDailyReportIsOff()
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        _torn.PersonalStats = new PersonalStatsResult(TornKeyStatus.AccessLevelTooLow);

        var verification = await _keyVerificationService.VerifyAsync(UserId);

        Assert.False(verification.IsMissingStatsAccess);
        Assert.Equal(1, _torn.Requests); // only the check that the key works
    }

    /// <summary>
    /// Registers a user as they are after their key was rejected: warned, with a reminder that isn't due yet.
    /// </summary>
    private async Task RegisterWithPostponedReminderAsync(ReminderType type)
    {
        await _users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        await _users.SetRejectedKeyWarningSentAsync(UserId, true);
        await _reminders.SetEnabledTypesAsync(UserId, [type]);

        var reminder = Assert.Single(await _reminders.GetDueAsync(UserId, Later));
        reminder.NextCheckAt = Later.AddMinutes(30);
        await _reminders.UpdateAsync(reminder);
    }

    /// <summary>Answers with chosen key statuses and counts the requests.</summary>
    private sealed class FakeTornClient : ITornClient
    {
        public TornKeyStatus TornKeyStatus { get; set; } = TornKeyStatus.Valid;
        public TornKeyStatus BarsStatus { get; set; } = TornKeyStatus.Valid;
        public TornKeyStatus AddictionStatus { get; set; } = TornKeyStatus.Valid;
        public PersonalStatsResult PersonalStats { get; set; } = new(TornKeyStatus.Unavailable);
        public int Requests { get; private set; }

        public Task<PersonalStatsResult> GetPersonalStatsAsync(string apiKey)
        {
            Requests++;
            return Task.FromResult(PersonalStats);
        }

        public Task<PersonalStatsHistoryResult> GetPersonalStatsAtDateAsync(
            string apiKey, DateTimeOffset date, IReadOnlyCollection<string> stats) =>
            throw new NotSupportedException();

        public Task<CompanyAddictionResult> GetCompanyAddictionAsync(string apiKey)
        {
            Requests++;
            return Task.FromResult(new CompanyAddictionResult(AddictionStatus));
        }

        public Task<TornKeyStatus> ValidateKeyAsync(string apiKey)
        {
            Requests++;
            return Task.FromResult(TornKeyStatus);
        }

        public Task<CooldownsResult> GetCooldownsAsync(string apiKey) =>
            throw new NotSupportedException("Verification only validates the key.");

        public Task<BarsResult> GetBarsAsync(string apiKey)
        {
            Requests++;
            return Task.FromResult(new BarsResult(BarsStatus));
        }
    }

    /// <summary>Verification never sends a message.</summary>
    private sealed class UnusedSender : IMessageSenderService
    {
        public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
            IReadOnlyList<MessageLink>? links = null, MessageAction? action = null) =>
            throw new NotSupportedException("Verification replies to the user instead.");

        public Task<bool> TrySendDirectComponentsAsync(ulong userId,
            IReadOnlyList<IMessageComponentProperties> components) =>
            throw new NotSupportedException("Verification replies to the user instead.");

        public Task SendMessageInChannelAsync(ulong channelId, string message) =>
            throw new NotSupportedException("Verification replies to the user instead.");
    }
}
