using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TornDiscordBot.Entities;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Data;

/// <summary>The bot's EF Core database context.</summary>
public class BotDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<RegisteredUser> RegisteredUsers => Set<RegisteredUser>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<QuietPeriod> QuietPeriods => Set<QuietPeriod>();
    public DbSet<DailyReport> DailyReports => Set<DailyReport>();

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
            entity.Property(k => k.AddictionThreshold).HasDefaultValue(AddictionThreshold.Default);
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

        var snapshotJson = new ValueConverter<StatsSnapshot?, string>(
            snapshot => JsonSerializer.Serialize(snapshot, JsonSerializerOptions.Default),
            json => JsonSerializer.Deserialize<StatsSnapshot>(json, JsonSerializerOptions.Default));

        modelBuilder.Entity<DailyReport>(entity =>
        {
            entity.HasKey(r => r.DiscordUserId);
            entity.Property(r => r.DiscordUserId)
                .HasConversion(snowflake)
                .ValueGeneratedNever();
            entity.Property(r => r.PreviousSnapshot).HasConversion(snapshotJson);
            entity.Property(r => r.LatestSnapshot).HasConversion(snapshotJson);
            entity.Property(r => r.NextCheckAt).HasConversion(unixMilliseconds);
            entity.HasOne<RegisteredUser>()
                .WithOne()
                .HasForeignKey<DailyReport>(r => r.DiscordUserId)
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
