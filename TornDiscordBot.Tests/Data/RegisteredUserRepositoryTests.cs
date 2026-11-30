using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TornDiscordBot.Data;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Security;

namespace TornDiscordBot.Tests.Data;

/// <summary>Tests for <see cref="RegisteredUserRepository"/> against a real, temporary SQLite database.</summary>
public sealed class RegisteredUserRepositoryTests : IAsyncLifetime
{
    private const string Key = "AbCdEfGh12345678";
    private const string OtherKey = "ZyXwVuTs87654321";
    private const ulong User = 100_000_000_000_000_001;
    private const ulong OtherUser = ulong.MaxValue - 1; // above long.MaxValue, exercises the id conversion

    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bot-tests-{Guid.NewGuid():N}.db");
    private ServiceProvider _services = null!;
    private IDbContextFactory<BotDbContext> _factory = null!;
    private RegisteredUserRepository _repository = null!;

    public async Task InitializeAsync()
    {
        // Pooling is off so the file is released as soon as each context is disposed.
        _services = new ServiceCollection()
            .AddDbContextFactory<BotDbContext>(o => o.UseSqlite($"Data Source={_databasePath};Pooling=False"))
            .BuildServiceProvider();
        _factory = _services.GetRequiredService<IDbContextFactory<BotDbContext>>();

        await using var db = await _factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();

        _repository = new RegisteredUserRepository(_factory, new SecretProtector(RandomNumberGenerator.GetBytes(32)));
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        File.Delete(_databasePath);
    }

    [Fact]
    public async Task Migrations_MatchTheModel()
    {
        await using var db = await _factory.CreateDbContextAsync();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task GetApiKeyAsync_ReturnsNull_WhenNothingStored()
    {
        Assert.Null(await _repository.GetTornApiKeyAsync(User));
    }

    [Fact]
    public async Task GetApiKeyAsync_ReturnsSavedKey()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);

