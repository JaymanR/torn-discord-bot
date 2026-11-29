using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TornDiscordBot.Data;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models;
using TornDiscordBot.Models.Torn;
using TornDiscordBot.Security;
using TornDiscordBot.Services.Reminders;

namespace TornDiscordBot.Tests.Services;

/// <summary>Tests for <see cref="KeyWarningService"/> with a real temporary SQLite database.</summary>
public sealed class KeyWarningServiceTests : IAsyncLifetime
{
    private const ulong UserId = 42;

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-warning-tests-{Guid.NewGuid():N}.db");
    private readonly CountingSender _sender = new();
    private ServiceProvider _services = null!;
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
        _keyWarningService = new KeyWarningService(users, _sender);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        File.Delete(_databasePath);
    }

    [Theory]
    [InlineData(KeyValidationResult.Valid, 0)]
    [InlineData(KeyValidationResult.Invalid, 1)]
    [InlineData(KeyValidationResult.AccessLevelTooLow, 0)]
    [InlineData(KeyValidationResult.Unavailable, 0)]
    public async Task ReportingAStatusTwice_WarnsAtMostOnce(KeyValidationResult status, int expectedWarnings)
    {
        await _keyWarningService.ReportKeyStatusAsync(UserId, status);
        await _keyWarningService.ReportKeyStatusAsync(UserId, status);

        Assert.Equal(expectedWarnings, _sender.Sent);
    }

    /// <summary>Counts the direct messages sent.</summary>
    private sealed class CountingSender : IMessageSenderService
    {
        public int Sent { get; private set; }

        public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
            IReadOnlyList<MessageLink>? links = null)
        {
            Sent++;
            return Task.FromResult(true);
        }

        public Task SendMessageInChannelAsync(ulong channelId, string message) =>
            throw new NotSupportedException("Warnings are sent by direct message.");
    }
}
