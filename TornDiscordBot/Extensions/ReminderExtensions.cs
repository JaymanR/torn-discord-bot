using TornDiscordBot.Entities;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Extensions;

/// <summary>
/// Adds the rules to <see cref="Reminder"/> for when a message is sent and when Torn is checked again.
/// </summary>
public static class ReminderExtensions
{
    /// <summary>How often Torn is checked when there's nothing to wait for, or the time left couldn't be read.</summary>
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The time of day, in Torn time (UTC), at which company addiction is checked. Torn records it once a day, between
    /// 18:00 and 18:15.
    /// </summary>
    private static readonly TimeSpan AddictionCheckTime = new(18, 20, 0);

    /// <summary>How long to wait before trying a key that Torn rejected again.</summary>
    private static readonly TimeSpan RejectedKeyInterval = TimeSpan.FromMinutes(30);

    /// <summary>How long to wait before trying to message a user who couldn't be messaged.</summary>
    private static readonly TimeSpan BlockedMessageInterval = TimeSpan.FromHours(1);

    /// <summary>The count of sent reminder that has nothing more to send.</summary>
    private const int NothingLeftToSend = int.MaxValue;

    /// <summary>Gets the first daily check of company addiction after the given time.</summary>
    /// <param name="time">The time to look forward from.</param>
    public static DateTimeOffset NextAddictionCheck(DateTimeOffset time)
    {
        var sameDay = new DateTimeOffset(time.UtcDateTime.Date + AddictionCheckTime, TimeSpan.Zero);

        return sameDay > time ? sameDay : sameDay.AddDays(1);
    }

    extension(Reminder)
    {
        /// <summary>
        /// Creates a reminder that has just been turned on. A cooldown or bar reminder sends nothing until it has seen
        /// time left to wait, so turning it on when the cooldown is already over, or the bar already full, doesn't
        /// trigger messages. The addiction alert sends at once if the threshold has already been reached.
        /// </summary>
        /// <param name="discordUserId">The Discord user being reminded.</param>
        /// <param name="type">The kind of reminder.</param>
        public static Reminder Create(ulong discordUserId, ReminderType type) =>
            new()
            {
                DiscordUserId = discordUserId,
                Type = type,
                SentCount = type == ReminderType.CompanyAddiction ? 0 : NothingLeftToSend
            };
    }

    /// <param name="reminder">The reminder being read or changed.</param>
    extension(Reminder reminder)
    {
        /// <summary>Applies the latest time left and sets the next check time.</summary>
        /// <param name="remaining">The time left on the cooldown, or until the bar is full.</param>
        /// <param name="now">The current time.</param>
        /// <param name="snooze">How the user's reminders repeat.</param>
        public void Update(TimeSpan remaining, DateTimeOffset now, SnoozeSettings snooze)
        {
            if (remaining > TimeSpan.Zero)
                reminder.Reset(waitEndsAt: now + remaining);
            else
                reminder.NextCheckAt = reminder.CalculateNextCheckTime(now, snooze);
        }

        /// <summary>Checks whether a message should be sent now. None is due while there is time left.</summary>
        /// <param name="remaining">The time left on the cooldown, or until the bar is full.</param>
        /// <param name="now">The current time.</param>
        /// <param name="snooze">How the user's reminders repeat.</param>
        /// <returns><see langword="true"/> if a message should be sent now.</returns>
        public bool IsMessageDue(TimeSpan remaining, DateTimeOffset now, SnoozeSettings snooze) =>
            remaining <= TimeSpan.Zero && reminder.DueAt(snooze) <= now;

        /// <summary>Records that a message was sent, and sets the next check time to allow for a repeat.</summary>
        /// <param name="now">The time the message was sent.</param>
        /// <param name="snooze">How the user's reminders repeat.</param>
        public void MarkSent(DateTimeOffset now, SnoozeSettings snooze)
        {
            reminder.SentCount++;
            reminder.LastSentAt = now;
            reminder.NextCheckAt = reminder.CalculateNextCheckTime(now, snooze);
        }

        /// <summary>
        /// Once every message has been sent, records that there's nothing more to send, so choosing more repeats
        /// later doesn't add any to a wait that has finished. The addiction alert always has more to send.
        /// </summary>
        /// <param name="snooze">How the user's reminders repeat.</param>
        public void CloseIfAllSent(SnoozeSettings snooze)
        {
            if (reminder.Type != ReminderType.CompanyAddiction && reminder.SentCount >= snooze.MessageCount)
                reminder.SentCount = NothingLeftToSend;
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
        /// Holds back a message that is due during quiet hours, until they end. The sent count and last sent time are
        /// kept.
        /// </summary>
        /// <param name="quietEndsAt">When quiet hours end.</param>
        public void HoldUntil(DateTimeOffset quietEndsAt) => reminder.NextCheckAt = quietEndsAt;

        /// <summary>
        /// Sets when to try again after Torn didn't return the time left. The sent count and last sent time are kept.
        /// </summary>
        /// <param name="tornKeyStatus">What the failed request showed about the key.</param>
        /// <param name="now">The current time.</param>
        public void Postpone(TornKeyStatus tornKeyStatus, DateTimeOffset now)
        {
            var rejected = tornKeyStatus is TornKeyStatus.Invalid or TornKeyStatus.AccessLevelTooLow;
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
        /// The first is due at once, and each repeat follows the message before it. The addiction alert doesn't use
        /// snooze: it is due again at the first daily check after the last message, however many have been sent.
        /// </summary>
        private DateTimeOffset? DueAt(SnoozeSettings snooze)
        {
            var isAddiction = reminder.Type == ReminderType.CompanyAddiction;
            if (!isAddiction && reminder.SentCount >= snooze.MessageCount) return null;

            if (reminder.LastSentAt is not { } lastSentAt) return DateTimeOffset.MinValue;

            return isAddiction ? NextAddictionCheck(lastSentAt) : lastSentAt + snooze.Interval;
        }

        /// <summary>
        /// A routine check, or the next message's due time if that comes sooner. Routine checks continue between
        /// messages to notice when the user starts a new cooldown or spends energy or nerve. Company addiction only
        /// changes daily, so its next check is the daily one.
        /// </summary>
        private DateTimeOffset CalculateNextCheckTime(DateTimeOffset now, SnoozeSettings snooze)
        {
            if (reminder.Type == ReminderType.CompanyAddiction) return NextAddictionCheck(now);

            var routine = now + CheckInterval;

            return reminder.DueAt(snooze) is { } due && due > now && due < routine ? due : routine;
        }
    }
}
