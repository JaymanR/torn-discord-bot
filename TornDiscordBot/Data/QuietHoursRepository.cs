using Microsoft.EntityFrameworkCore;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Data;

/// <summary>An <see cref="IQuietHoursRepository"/> backed by EF Core.</summary>
public sealed class QuietHoursRepository(IDbContextFactory<BotDbContext> dbFactory) : IQuietHoursRepository
{
    /// <inheritdoc />
    public async Task<QuietHours> GetAsync(ulong discordUserId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var timeZoneId = await db.RegisteredUsers
            .Where(u => u.DiscordUserId == discordUserId)
            .Select(u => u.TimeZoneId)
            .FirstOrDefaultAsync();
        if (timeZoneId is null) return QuietHours.Default;

        var periods = await db.QuietPeriods
            .AsNoTracking()
            .Where(p => p.DiscordUserId == discordUserId)
            .ToListAsync();

        return new QuietHours(timeZoneId, periods);
    }

    /// <inheritdoc />
    public async Task SaveAsync(ulong discordUserId, QuietHours quietHours)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var user = await db.RegisteredUsers.FindAsync([discordUserId]);
        if (user is null) return;

        user.TimeZoneId = quietHours.TimeZoneId;

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.QuietPeriods.Where(p => p.DiscordUserId == discordUserId).ExecuteDeleteAsync();

        foreach (var period in quietHours.Periods)
            period.DiscordUserId = discordUserId;
        db.QuietPeriods.AddRange(quietHours.Periods);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
