using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TornDiscordBot.Entities;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Data;

/// <summary>The bot's EF Core database context.</summary>
public class BotDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<RegisteredUser> RegisteredUsers => Set<RegisteredUser>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<QuietPeriod> QuietPeriods => Set<QuietPeriod>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var snowflake = new ValueConverter<ulong, long>(
            id => unchecked((long)id),
            value => unchecked((ulong)value));

        modelBuilder.Entity<RegisteredUser>(entity =>
        {
            entity.HasKey(k => k.DiscordUserId);
            entity.Property(k => k.DiscordUserId)
                .HasConversion(snowflake)
                .ValueGeneratedNever();
            entity.Property(k => k.EncryptedTornApiKey).IsRequired();
            // Users who registered before there was a time zone start in Torn time, like new ones.
            entity.Property(k => k.TimeZoneId).HasDefaultValue(QuietHours.TornTimeZoneId);
        });

        var unixMilliseconds = new ValueConverter<DateTimeOffset, long>(
            time => time.ToUnixTimeMilliseconds(),
            value => DateTimeOffset.FromUnixTimeMilliseconds(value));

        modelBuilder.Entity<Reminder>(entity =>
        {
            entity.HasKey(r => new { r.DiscordUserId, r.Type });
            entity.Property(r => r.DiscordUserId).HasConversion(snowflake);
            entity.Property(r => r.NextCheckAt).HasConversion(unixMilliseconds);
            entity.HasOne<RegisteredUser>()
                .WithMany()
                .HasForeignKey(r => r.DiscordUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuietPeriod>(entity =>
        {
            entity.HasKey(p => new { p.DiscordUserId, p.Day });
            entity.Property(p => p.DiscordUserId).HasConversion(snowflake);
            entity.HasOne<RegisteredUser>()
                .WithMany()
                .HasForeignKey(p => p.DiscordUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
