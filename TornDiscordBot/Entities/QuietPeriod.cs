namespace TornDiscordBot.Entities;

/// <summary>The quiet period that a registered user has chosen for one day of the week.</summary>
public class QuietPeriod
{
    /// <summary>The user the period belongs to. Filled in when the period is saved.</summary>
    public ulong DiscordUserId { get; set; }

    /// <summary>The day the period starts on.</summary>
    public DayOfWeek Day { get; set; }

    public TimeOnly From { get; set; }

    /// <summary>When the period ends. A time that isn't after <see cref="From"/> is on the following day.</summary>
    public TimeOnly Until { get; set; }
}
