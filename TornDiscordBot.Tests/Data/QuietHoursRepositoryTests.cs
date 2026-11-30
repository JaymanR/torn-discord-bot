using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using TornDiscordBot.Data;
using TornDiscordBot.Entities;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Security;

namespace TornDiscordBot.Tests.Data;

/// <summary>Tests for <see cref="QuietHoursRepository"/> against a real, temporary SQLite database.</summary>
public sealed class QuietHoursRepositoryTests : IAsyncLifetime
{
    private const string Key = "AbCdEfGh12345678";
    private const ulong User = 100_000_000_000_000_001;
    private const ulong OtherUser = ulong.MaxValue - 1;

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-quiet-tests-{Guid.NewGuid():N}.db");
    private ServiceProvider _services = null!;
    private IDbContextFactory<BotDbContext> _factory = null!;
    private RegisteredUserRepository _users = null!;
    private QuietHoursRepository _repository = null!;

    public async Task InitializeAsync()
    {
        _services = new ServiceCollection()
            .AddDbContextFactory<BotDbContext>(o => o.UseSqlite($"Data Source={_databasePath};Pooling=False"))
            .BuildServiceProvider();
        _factory = _services.GetRequiredService<IDbContextFactory<BotDbContext>>();

        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        _users = new RegisteredUserRepository(_factory, new SecretProtector(RandomNumberGenerator.GetBytes(32)));
        await _users.SaveTornApiKeyAsync(User, Key);
        await _users.SaveTornApiKeyAsync(OtherUser, Key);
        _repository = new QuietHoursRepository(_factory);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        File.Delete(_databasePath);
    }

    [Fact]
    public async Task GetAsync_ReturnsTheDefault_UntilAChoiceIsSaved()
    {
        var quietHours = await _repository.GetAsync(User);

        Assert.Equal(QuietHours.TornTimeZoneId, quietHours.TimeZoneId);
        Assert.Empty(quietHours.Periods);
    }

    [Fact]
    public async Task SaveAsync_StoresTheChoiceForThatUserOnly()
    {
        var choice = new QuietHours("Europe/London",
        [
            new QuietPeriod { Day = DayOfWeek.Monday, From = new TimeOnly(23, 0), Until = new TimeOnly(7, 0) },
            new QuietPeriod { Day = DayOfWeek.Sunday, From = new TimeOnly(1, 0), Until = new TimeOnly(9, 0) }
        ]);

        await _repository.SaveAsync(User, choice);

        await AssertStoredAsync(User, choice);
        await AssertStoredAsync(OtherUser, QuietHours.Default);
    }

    [Fact]
    public async Task SaveAsync_ReplacesWhatWasStored()
    {
        await _repository.SaveAsync(User, QuietHours.Default.WithDays(
            [DayOfWeek.Monday, DayOfWeek.Tuesday], new TimeOnly(23, 0), new TimeOnly(7, 0)));
        var choice = QuietHours.Default.WithDays([DayOfWeek.Monday], new TimeOnly(1, 0), new TimeOnly(2, 0));

        await _repository.SaveAsync(User, choice);

        await AssertStoredAsync(User, choice);
    }

    [Fact]
    public async Task SaveAsync_DoesNotRegisterAUser()
    {
        const ulong stranger = 7;

        await _repository.SaveAsync(stranger, QuietHours.Default.WithDays(
            [DayOfWeek.Monday], new TimeOnly(1, 0), new TimeOnly(2, 0)));

        Assert.False(await _users.IsRegisteredAsync(stranger));
        await AssertStoredAsync(stranger, QuietHours.Default);
    }

    [Fact]
    public async Task ReplacingTheApiKey_KeepsQuietHours()
    {
        var choice = new QuietHours("Asia/Tokyo", [])
            .WithDays([DayOfWeek.Monday], new TimeOnly(1, 0), new TimeOnly(2, 0));
        await _repository.SaveAsync(User, choice);

        await _users.SaveTornApiKeyAsync(User, "ZyXwVuTs87654321");

        await AssertStoredAsync(User, choice);
    }

    [Fact]
    public async Task DeletingTheUser_RemovesTheirQuietHours()
    {
        await _repository.SaveAsync(User, QuietHours.Default.WithDays(
            [DayOfWeek.Monday], new TimeOnly(1, 0), new TimeOnly(2, 0)));

        await _users.DeleteAsync(User);

        await using var db = await _factory.CreateDbContextAsync();
        Assert.Empty(await db.QuietPeriods.ToListAsync());
    }

    [Fact]
    public async Task Migrating_PutsEarlierUsersInTornTime()
    {
        await using var db = await _factory.CreateDbContextAsync();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("AddSnoozeSettings"); // the schema before quiet hours

        await migrator.MigrateAsync();

        await AssertStoredAsync(User, QuietHours.Default);
    }

    private async Task AssertStoredAsync(ulong userId, QuietHours expected)
    {
        var stored = await _repository.GetAsync(userId);

        Assert.Equal(expected.TimeZoneId, stored.TimeZoneId);
        Assert.Equal(ListTimes(expected), ListTimes(stored));
    }

    private static IEnumerable<(DayOfWeek, TimeOnly, TimeOnly)> ListTimes(QuietHours quietHours) =>
        quietHours.Periods.Select(p => (p.Day, p.From, p.Until)).Order();
}
