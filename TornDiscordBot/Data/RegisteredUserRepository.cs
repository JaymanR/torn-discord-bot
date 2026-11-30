using Microsoft.EntityFrameworkCore;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Security;

namespace TornDiscordBot.Data;

/// <summary>An <see cref="IRegisteredUserRepository"/> backed by EF Core that encrypts keys before saving them.</summary>
/// <remarks>
/// Encryption is done here, not in a value converter, because it needs the owner's ID.
/// Each operation uses its own context, as this singleton may be called concurrently.
/// </remarks>
public sealed class RegisteredUserRepository(IDbContextFactory<BotDbContext> dbFactory, SecretProtector protector) : IRegisteredUserRepository
{
    /// <inheritdoc />
    public async Task SaveTornApiKeyAsync(ulong discordUserId, string apiKey)
    {
        var blob = protector.Protect(apiKey, discordUserId);

        await using var db = await dbFactory.CreateDbContextAsync();
        var registeredUser = await db.RegisteredUsers.FindAsync([discordUserId]);

        if (registeredUser is null)
        {
            db.RegisteredUsers.Add(new RegisteredUser
            {
                DiscordUserId = discordUserId,
                EncryptedTornApiKey = blob,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            registeredUser.EncryptedTornApiKey = blob;
            registeredUser.RejectedKeyWarningSent = false;
        }

        await db.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task<string?> GetTornApiKeyAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var blob = await db.RegisteredUsers
            .AsNoTracking()
            .Where(k => k.DiscordUserId == discordUserId)
            .Select(k => k.EncryptedTornApiKey)
            .FirstOrDefaultAsync();

        return blob is null ? null : protector.Unprotect(blob, discordUserId);
    }

    /// <inheritdoc />
    public async Task<bool> IsRegisteredAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.RegisteredUsers.AnyAsync(u => u.DiscordUserId == discordUserId);
    }

    /// <inheritdoc />
    public async Task<bool> IsRejectedKeyWarningSentAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.RegisteredUsers
            .AnyAsync(u => u.DiscordUserId == discordUserId && u.RejectedKeyWarningSent);
    }

    /// <inheritdoc />
    public async Task SetRejectedKeyWarningSentAsync(ulong discordUserId, bool sent)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId && u.RejectedKeyWarningSent != sent)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.RejectedKeyWarningSent, sent));
    }

    /// <inheritdoc />
    public async Task<SnoozeSettings> GetSnoozeSettingsAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var user = await db.RegisteredUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.DiscordUserId == discordUserId);

        return user is null
            ? SnoozeSettings.Default
            : new SnoozeSettings(user.SnoozeRepeats, TimeSpan.FromMinutes(user.SnoozeIntervalMinutes));
    }

    /// <inheritdoc />
    public async Task SaveSnoozeSettingsAsync(ulong discordUserId, SnoozeSettings snooze)
    {
        var intervalMinutes = (int)snooze.Interval.TotalMinutes;

        await using var db = await dbFactory.CreateDbContextAsync();

        await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.SnoozeRepeats, snooze.Repeats)
                .SetProperty(u => u.SnoozeIntervalMinutes, intervalMinutes));
    }

    /// <inheritdoc />
    public async Task<int> GetAddictionThresholdAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var threshold = await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId)
            .Select(u => (int?)u.AddictionThreshold)
            .FirstOrDefaultAsync();

        return threshold ?? AddictionThreshold.Default;
    }

    /// <inheritdoc />
    public async Task SaveAddictionThresholdAsync(ulong discordUserId, int threshold)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.AddictionThreshold, threshold));
    }

    /// <inheritdoc />
    public async Task<bool> IsStatsDetailedAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.RegisteredUsers
            .AnyAsync(u => u.DiscordUserId == discordUserId && u.IsStatsDetailed);
    }

    /// <inheritdoc />
    public async Task SaveStatsDetailedAsync(ulong discordUserId, bool isDetailed)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.IsStatsDetailed, isDetailed));
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.RegisteredUsers
            .Where(k => k.DiscordUserId == discordUserId)
            .ExecuteDeleteAsync() > 0;
    }
}
