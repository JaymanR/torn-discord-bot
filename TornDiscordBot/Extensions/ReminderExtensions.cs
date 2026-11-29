using TornDiscordBot.Entities;
using TornDiscordBot.Models;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Extensions;

/// <summary>
/// Adds the rules to <see cref="Reminder"/> for when a message is sent and when Torn is checked again.
/// </summary>
public static class ReminderExtensions
{
    /// <summary>How often Torn is checked when there's nothing to wait for, or the time left couldn't be read.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

    /// <summary>How long to wait before trying a key that Torn rejected again.</summary>
    public static readonly TimeSpan RejectedKeyInterval = TimeSpan.FromHours(1);

    /// <summary>How long to wait before trying to message a user who couldn't be messaged.</summary>
    public static readonly TimeSpan BlockedMessageInterval = TimeSpan.FromHours(1);

    /// <summary>The wait before each message, counted from the previous one. The first has no wait.</summary>
    private static readonly TimeSpan[] Delays = [TimeSpan.Zero, TimeSpan.FromMinutes(15), TimeSpan.FromHours(8)];

    extension(Reminder)
    {
        /// <summary>
        /// Creates a reminder that has just been turned on. It sends nothing until it has seen time left to wait, so
        /// turning it on when the cooldown is already over, or energy already full, doesn't trigger messages.
        /// </summary>
        /// <param name="discordUserId">The Discord user being reminded.</param>
        /// <param name="type">The kind of reminder.</param>
        public static Reminder Create(ulong discordUserId, ReminderType type) =>
            new() { DiscordUserId = discordUserId, Type = type, SentCount = Delays.Length };
    }

    /// <param name="reminder">The reminder being read or changed.</param>
    extension(Reminder reminder)
    {
        /// <summary>Applies the latest time left and sets the next check time.</summary>
        /// <param name="remaining">The time left on the cooldown, or until energy is full.</param>
        /// <param name="now">The current time.</param>
        public void Update(TimeSpan remaining, DateTimeOffset now)
        {
            if (remaining > TimeSpan.Zero)
                reminder.Reset(waitEndsAt: now + remaining);
            else
                reminder.NextCheckAt = reminder.CalculateNextCheckTime(now);
        }

        /// <summary>Checks whether a message should be sent now. None is due while there is time left.</summary>
        /// <param name="remaining">The time left on the cooldown, or until energy is full.</param>
        /// <param name="now">The current time.</param>
        /// <returns><see langword="true"/> if a message should be sent now.</returns>
        public bool IsMessageDue(TimeSpan remaining, DateTimeOffset now) =>
            remaining <= TimeSpan.Zero && reminder.DueAt() <= now;

        /// <summary>Records that a message was sent.</summary>
        /// <param name="now">The time the message was sent.</param>
        public void MarkSent(DateTimeOffset now)
        {
            reminder.SentCount++;
            reminder.LastSentAt = now;
        }

        /// <summary>Resets the sent count and last sent time, so the next message is the first one.</summary>
        public void RestartSentMessagesMetadata()
        {
            reminder.SentCount = 0;
            reminder.LastSentAt = null;
        }

        /// <summary>
        /// Sets when to try again after the user couldn't be messaged. The sent count and last sent time are kept.
        /// </summary>
        /// <param name="now">The current time.</param>
        public void PostponeBlockedMessage(DateTimeOffset now) =>
            reminder.NextCheckAt = now + BlockedMessageInterval;

        /// <summary>
        /// Sets when to try again after Torn didn't return the time left. The sent count and last sent time are kept.
        /// </summary>
        /// <param name="keyStatus">What the failed request showed about the key.</param>
        /// <param name="now">The current time.</param>
        public void Postpone(KeyValidationResult keyStatus, DateTimeOffset now)
        {
            var rejected = keyStatus is KeyValidationResult.Invalid or KeyValidationResult.AccessLevelTooLow;
            reminder.NextCheckAt = now + (rejected ? RejectedKeyInterval : CheckInterval);
        }

        /// <summary>
        /// Resets the sent count and last sent time, and sets the next check to when the time left runs out.
        /// </summary>
        private void Reset(DateTimeOffset waitEndsAt)
        {
            reminder.RestartSentMessagesMetadata();
            reminder.NextCheckAt = waitEndsAt;
        }

        /// <summary>
        /// When the next message is due, ignoring any time left, or <see langword="null"/> if all have been sent.
        /// </summary>
        private DateTimeOffset? DueAt()
        {
            if (reminder.SentCount >= Delays.Length) return null;

            return reminder.LastSentAt is { } lastSentAt
                ? lastSentAt + Delays[reminder.SentCount]
                : DateTimeOffset.MinValue;
        }

        /// <summary>
        /// A routine check, or the next message's due time if that comes sooner. Routine checks continue between
        /// messages to notice when the user starts a new cooldown or spends energy.
        /// </summary>
        private DateTimeOffset CalculateNextCheckTime(DateTimeOffset now)
        {
            var routine = now + CheckInterval;

            return reminder.DueAt() is { } due && due > now && due < routine ? due : routine;
        }
    }
}
