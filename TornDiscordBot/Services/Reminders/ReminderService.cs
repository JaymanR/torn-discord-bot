using Microsoft.Extensions.Logging;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Services.Reminders;

/// <summary>Checks the users who are due and sends their reminders.</summary>
public sealed class ReminderService(
    IReminderRepository reminders,
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    ITornClient torn,
    IMessageSenderService messages,
    IKeyWarningService keyWarnings,
    TimeProvider time,
    ILogger<ReminderService> logger) : IReminderService
{
    /// <summary>A user with more energy than this is assumed to be stacking, so is holding it on purpose.</summary>
    private const int StackingThreshold = 150;

    /// <inheritdoc />
    public async Task ProcessDueAsync()
    {
        var dueUserIds = await reminders.GetDueUserIdsAsync(time.GetUtcNow());

        foreach (var userId in dueUserIds)
        {
            try
            {
                await ProcessUserAsync(userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Reminders failed for Discord user {UserId}", userId);
            }
        }
    }

    /// <summary>Asks Torn how long each of the user's due reminders has left, then processes them.</summary>
    private async Task ProcessUserAsync(ulong userId)
    {
        var apiKey = await users.GetTornApiKeyAsync(userId);
        if (apiKey is null) return;

        var dueReminders = await reminders.GetDueAsync(userId, time.GetUtcNow());
        var countdowns = await GetCountdownsAsync(userId, apiKey, dueReminders);
        var snooze = await users.GetSnoozeSettingsAsync(userId);
        var quiet = await quietHours.GetAsync(userId);
        var now = time.GetUtcNow();
        var quietEndsAt = quiet.EndsAt(now);

        foreach (var reminder in dueReminders)
            await ProcessReminderAsync(reminder, countdowns[reminder.Type], snooze, now, quietEndsAt);

        foreach (var keyStatus in countdowns.Values.Select(countdown => countdown.TornKeyStatus).Distinct())
            await keyWarnings.ReportKeyStatusAsync(userId, keyStatus);
    }

    /// <summary>Gets the countdowns for the given reminders, requesting only the data they need from Torn.</summary>
    private async Task<IReadOnlyDictionary<ReminderType, ReminderCountdown>> GetCountdownsAsync(
        ulong userId, string apiKey, IReadOnlyList<Reminder> dueReminders)
    {
        var countdowns = new Dictionary<ReminderType, ReminderCountdown>();

        if (dueReminders.Any(r => r.Type is ReminderType.DrugCooldown or ReminderType.BoosterCooldown))
        {
            var result = await torn.GetCooldownsAsync(apiKey);
            countdowns[ReminderType.DrugCooldown] = new ReminderCountdown(result.TornKeyStatus, result.Cooldowns?.Drug);
            countdowns[ReminderType.BoosterCooldown] = new ReminderCountdown(result.TornKeyStatus, result.Cooldowns?.Booster);
        }

        if (dueReminders.Any(r => r.Type is ReminderType.EnergyFull or ReminderType.NerveFull))
        {
            var result = await torn.GetBarsAsync(apiKey);
            countdowns[ReminderType.EnergyFull] = new ReminderCountdown(result.TornKeyStatus, result.Bars?.EnergyFullIn,
                IsStackingEnergy: result.Bars is { CurrentEnergy: > StackingThreshold });
            countdowns[ReminderType.NerveFull] = new ReminderCountdown(result.TornKeyStatus, result.Bars?.NerveFullIn);
        }

        if (dueReminders.Any(r => r.Type is ReminderType.CompanyAddiction))
            countdowns[ReminderType.CompanyAddiction] = await GetAddictionCountdownAsync(userId, apiKey);

        return countdowns;
    }

    /// <summary>
    /// Gets the countdown for the addiction alert. The wait is over while the threshold is reached. Otherwise, the
    /// time left is the time to the next daily check.
    /// </summary>
    private async Task<ReminderCountdown> GetAddictionCountdownAsync(ulong userId, string apiKey)
    {
        var result = await torn.GetCompanyAddictionAsync(apiKey);
        if (result.Points is not { } points) return new ReminderCountdown(result.TornKeyStatus, Remaining: null);

        var threshold = await users.GetAddictionThresholdAsync(userId);
        var now = time.GetUtcNow();
        var remaining = points >= threshold ? TimeSpan.Zero : ReminderExtensions.NextAddictionCheck(now) - now;

        return new ReminderCountdown(result.TornKeyStatus, remaining,
            Addiction: new CompanyAddiction(points, threshold));
    }

    /// <summary>
    /// Applies a countdown to a reminder, sends its message if one is due, and saves the progress. A message due
    /// during quiet hours is held until they end.
    /// </summary>
    private async Task ProcessReminderAsync(Reminder reminder, ReminderCountdown countdown, SnoozeSettings snooze,
        DateTimeOffset now, DateTimeOffset? quietEndsAt)
    {
        if (countdown.Remaining is not { } remainingTime)
        {
            reminder.Postpone(countdown.TornKeyStatus, now);
        }
        else
        {
            reminder.Update(remainingTime, now, snooze);

            if (countdown.IsStackingEnergy)
            {
                reminder.RestartSentMessagesMetadata();
            }
            else if (reminder.IsMessageDue(remainingTime, now, snooze))
            {
                if (quietEndsAt is { } endsAt)
                    reminder.HoldUntil(endsAt);
                else
                    await SendReminderAsync(reminder, countdown.Addiction, snooze, now);
            }
        }

        reminder.CloseIfAllSent(snooze);
        await reminders.UpdateAsync(reminder);
    }

    /// <summary>Sends a reminder's message and records on the reminder whether it arrived.</summary>
    private async Task SendReminderAsync(
        Reminder reminder, CompanyAddiction? addiction, SnoozeSettings snooze, DateTimeOffset now)
    {
        var message = ReminderMessageBuilder.Create(reminder.Type, addiction);

        if (await messages.TrySendDirectMessageAsync(reminder.DiscordUserId, message.Text, message.Links))
        {
            reminder.MarkSent(now, snooze);
        }
        else
        {
            reminder.PostponeBlockedMessage(now);
            logger.LogInformation("Discord user {UserId} can't be sent direct messages", reminder.DiscordUserId);
        }
    }
}
