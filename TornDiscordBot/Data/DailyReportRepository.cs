using Microsoft.EntityFrameworkCore;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Data;

/// <summary>An <see cref="IDailyReportRepository"/> backed by EF Core.</summary>
public sealed class DailyReportRepository(IDbContextFactory<BotDbContext> dbFactory) : IDailyReportRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ulong>> GetDueUserIdsAsync(DateTimeOffset now)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.DailyReports
            .Where(r => r.NextCheckAt <= now)
            .Select(r => r.DiscordUserId)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<DailyReport?> GetAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.DailyReports
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.DiscordUserId == discordUserId);
    }

    /// <inheritdoc />
    public async Task<bool> IsOnAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        return await db.DailyReports.AnyAsync(r => r.DiscordUserId == discordUserId);
    }

    /// <inheritdoc />
    public async Task<DailyReportSettings> GetSettingsAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var isOn = await db.DailyReports.AnyAsync(r => r.DiscordUserId == discordUserId);
        var isDetailed = await db.RegisteredUsers
            .AnyAsync(u => u.DiscordUserId == discordUserId && u.IsDailyReportDetailed);

        return new DailyReportSettings(isOn, isDetailed);
    }

    /// <inheritdoc />
    public async Task ToggleDetailedAsync(ulong discordUserId, bool isDetailed)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(u => u.IsDailyReportDetailed, isDetailed));
    }

    /// <inheritdoc />
    public async Task AddAsync(DailyReport report)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        if (await db.DailyReports.AnyAsync(r => r.DiscordUserId == report.DiscordUserId)) return;

        db.DailyReports.Add(report);
        await db.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task UpdateAsync(DailyReport report)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var stored = await db.DailyReports.FindAsync([report.DiscordUserId]);
        if (stored is null) return;

        db.Entry(stored).CurrentValues.SetValues(report);
        await db.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task DeleteAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.DailyReports
            .Where(r => r.DiscordUserId == discordUserId)
            .ExecuteDeleteAsync();
    }

    /// <inheritdoc />
    public async Task MakeDueAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        await db.DailyReports
            .Where(r => r.DiscordUserId == discordUserId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.NextCheckAt, DateTimeOffset.MinValue));
    }
}
