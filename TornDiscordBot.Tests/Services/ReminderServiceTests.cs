using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NetCord.Rest;
using TornDiscordBot.Data;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Models.Torn;
using TornDiscordBot.Security;
using TornDiscordBot.Services.ApiKey;
using TornDiscordBot.Services.Reminders;

namespace TornDiscordBot.Tests.Services;

/// <summary>
/// Integration tests for cooldown reminders, using a real temporary SQLite database, a controllable clock,
/// and stand-ins for Torn and Discord. Only the drug reminder is on unless a test changes it.
/// </summary>
public sealed class ReminderServiceTests : IAsyncLifetime
{
    private const string Key = "AbCdEfGh12345678";
    private const ulong UserId = 42;

    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-reminder-tests-{Guid.NewGuid():N}.db");
    private readonly TestClock _clock = new() { Now = Start };
    private readonly FakeTornClient _torn;
    private readonly FakeSender _sender;
    private ServiceProvider _services = null!;
    private RegisteredUserRepository _users = null!;
    private ReminderRepository _reminders = null!;
    private QuietHoursRepository _quietHours = null!;
    private ReminderService _reminderService = null!;

    public ReminderServiceTests()
    {
        _torn = new FakeTornClient(_clock);
        _sender = new FakeSender(_clock);
    }

