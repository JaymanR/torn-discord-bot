using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Entities;

/// <summary>A Discord user who has registered with the bot.</summary>
public class RegisteredUser
{
    public ulong DiscordUserId { get; set; }
    public required byte[] EncryptedTornApiKey { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Whether the user has been told that Torn rejects their key. Cleared once a key works again.</summary>
    public bool RejectedKeyWarningSent { get; set; }

    /// <summary>How many times a reminder is sent again after the first message.</summary>
    public int SnoozeRepeats { get; set; } = SnoozeSettings.Default.Repeats;

    /// <summary>The minutes between one reminder message and the next.</summary>
    public int SnoozeIntervalMinutes { get; set; } = (int)SnoozeSettings.Default.Interval.TotalMinutes;

    /// <summary>The company addiction at which the user wants to be told about it.</summary>
    public int AddictionThreshold { get; set; } = Models.Reminders.AddictionThreshold.Default;

    /// <summary>Whether the user last chose to see every stat that changed in their daily report.</summary>
    public bool IsDailyReportDetailed { get; set; }

    /// <summary>Whether the user last chose to see every stat with <c>/stats</c> instead of the summary.</summary>
    public bool IsStatsDetailed { get; set; }

    /// <summary>The IANA name of the time zone that the user's quiet hours are in.</summary>
    public string TimeZoneId { get; set; } = QuietHours.TornTimeZoneId;
}