        Assert.Equal(Key, await _repository.GetTornApiKeyAsync(User));
    }

    [Fact]
    public async Task SaveApiKeyAsync_ReplacesKeyAndKeepsCreatedAt()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        var createdAt = await GetCreatedAtAsync(User);
        await Task.Delay(20);

        await _repository.SaveTornApiKeyAsync(User, OtherKey);

        Assert.Equal(OtherKey, await _repository.GetTornApiKeyAsync(User));
        Assert.Equal(createdAt, await GetCreatedAtAsync(User));
    }

    [Fact]
    public async Task SaveApiKeyAsync_KeepsUsersSeparate()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveTornApiKeyAsync(OtherUser, OtherKey);

        Assert.Equal(Key, await _repository.GetTornApiKeyAsync(User));
        Assert.Equal(OtherKey, await _repository.GetTornApiKeyAsync(OtherUser));
    }

    [Fact]
    public async Task SaveApiKeyAsync_DoesNotWritePlaintextToDisk()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);

        var onDisk = await ReadDatabaseFilesAsync();

        await using var db = await _factory.CreateDbContextAsync();
        var saved = Encoding.Latin1.GetString((await db.RegisteredUsers.SingleAsync()).EncryptedTornApiKey);

        Assert.Contains(saved, onDisk, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, onDisk, StringComparison.Ordinal);
    }

    [Fact]
    public async Task IsRegisteredAsync_IsTrueOnlyForSavedUsers()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);

        Assert.True(await _repository.IsRegisteredAsync(User));
        Assert.False(await _repository.IsRegisteredAsync(OtherUser));
    }

    [Fact]
    public async Task SetRejectedKeyWarningSentAsync_ChangesOnlyThatUser()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveTornApiKeyAsync(OtherUser, OtherKey);
        Assert.False(await _repository.IsRejectedKeyWarningSentAsync(User));

        await _repository.SetRejectedKeyWarningSentAsync(User, true);

        Assert.True(await _repository.IsRejectedKeyWarningSentAsync(User));
        Assert.False(await _repository.IsRejectedKeyWarningSentAsync(OtherUser));
    }

    [Fact]
    public async Task SaveApiKeyAsync_ClearsTheRejectedKeyWarning()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SetRejectedKeyWarningSentAsync(User, true);

        await _repository.SaveTornApiKeyAsync(User, OtherKey);

        Assert.False(await _repository.IsRejectedKeyWarningSentAsync(User));
    }

    [Fact]
    public async Task GetSnoozeSettingsAsync_ReturnsTheDefault_UntilAChoiceIsSaved()
    {
        Assert.Equal(SnoozeSettings.Default, await _repository.GetSnoozeSettingsAsync(User));

        await _repository.SaveTornApiKeyAsync(User, Key);

        Assert.Equal(SnoozeSettings.Default, await _repository.GetSnoozeSettingsAsync(User));
    }

    [Fact]
    public async Task SaveSnoozeSettingsAsync_StoresTheChoiceForThatUserOnly()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveTornApiKeyAsync(OtherUser, OtherKey);
        var choice = new SnoozeSettings(3, TimeSpan.FromHours(2));

        await _repository.SaveSnoozeSettingsAsync(User, choice);

        Assert.Equal(choice, await _repository.GetSnoozeSettingsAsync(User));
        Assert.Equal(SnoozeSettings.Default, await _repository.GetSnoozeSettingsAsync(OtherUser));
    }

    [Fact]
    public async Task SaveSnoozeSettingsAsync_DoesNotRegisterAUser()
    {
        await _repository.SaveSnoozeSettingsAsync(User, new SnoozeSettings(0, TimeSpan.FromMinutes(5)));

        Assert.False(await _repository.IsRegisteredAsync(User));
    }

    [Fact]
    public async Task SaveApiKeyAsync_KeepsSnoozeSettings()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        var choice = new SnoozeSettings(0, TimeSpan.FromMinutes(30));
        await _repository.SaveSnoozeSettingsAsync(User, choice);

        await _repository.SaveTornApiKeyAsync(User, OtherKey);

        Assert.Equal(choice, await _repository.GetSnoozeSettingsAsync(User));
    }

    [Fact]
    public async Task AddictionThreshold_IsTheDefaultUntilSaved_AndBelongsToOneUser()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveTornApiKeyAsync(OtherUser, OtherKey);
        Assert.Equal(AddictionThreshold.Default, await _repository.GetAddictionThresholdAsync(User));

        await _repository.SaveAddictionThresholdAsync(User, 25);
        await _repository.SaveTornApiKeyAsync(User, OtherKey);

        Assert.Equal(25, await _repository.GetAddictionThresholdAsync(User));
        Assert.Equal(AddictionThreshold.Default, await _repository.GetAddictionThresholdAsync(OtherUser));
    }

    [Fact]
    public async Task SaveAddictionThresholdAsync_DoesNotRegisterAUser()
    {
        await _repository.SaveAddictionThresholdAsync(User, 25);

        Assert.False(await _repository.IsRegisteredAsync(User));
        Assert.Equal(AddictionThreshold.Default, await _repository.GetAddictionThresholdAsync(User));
    }

    [Fact]
    public async Task StatsDetail_IsOffUntilSaved_AndBelongsToOneUser()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveTornApiKeyAsync(OtherUser, OtherKey);
        Assert.False(await _repository.IsStatsDetailedAsync(User));

        await _repository.SaveStatsDetailedAsync(User, true);
        await _repository.SaveTornApiKeyAsync(User, OtherKey);

        Assert.True(await _repository.IsStatsDetailedAsync(User));
        Assert.False(await _repository.IsStatsDetailedAsync(OtherUser));
    }

    [Fact]
    public async Task SaveStatsDetailedAsync_CanGoBackToTheSummary()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveStatsDetailedAsync(User, true);

        await _repository.SaveStatsDetailedAsync(User, false);

        Assert.False(await _repository.IsStatsDetailedAsync(User));
    }

    [Fact]
    public async Task SaveStatsDetailedAsync_DoesNotRegisterAUser()
    {
        await _repository.SaveStatsDetailedAsync(User, true);

        Assert.False(await _repository.IsRegisteredAsync(User));
        Assert.False(await _repository.IsStatsDetailedAsync(User));
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyThatUser()
    {
        await _repository.SaveTornApiKeyAsync(User, Key);
        await _repository.SaveTornApiKeyAsync(OtherUser, OtherKey);

        Assert.True(await _repository.DeleteAsync(User));

        Assert.Null(await _repository.GetTornApiKeyAsync(User));
        Assert.Equal(OtherKey, await _repository.GetTornApiKeyAsync(OtherUser));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenNothingStored()
    {
        Assert.False(await _repository.DeleteAsync(User));
    }

    /// <summary>
    /// Reads the database file, and any write-ahead log or journal that SQLite has beside it, as one piece of text.
    /// New data can still be only in the write-ahead log.
    /// </summary>
    private async Task<string> ReadDatabaseFilesAsync()
    {
        var contents = new StringBuilder();

        foreach (var path in new[] { _databasePath, $"{_databasePath}-wal", $"{_databasePath}-journal" })
        {
            if (File.Exists(path))
                contents.Append(Encoding.Latin1.GetString(await File.ReadAllBytesAsync(path)));
        }

        return contents.ToString();
    }

    private async Task<DateTimeOffset> GetCreatedAtAsync(ulong userId)
    {
        await using var db = await _factory.CreateDbContextAsync();
        return (await db.RegisteredUsers.SingleAsync(u => u.DiscordUserId == userId)).CreatedAt;
    }
}