    public async Task InitializeAsync()
    {
        _services = new ServiceCollection()
            .AddDbContextFactory<BotDbContext>(o => o.UseSqlite($"Data Source={_databasePath}"))
            .BuildServiceProvider();
        var factory = _services.GetRequiredService<IDbContextFactory<BotDbContext>>();

        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        _users = new RegisteredUserRepository(factory, new SecretProtector(RandomNumberGenerator.GetBytes(32)));
        _reminders = new ReminderRepository(factory);
        _quietHours = new QuietHoursRepository(factory);
        var keyWarnings = new KeyWarningService(_users, _quietHours, _sender, _clock);
        _reminderService = new ReminderService(_reminders, _users, _quietHours, _torn, _sender, keyWarnings, _clock,
            NullLogger<ReminderService>.Instance);

        await _users.SaveTornApiKeyAsync(UserId, Key);
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown]);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();

        using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
            SqliteConnection.ClearPool(connection);

        File.Delete(_databasePath);
    }

    [Fact]
    public async Task SendsWhenCooldownEnds_ThenRepeatsOnceAfter15Minutes_ByDefault()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], _sender.SentAfter);
        const string expected = "Your drug cooldown is over.";
        Assert.All(_sender.Messages, message => Assert.Equal((UserId, expected), message));
    }

    [Fact]
    public async Task SendsNothing_WhenNoCooldownHasBeenSeen()
    {
        await SnoozeAsync(repeats: 5, minutes: 5);

        await RunUntilAsync(Hours(24));

        Assert.Empty(_sender.Messages);
    }

    [Theory]
    [InlineData(0, 15, new[] { 60 })]
    [InlineData(1, 120, new[] { 60, 180 })]
    [InlineData(3, 30, new[] { 60, 90, 120, 150 })]
    [InlineData(5, 5, new[] { 60, 65, 70, 75, 80, 85 })]
    public async Task RepeatsAsTheUserChose(int repeats, int minutes, int[] expectedMinutes)
    {
        await SnoozeAsync(repeats, minutes);
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal(expectedMinutes.Select(minute => TimeSpan.FromMinutes(minute)), _sender.SentAfter);
    }

    [Fact]
    public async Task EachUser_HasTheirOwnSnooze()
    {
        const ulong otherUserId = 43;
        await _users.SaveTornApiKeyAsync(otherUserId, Key);
        await _reminders.SetEnabledTypesAsync(otherUserId, [ReminderType.DrugCooldown]);
        await _users.SaveSnoozeSettingsAsync(otherUserId, new SnoozeSettings(0, TimeSpan.FromMinutes(15)));
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal(2, _sender.Messages.Count(message => message.UserId == UserId));
        Assert.Single(_sender.Messages, message => message.UserId == otherUserId);
    }

    [Fact]
    public async Task ChoosingFewerRepeats_StopsTheRest_EvenIfMoreAreChosenAgain()
    {
        await SnoozeAsync(repeats: 5, minutes: 30);
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 35));

        await SnoozeAsync(repeats: 0, minutes: 30);
        await RunUntilAsync(Hours(3));
        await SnoozeAsync(repeats: 5, minutes: 30);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 30)], _sender.SentAfter);
    }

    [Fact]
    public async Task ChoosingMoreRepeats_WhileRepeating_AddsThem()
    {
        await SnoozeAsync(repeats: 1, minutes: 60);
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 30));

        await SnoozeAsync(repeats: 2, minutes: 60);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(2), Hours(3)], _sender.SentAfter);
    }

    [Fact]
    public async Task ChoosingMoreRepeats_AfterTheLastMessage_AppliesOnlyToTheNextWait()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(3));

        await SnoozeAsync(repeats: 2, minutes: 15);
        await RunUntilAsync(Hours(5));
        _torn.DrugCooldownEndsAt = Start + Hours(6);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15), Hours(6), Hours(6, 15), Hours(6, 30)], _sender.SentAfter);
    }

    [Fact]
    public async Task NewTimeBetweenRepeats_AppliesToTheRepeatThatIsWaiting()
    {
        await SnoozeAsync(repeats: 1, minutes: 120);
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 30));

        await SnoozeAsync(repeats: 1, minutes: 15);
        await RunUntilAsync(Hours(24));

        // The repeat is already overdue, so it goes at the next routine check.
        Assert.Equal([Hours(1), Hours(1, 35)], _sender.SentAfter);
    }

    [Fact]
    public async Task MessageDueDuringQuietHours_IsSentWhenTheyEnd_ThenRepeats()
    {
        await QuietOnThursdayAsync(from: 1, until: 7);
        _torn.DrugCooldownEndsAt = Start + Hours(2);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(7), Hours(7, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task RepeatDueDuringQuietHours_FollowsThemAfterwards()
    {
        await SnoozeAsync(repeats: 2, minutes: 60);
        await QuietOnThursdayAsync(from: 2, until: 5);
        _torn.DrugCooldownEndsAt = Start + Hours(1, 30);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1, 30), Hours(5), Hours(6)], _sender.SentAfter);
    }

    [Fact]
    public async Task HeldReminder_IsNotCheckedAgainUntilQuietHoursEnd()
    {
        await QuietOnThursdayAsync(from: 1, until: 7);
        _torn.DrugCooldownEndsAt = Start + Hours(2);

        await RunUntilAsync(Hours(6, 59));

        Assert.Equal(2, _torn.Requests);
        Assert.Empty(_sender.Messages);
    }

    [Fact]
    public async Task HeldReminder_IsDropped_IfANewCooldownIsRunningWhenQuietHoursEnd()
    {
        await QuietOnThursdayAsync(from: 1, until: 7);
        _torn.DrugCooldownEndsAt = Start + Hours(2);
        await RunUntilAsync(Hours(3));

        _torn.DrugCooldownEndsAt = Start + Hours(10);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(10), Hours(10, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task CooldownThatComesAndGoesDuringQuietHours_IsStillReminded()
    {
        await QuietOnThursdayAsync(from: 1, until: 7);
        await RunUntilAsync(Hours(2));

        _torn.DrugCooldownEndsAt = Start + Hours(5);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(7), Hours(7, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task QuietHours_AreInTheUsersTimeZone()
    {
        // The start is Wednesday 19:00 in New York, so this is 01:00 to 04:00 after it.
        await _quietHours.SaveAsync(UserId, new QuietHours("America/New_York", [])
            .WithDays([DayOfWeek.Wednesday], new TimeOnly(20, 0), new TimeOnly(23, 0)));
        _torn.DrugCooldownEndsAt = Start + Hours(2);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(4), Hours(4, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task ClearingQuietHours_AndMakingRemindersDue_SendsAHeldReminder()
    {
        await QuietOnThursdayAsync(from: 1, until: 7);
        _torn.DrugCooldownEndsAt = Start + Hours(2);
        await RunUntilAsync(Hours(3));

        await _quietHours.SaveAsync(UserId, QuietHours.Default);
        await _reminders.MakeDueAsync(UserId); // what saving quiet hours does
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(3, 1), Hours(3, 16)], _sender.SentAfter);
    }

    [Fact]
    public async Task RejectedKeyWarning_WaitsForQuietHoursToEnd()
    {
        await QuietOnThursdayAsync(from: 0, until: 2);
        _torn.Failure = TornKeyStatus.Invalid;

        await RunUntilAsync(Hours(5));

        Assert.Equal([Hours(2)], _sender.SentAfter);
    }

    [Fact]
    public async Task DoesNothing_WhenReminderIsOff()
    {
        await _reminders.SetEnabledTypesAsync(UserId, []);
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Empty(_sender.Messages);
        Assert.Equal(0, _torn.Requests);
    }

    [Fact]
    public async Task TurningReminderOff_StopsMessages()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        await _reminders.SetEnabledTypesAsync(UserId, []);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1)], _sender.SentAfter);
    }

    [Fact]
    public async Task ChoosingAReminderThatIsAlreadyOn_KeepsItsProgress()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown]);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task NewCooldown_RestartsReminders()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        _torn.DrugCooldownEndsAt = Start + Hours(7); // the user takes another drug after the first message
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(7), Hours(7, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task DoesNotAskTornAgain_UntilCooldownEnds()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(6);

        await RunUntilAsync(Hours(5, 59));

        Assert.Equal(1, _torn.Requests);
    }

    [Fact]
    public async Task FailedMessage_IsRetried()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        _sender.FailFor = UserId;
        await RunUntilAsync(Hours(1, 2));

        _sender.FailFor = null;
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1, 3), Hours(1, 18)], _sender.SentAfter);
    }

    [Fact]
    public async Task OneUsersFailure_DoesNotStopOthers()
    {
        const ulong otherUserId = 43;
        await _users.SaveTornApiKeyAsync(otherUserId, Key);
        await _reminders.SetEnabledTypesAsync(otherUserId, [ReminderType.DrugCooldown]);
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        _sender.FailFor = UserId;

        await RunUntilAsync(Hours(1));

        var (recipient, _) = Assert.Single(_sender.Messages);
        Assert.Equal(otherUserId, recipient);
    }

    [Fact]
    public async Task BlockedMessage_IsTriedOnlyOnceAnHour()
    {
        _sender.BlockedBy = UserId;
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(3));

        Assert.Equal(4, _torn.Requests); // at 0 hours, when the cooldown is first seen, then at 1, 2 and 3 hours
        Assert.Empty(_sender.Messages);
    }

    [Fact]
    public async Task BlockedMessage_IsSentAfterUnblocking_WithItsRepeats()
    {
        _sender.BlockedBy = UserId;
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 30));

        _sender.BlockedBy = null;
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(2), Hours(2, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task TornUnavailable_DelaysRemindersWithoutLosingProgress()
    {
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        _torn.Failure = TornKeyStatus.Unavailable;
        await RunUntilAsync(Hours(2));

        _torn.Failure = null;
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(2, 5)], _sender.SentAfter);
    }

    [Theory]
    [InlineData(TornKeyStatus.Invalid)]
    [InlineData(TornKeyStatus.AccessLevelTooLow)]
    public async Task RejectedKey_IsTriedOnlyEvery30Minutes(TornKeyStatus rejection)
    {
        _torn.Failure = rejection;

        await RunUntilAsync(Hours(3));

        Assert.Equal(7, _torn.Requests); // every 30 minutes, from 0 to 3 hours
    }

    [Fact]
    public async Task MakingRemindersDue_TriesAFixedKeyOnTheNextRun()
    {
        _torn.Failure = TornKeyStatus.Invalid;
        await RunUntilAsync(Hours(0));

        _torn.Failure = null;
        await _reminders.MakeDueAsync(UserId); // what registering a key does
        await RunUntilAsync(Hours(0, 1));

        Assert.Equal(2, _torn.Requests);
    }

    [Fact]
    public async Task InvalidKey_SendsOneWarning_WithButtonsToFixTheKey()
    {
        await _reminders.SetEnabledTypesAsync(UserId, Enum.GetValues<ReminderType>());
        _torn.Failure = TornKeyStatus.Invalid;
        _torn.BarsFailure = TornKeyStatus.Invalid;

        await RunUntilAsync(Hours(5));

        var (recipient, message) = Assert.Single(_sender.Messages);
        Assert.Equal(UserId, recipient);
        Assert.Contains("rejected your API key", message);
        var links = Assert.Single(_sender.Links);
        Assert.Equal(["Create a new key", "API settings"], links.Select(link => link.Label));
        Assert.Equal(TornUrls.CreateKey, links[0].Url);
        Assert.Equal("Check my key", Assert.Single(_sender.Actions)?.Label);
    }

    [Theory]
    [InlineData(TornKeyStatus.Unavailable)]
    [InlineData(TornKeyStatus.AccessLevelTooLow)]
    public async Task OtherFailures_SendNoWarning(TornKeyStatus failure)
    {
        _torn.Failure = failure;

        await RunUntilAsync(Hours(5));

        Assert.Empty(_sender.Messages);
    }

    [Fact]
    public async Task KeyThatWorkedAgain_IsWarnedAboutIfRejectedAgain()
    {
        _torn.Failure = TornKeyStatus.Invalid;
        await RunUntilAsync(Hours(2));

        _torn.Failure = null; // the user unpauses the key
        await RunUntilAsync(Hours(4));
        _torn.Failure = TornKeyStatus.Invalid;
        await RunUntilAsync(Hours(8));

        Assert.Equal([Hours(0), Hours(4, 5)], _sender.SentAfter);
    }

    [Fact]
    public async Task NewKey_IsWarnedAboutIfRejected()
    {
        _torn.Failure = TornKeyStatus.Invalid;
        await RunUntilAsync(Hours(0));

        await _users.SaveTornApiKeyAsync(UserId, Key);
        await RunUntilAsync(Hours(5));

        Assert.Equal([Hours(0), Hours(0, 30)], _sender.SentAfter);
    }

    [Fact]
    public async Task BlockedKeyWarning_IsSentAfterUnblocking()
    {
        _torn.Failure = TornKeyStatus.Invalid;
        _sender.BlockedBy = UserId;
        await RunUntilAsync(Hours(1, 30));

        _sender.BlockedBy = null;
        await RunUntilAsync(Hours(5));

        Assert.Equal([Hours(2)], _sender.SentAfter);
    }

    [Fact]
    public async Task KeyWarningThatFailsToSend_DoesNotRepeatTheTornRequestsEveryMinute()
    {
        _torn.Failure = TornKeyStatus.Invalid;
        _sender.FailFor = UserId;

        await RunUntilAsync(Hours(2));

        Assert.Equal(5, _torn.Requests); // every 30 minutes, from 0 to 2 hours
    }

    [Fact]
    public async Task BoosterReminder_FollowsTheSameSchedule()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.BoosterCooldown]);
        _torn.BoosterCooldownEndsAt = Start + Hours(2);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(2), Hours(2, 15)], _sender.SentAfter);
        const string expected = "Your booster cooldown is over.";
        Assert.All(_sender.Messages, message => Assert.Equal((UserId, expected), message));
    }

    [Fact]
    public async Task EachReminder_FollowsItsOwnCooldown()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown, ReminderType.BoosterCooldown]);
        _torn.DrugCooldownEndsAt = Start + Hours(1);
        _torn.BoosterCooldownEndsAt = Start + Hours(3);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], SentAfter("drug"));
        Assert.Equal([Hours(3), Hours(3, 15)], SentAfter("booster"));
    }

    [Fact]
    public async Task BoosterCooldown_IsIgnored_WhenOnlyTheDrugReminderIsOn()
    {
        _torn.BoosterCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Empty(_sender.Messages);
    }

    [Fact]
    public async Task RemindersDueTogether_ShareOneTornRequest()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown, ReminderType.BoosterCooldown]);
        _torn.DrugCooldownEndsAt = Start + Hours(6);
        _torn.BoosterCooldownEndsAt = Start + Hours(6);

        await RunUntilAsync(Hours(6));

        Assert.Equal(2, _torn.Requests); // one when first seen and one when both cooldowns end
        Assert.Equal(2, _sender.Messages.Count);
    }

    [Fact]
    public async Task EnergyReminder_FollowsTheSameSchedule()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.EnergyFullAt = Start + Hours(2);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(2), Hours(2, 15)], _sender.SentAfter);
        const string expected = "Your energy is full.";
        Assert.All(_sender.Messages, message => Assert.Equal((UserId, expected), message));
    }

    [Fact]
    public async Task SpendingEnergyBeforeItIsFull_DelaysTheReminder()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.EnergyFullAt = Start + Hours(1);
        await RunUntilAsync(Hours(0, 30));

        _torn.EnergyFullAt = Start + Hours(3);
        await RunUntilAsync(Hours(3));

        Assert.Equal([Hours(3)], _sender.SentAfter);
    }

    [Fact]
    public async Task SpendingEnergyAfterAMessage_RestartsReminders()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.EnergyFullAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        _torn.EnergyFullAt = Start + Hours(7);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(7), Hours(7, 15)], _sender.SentAfter);
    }

    [Theory]
    [InlineData(150, 2)]
    [InlineData(151, 0)]
    public async Task EnergyCountsAsStacked_OnlyAbove150(int energy, int expectedMessages)
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.EnergyFullAt = Start + Hours(1);
        await RunUntilAsync(Hours(0, 30));

        _torn.Energy = energy;
        await RunUntilAsync(Hours(24));

        Assert.Equal(expectedMessages, _sender.Messages.Count);
    }

    [Fact]
    public async Task StackedEnergy_PausesMessages_AndStartsThemAgainAt150()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.EnergyFullAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        _torn.Energy = 250;
        await RunUntilAsync(Hours(2));
        _torn.Energy = 150;
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(2, 5), Hours(2, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task EnergyStackedFromTheStart_IsRemindedWhenItDropsTo150()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.Energy = 400;
        await RunUntilAsync(Hours(5));

        _torn.Energy = 150;
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(5, 5), Hours(5, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task SpendingStackedEnergy_RemindsAgainWhenFull()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull]);
        _torn.Energy = 400;
        await RunUntilAsync(Hours(5));

        _torn.Energy = 0;
        _torn.EnergyFullAt = Start + Hours(10);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(10), Hours(10, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task StackedEnergy_DoesNotAffectCooldownReminders()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown, ReminderType.EnergyFull]);
        _torn.Energy = 400;
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task CooldownReminders_DoNotRequestBars()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown, ReminderType.BoosterCooldown]);

        await RunUntilAsync(Hours(1));

        Assert.Equal(0, _torn.BarsRequests);
    }

    [Fact]
    public async Task BarReminders_DoNotRequestCooldowns()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull, ReminderType.NerveFull]);

        await RunUntilAsync(Hours(1));

        Assert.Equal(0, _torn.Requests);
    }

    [Fact]
    public async Task NerveReminder_FollowsTheSameSchedule()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.NerveFull]);
        _torn.NerveFullAt = Start + Hours(2);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(2), Hours(2, 15)], _sender.SentAfter);
        const string expected = "Your nerve is full.";
        Assert.All(_sender.Messages, message => Assert.Equal((UserId, expected), message));
        Assert.All(_sender.Links, links => Assert.Equal(["Crimes", "Jail"], links.Select(link => link.Label)));
    }

    [Fact]
    public async Task SpendingNerveAfterAMessage_RestartsReminders()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.NerveFull]);
        _torn.NerveFullAt = Start + Hours(1);
        await RunUntilAsync(Hours(1, 4));

        _torn.NerveFullAt = Start + Hours(7);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(7), Hours(7, 15)], _sender.SentAfter);
    }

    [Fact]
    public async Task EnergyAndNerve_FollowTheirOwnBars()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull, ReminderType.NerveFull]);
        _torn.EnergyFullAt = Start + Hours(1);
        _torn.NerveFullAt = Start + Hours(3);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], SentAfter("energy"));
        Assert.Equal([Hours(3), Hours(3, 15)], SentAfter("nerve"));
    }

    [Fact]
    public async Task EnergyAndNerveDueTogether_ShareOneTornRequest()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull, ReminderType.NerveFull]);
        _torn.EnergyFullAt = Start + Hours(6);
        _torn.NerveFullAt = Start + Hours(6);

        await RunUntilAsync(Hours(6));

        Assert.Equal(2, _torn.BarsRequests); // one when first seen and one when both bars are full
        Assert.Equal(2, _sender.Messages.Count);
    }

    [Fact]
    public async Task StackedEnergy_DoesNotAffectNerve()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.EnergyFull, ReminderType.NerveFull]);
        _torn.Energy = 400;
        _torn.NerveFullAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], _sender.SentAfter);
        Assert.All(_sender.Messages, message => Assert.Contains("nerve", message.Message));
    }

    [Fact]
    public async Task KeyWithoutBarsAccess_StillSendsCooldownReminders()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.DrugCooldown, ReminderType.EnergyFull]);
        _torn.BarsFailure = TornKeyStatus.AccessLevelTooLow;
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], _sender.SentAfter);
        Assert.Equal(49, _torn.BarsRequests); // every 30 minutes, from 0 to 24 hours
    }

    [Theory]
    [InlineData(9, 0)]
    [InlineData(10, 2)]
    [InlineData(25, 2)]
    public async Task AddictionAlert_IsSentFromTheDefaultThresholdOf10(int addiction, int expectedMessages)
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        _torn.Addiction = addiction;

        await RunUntilAsync(Hours(24));

        Assert.Equal(expectedMessages, _sender.Messages.Count);
    }

    [Fact]
    public async Task AddictionAlert_SaysTheNumbersAndLinksToTheTravelAgency()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        await _users.SaveAddictionThresholdAsync(UserId, 7);
        _torn.Addiction = 8;

        await RunUntilAsync(Hours(1));

        var message = Assert.Single(_sender.Messages);
        Assert.Equal((UserId, "Your company addiction is 8. Your threshold is 7."), message);
        Assert.Equal(TornUrls.TravelAgency, Assert.Single(Assert.Single(_sender.Links)).Url);
    }

    [Fact]
    public async Task AddictionAlert_IsCheckedAndSentOnceADay_At1820()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        await RunUntilAsync(Hours(0, 30));

        _torn.Addiction = 10;
        await RunUntilAsync(Hours(72));

        Assert.Equal([Hours(18, 20), Hours(42, 20), Hours(66, 20)], _sender.SentAfter);
        Assert.Equal(4, _torn.AddictionRequests); // when turned on, then once a day
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task AddictionAlert_DoesNotFollowSnooze(int repeats)
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        await SnoozeAsync(repeats, minutes: 5);
        _torn.Addiction = 10;

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(0), Hours(18, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task AddictionAlert_StopsBelowTheThreshold_AndStartsAgainAboveIt()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        _torn.Addiction = 12;
        await RunUntilAsync(Hours(24));

        _torn.Addiction = 0;
        await RunUntilAsync(Hours(48));
        _torn.Addiction = 10;
        await RunUntilAsync(Hours(72));

        Assert.Equal([Hours(0), Hours(18, 20), Hours(66, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task AddictionAlert_IsNotRepeated_WhenRemindersAreMadeDue()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        _torn.Addiction = 12;
        await RunUntilAsync(Hours(19));

        await _reminders.MakeDueAsync(UserId);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(0), Hours(18, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task AddictionAlert_IsRetried_WhenTornFailsAtTheDailyCheck()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        _torn.Addiction = 12;
        await RunUntilAsync(Hours(18));

        _torn.AddictionFailure = TornKeyStatus.Unavailable;
        await RunUntilAsync(Hours(18, 22));
        _torn.AddictionFailure = null;
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(0), Hours(18, 25)], _sender.SentAfter);
    }

    [Fact]
    public async Task RestartingTheAddictionAlert_SendsItAgain()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        _torn.Addiction = 12;
        await RunUntilAsync(Hours(0, 30));

        await _users.SaveAddictionThresholdAsync(UserId, 11);
        await _reminders.RestartAsync(UserId, ReminderType.CompanyAddiction);
        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(0), Hours(0, 31), Hours(18, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task AddictionAlert_WaitsForQuietHoursToEnd_ThenReturnsToTheDailyCheck()
    {
        await _reminders.SetEnabledTypesAsync(UserId, [ReminderType.CompanyAddiction]);
        await QuietOnThursdayAsync(from: 18, until: 20);
        _torn.Addiction = 12;

        await RunUntilAsync(Hours(48));

        Assert.Equal([Hours(0), Hours(20), Hours(42, 20)], _sender.SentAfter);
    }

    [Fact]
    public async Task KeyWithoutCompanyAccess_StillSendsCooldownReminders_WithoutAKeyWarning()
    {
        await _reminders.SetEnabledTypesAsync(
            UserId, [ReminderType.DrugCooldown, ReminderType.CompanyAddiction]);
        _torn.AddictionFailure = TornKeyStatus.AccessLevelTooLow;
        _torn.DrugCooldownEndsAt = Start + Hours(1);

        await RunUntilAsync(Hours(24));

        Assert.Equal([Hours(1), Hours(1, 15)], _sender.SentAfter);
        Assert.Equal(49, _torn.AddictionRequests); // every 30 minutes, from 0 to 24 hours
    }

    [Fact]
    public async Task OtherReminders_DoNotRequestAddiction()
    {
        await RunUntilAsync(Hours(1));

        Assert.Equal(0, _torn.AddictionRequests);
    }

    [Fact]
    public async Task DeletingUser_RemovesTheirReminder()
    {
        await _users.DeleteAsync(UserId);

        Assert.Empty(await _reminders.GetEnabledTypesAsync(UserId));
    }

    /// <summary>When the messages mentioning a word were sent.</summary>
    private IEnumerable<TimeSpan> SentAfter(string word) =>
        _sender.Messages.Zip(_sender.SentAfter)
            .Where(sent => sent.First.Message.Contains(word))
            .Select(sent => sent.Second);

    private static TimeSpan Hours(int hours, int minutes = 0) => new(hours, minutes, 0);

    /// <summary>Gives the user quiet hours in Torn time on the day the test starts, a Thursday.</summary>
    private Task QuietOnThursdayAsync(int from, int until) =>
        _quietHours.SaveAsync(UserId, QuietHours.Default.WithDays(
            [DayOfWeek.Thursday], new TimeOnly(from, 0), new TimeOnly(until, 0)));

    /// <summary>Sets how the user's reminders repeat.</summary>
    private Task SnoozeAsync(int repeats, int minutes) =>
        _users.SaveSnoozeSettingsAsync(UserId, new SnoozeSettings(repeats, TimeSpan.FromMinutes(minutes)));

    /// <summary>Runs the service once a minute, as the background service does, up to and including the given time.</summary>
    private async Task RunUntilAsync(TimeSpan sinceStart)
    {
        for (; _clock.Now <= Start + sinceStart; _clock.Now += TimeSpan.FromMinutes(1))
            await _reminderService.ProcessDueAsync();
    }

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Reports cooldowns and bars based on the test clock, or chosen failures.</summary>
    private sealed class FakeTornClient(TestClock clock) : ITornClient
    {
        public DateTimeOffset DrugCooldownEndsAt { get; set; } = Start;
        public DateTimeOffset BoosterCooldownEndsAt { get; set; } = Start;
        public DateTimeOffset EnergyFullAt { get; set; } = Start;
        public int Energy { get; set; } = 150;
        public DateTimeOffset NerveFullAt { get; set; } = Start;
        public TornKeyStatus? Failure { get; set; }
        public TornKeyStatus? BarsFailure { get; set; }
        public int Requests { get; private set; }
        public int BarsRequests { get; private set; }
        public int Addiction { get; set; }
        public TornKeyStatus? AddictionFailure { get; set; }
        public int AddictionRequests { get; private set; }

        public Task<CompanyAddictionResult> GetCompanyAddictionAsync(string apiKey)
        {
            AddictionRequests++;

            return Task.FromResult((AddictionFailure ?? Failure) is { } failure
                ? new CompanyAddictionResult(failure)
                : new CompanyAddictionResult(TornKeyStatus.Valid, Addiction));
        }

        public async Task<TornKeyStatus> ValidateKeyAsync(string apiKey) =>
            (await GetCooldownsAsync(apiKey)).TornKeyStatus;

        public Task<CooldownsResult> GetCooldownsAsync(string apiKey)
        {
            Requests++;

            if (Failure is { } failure)
                return Task.FromResult(new CooldownsResult(failure));

            var cooldowns = new Cooldowns(Remaining(DrugCooldownEndsAt), Remaining(BoosterCooldownEndsAt));
            return Task.FromResult(new CooldownsResult(TornKeyStatus.Valid, cooldowns));
        }

        public Task<BarsResult> GetBarsAsync(string apiKey)
        {
            BarsRequests++;

            if (BarsFailure is { } failure)
                return Task.FromResult(new BarsResult(failure));

            var bars = new Bars(Energy, Remaining(EnergyFullAt), Remaining(NerveFullAt));
            return Task.FromResult(new BarsResult(TornKeyStatus.Valid, bars));
        }

        public Task<PersonalStatsResult> GetPersonalStatsAsync(string apiKey) =>
            throw new NotSupportedException("Reminders don't use personal stats.");

        public Task<PersonalStatsHistoryResult> GetPersonalStatsAtDateAsync(
            string apiKey, DateTimeOffset date, IReadOnlyCollection<string> stats) =>
            throw new NotSupportedException();

        private TimeSpan Remaining(DateTimeOffset endsAt) =>
            endsAt > clock.Now ? endsAt - clock.Now : TimeSpan.Zero;
    }

    /// <summary>Records messages and when they were sent. Sending to one user can fail or be blocked.</summary>
    private sealed class FakeSender(TestClock clock) : IMessageSenderService
    {
        public ulong? FailFor { get; set; }
        public ulong? BlockedBy { get; set; }
        public List<(ulong UserId, string Message)> Messages { get; } = [];
        public List<TimeSpan> SentAfter { get; } = [];
        public List<IReadOnlyList<MessageLink>> Links { get; } = [];
        public List<MessageAction?> Actions { get; } = [];

        public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
            IReadOnlyList<MessageLink>? links = null, MessageAction? action = null)
        {
            if (userId == FailFor)
                return Task.FromException<bool>(new HttpRequestException("Discord is unavailable"));

            if (userId == BlockedBy)
                return Task.FromResult(false);

            Messages.Add((userId, message));
            SentAfter.Add(clock.Now - Start);
            Links.Add(links ?? []);
            Actions.Add(action);
            return Task.FromResult(true);
        }

        public Task<bool> TrySendDirectComponentsAsync(ulong userId,
            IReadOnlyList<IMessageComponentProperties> components) =>
            throw new NotSupportedException("Reminders are plain messages.");

        public Task SendMessageInChannelAsync(ulong channelId, string message) =>
            throw new NotSupportedException("Reminders are sent by direct message.");
    }
}
