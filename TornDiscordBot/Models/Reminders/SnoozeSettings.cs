namespace TornDiscordBot.Models.Reminders;

/// <summary>How a user's reminders repeat while they haven't acted on them.</summary>
/// <param name="Repeats">How many times a reminder is sent again after the first message. Zero for never.</param>
/// <param name="Interval">The time between one message and the next.</param>
/// <remarks>The company addiction alert doesn't use these. It is sent once a day.</remarks>
public sealed record SnoozeSettings(int Repeats, TimeSpan Interval)
{
    /// <summary>What a user has until they choose otherwise.</summary>
    public static readonly SnoozeSettings Default = new(1, TimeSpan.FromMinutes(15));

    /// <summary>The most messages one wait can send: the first and its repeats.</summary>
    public int MessageCount => Repeats + 1;
}
