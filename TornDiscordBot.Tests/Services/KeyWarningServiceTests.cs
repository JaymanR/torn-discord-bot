using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetCord.Rest;
using TornDiscordBot.Data;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Security;
using TornDiscordBot.Services.ApiKey;

namespace TornDiscordBot.Tests.Services;

/// <summary>Tests for <see cref="KeyWarningService"/> with a real temporary SQLite database.</summary>
public sealed class KeyWarningServiceTests : IAsyncLifetime
{
    private const ulong UserId = 42;

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero); // a Thursday

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-warning-tests-{Guid.NewGuid():N}.db");
    private readonly CountingSender _sender = new();
    private ServiceProvider _services = null!;
    private QuietHoursRepository _quietHours = null!;
    private KeyWarningService _keyWarningService = null!;

    public async Task InitializeAsync()
    {
        _services = new ServiceCollection()
            .AddDbContextFactory<BotDbContext>(o => o.UseSqlite($"Data Source={_databasePath};Pooling=False"))
            .BuildServiceProvider();
        var factory = _services.GetRequiredService<IDbContextFactory<BotDbContext>>();

        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        var users = new RegisteredUserRepository(factory, new SecretProtector(RandomNumberGenerator.GetBytes(32)));
        await users.SaveTornApiKeyAsync(UserId, "AbCdEfGh12345678");
        _quietHours = new QuietHoursRepository(factory);
        _keyWarningService = new KeyWarningService(users, _quietHours, _sender, new FixedClock(Now));
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        File.Delete(_databasePath);
    }

    [Theory]
    [InlineData(TornKeyStatus.Valid, 0)]
    [InlineData(TornKeyStatus.Invalid, 1)]
    [InlineData(TornKeyStatus.AccessLevelTooLow, 0)]
    [InlineData(TornKeyStatus.Unavailable, 0)]
    public async Task ReportingAStatusTwice_WarnsAtMostOnce(TornKeyStatus status, int expectedWarnings)
    {
        await _keyWarningService.ReportKeyStatusAsync(UserId, status);
        await _keyWarningService.ReportKeyStatusAsync(UserId, status);

        Assert.Equal(expectedWarnings, _sender.Sent);
    }

    [Theory]
    [InlineData(11, 13, 0)]
    [InlineData(13, 14, 1)]
    public async Task InvalidKey_IsNotWarnedAboutDuringQuietHours(int from, int until, int expectedWarnings)
    {
        await _quietHours.SaveAsync(UserId, QuietHours.Default.WithDays(
            [DayOfWeek.Thursday], new TimeOnly(from, 0), new TimeOnly(until, 0)));

        await _keyWarningService.ReportKeyStatusAsync(UserId, TornKeyStatus.Invalid);

        Assert.Equal(expectedWarnings, _sender.Sent);
    }

    /// <summary>A clock that always shows the same time.</summary>
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>Counts the direct messages sent.</summary>
    private sealed class CountingSender : IMessageSenderService
    {
        public int Sent { get; private set; }

        public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
            IReadOnlyList<MessageLink>? links = null, MessageAction? action = null)
        {
            Sent++;
            return Task.FromResult(true);
        }

        public Task<bool> TrySendDirectComponentsAsync(ulong userId,
            IReadOnlyList<IMessageComponentProperties> components) =>
            throw new NotSupportedException("Warnings are plain messages.");

        public Task SendMessageInChannelAsync(ulong channelId, string message) =>
            throw new NotSupportedException("Warnings are sent by direct message.");
    }
}
