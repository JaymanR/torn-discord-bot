using Microsoft.EntityFrameworkCore;
using TornDiscordBot.Entities;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Data;

/// <summary>An <see cref="IReminderRepository"/> backed by EF Core.</summary>
public sealed class ReminderRepository(IDbContextFactory<BotDbContext> dbFactory) : IReminderRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ulong>> GetDueUserIdsAsync(DateTimeOffset now)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Reminders
            .Where(r => r.NextCheckAt <= now)
            .Select(r => r.DiscordUserId)
            .Distinct()
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Reminder>> GetDueAsync(ulong discordUserId, DateTimeOffset now)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Reminders
            .AsNoTracking()
            .Where(r => r.DiscordUserId == discordUserId && r.NextCheckAt <= now)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReminderType>> GetEnabledTypesAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.Reminders
            .Where(r => r.DiscordUserId == discordUserId)
            .Select(r => r.Type)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task SetEnabledTypesAsync(ulong discordUserId, IReadOnlyCollection<ReminderType> types)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var enabled = await db.Reminders
            .Where(r => r.DiscordUserId == discordUserId)
            .ToListAsync();

        db.Reminders.RemoveRange(enabled.Where(r => !types.Contains(r.Type)));
        db.Reminders.AddRange(types
            .Except(enabled.Select(r => r.Type))
            .Select(type => Reminder.Create(discordUserId, type)));

        await db.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task MakeDueAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.Reminders
            .Where(r => r.DiscordUserId == discordUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.NextCheckAt, DateTimeOffset.MinValue));
    }

    /// <inheritdoc />
    public async Task RestartAsync(ulong discordUserId, ReminderType type)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.Reminders
            .Where(r => r.DiscordUserId == discordUserId && r.Type == type)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.SentCount, 0)
                .SetProperty(r => r.LastSentAt, (DateTimeOffset?)null)
                .SetProperty(r => r.NextCheckAt, DateTimeOffset.MinValue));
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Reminder reminder)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var stored = await db.Reminders.FindAsync([reminder.DiscordUserId, reminder.Type]);
        if (stored is null) return;

        db.Entry(stored).CurrentValues.SetValues(reminder);
        await db.SaveChangesAsync();
    }
}
