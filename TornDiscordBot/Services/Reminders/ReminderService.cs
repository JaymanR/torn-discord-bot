using Microsoft.Extensions.Logging;
using TornDiscordBot.Entities;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Services.Reminders;

/// <summary>Checks the users who are due and sends their reminders.</summary>
public sealed class ReminderService(
    IReminderRepository reminders,
    IRegisteredUserRepository users,
    ITornClient torn,
    IMessageSenderService messages,
    TimeProvider time,
    ILogger<ReminderService> logger) : IReminderService
{
    /// <summary>A user with more energy than this is assumed to be stacking, so is holding it on purpose.</summary>
    private const int StackingThreshold = 150;

    private const string DrugCooldownMessage =
        "Your drug cooldown is over. Go to https://www.torn.com/item.php to use one.";

    private const string BoosterCooldownMessage =
        "Your booster cooldown is over. Go to https://www.torn.com/item.php to use one.";

    private const string EnergyFullMessage =
        "Your energy is full. Go to https://www.torn.com/gym.php to use it.";

    private const string NerveFullMessage =
        "Your nerve is full. Go to https://www.torn.com/page.php?sid=crimes to use it.";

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
        var countdowns = await GetCountdownsAsync(apiKey, dueReminders);
        var now = time.GetUtcNow();

        foreach (var reminder in dueReminders)
            await ProcessReminderAsync(reminder, countdowns[reminder.Type], now);
    }

    /// <summary>Gets the countdowns for the given reminders, requesting only the data they need from Torn.</summary>
    private async Task<IReadOnlyDictionary<ReminderType, ReminderCountdown>> GetCountdownsAsync(
        string apiKey, IReadOnlyList<Reminder> dueReminders)
    {
        var countdowns = new Dictionary<ReminderType, ReminderCountdown>();

        if (dueReminders.Any(r => r.Type is ReminderType.DrugCooldown or ReminderType.BoosterCooldown))
        {
            var result = await torn.GetCooldownsAsync(apiKey);
            countdowns[ReminderType.DrugCooldown] = new ReminderCountdown(result.KeyStatus, result.Cooldowns?.Drug);
            countdowns[ReminderType.BoosterCooldown] = new ReminderCountdown(result.KeyStatus, result.Cooldowns?.Booster);
        }

        if (dueReminders.Any(r => r.Type is ReminderType.EnergyFull or ReminderType.NerveFull))
        {
            var result = await torn.GetBarsAsync(apiKey);
            countdowns[ReminderType.EnergyFull] = new ReminderCountdown(result.KeyStatus, result.Bars?.EnergyFullIn,
                IsStackingEnergy: result.Bars is { CurrentEnergy: > StackingThreshold });
            countdowns[ReminderType.NerveFull] = new ReminderCountdown(result.KeyStatus, result.Bars?.NerveFullIn);
        }

        return countdowns;
    }

    /// <summary>Applies a countdown to a reminder, sends its message if one is due, and saves the progress.</summary>
    private async Task ProcessReminderAsync(Reminder reminder, ReminderCountdown countdown, DateTimeOffset now)
    {
        if (countdown.Remaining is not { } remainingTime)
        {
            reminder.Postpone(countdown.KeyStatus, now);
        }
        else
        {
            reminder.Update(remainingTime, now);

            if (countdown.IsStackingEnergy)
            {
                reminder.RestartSentMessagesMetadata();
            }
            else if (reminder.IsMessageDue(remainingTime, now))
            {
                if (await messages.TrySendDirectMessageAsync(reminder.DiscordUserId, GetMessage(reminder.Type)))
                {
                    reminder.MarkSent(now);
                }
                else
                {
                    reminder.PostponeBlockedMessage(now);
                    logger.LogInformation("Discord user {UserId} can't be sent direct messages",
                        reminder.DiscordUserId);
                }
            }
        }
        await reminders.UpdateAsync(reminder);
    }

    /// <summary>Gets the message that a kind of reminder sends.</summary>
    private static string GetMessage(ReminderType type) => type switch
    {
        ReminderType.DrugCooldown => DrugCooldownMessage,
        ReminderType.BoosterCooldown => BoosterCooldownMessage,
        ReminderType.EnergyFull => EnergyFullMessage,
        ReminderType.NerveFull => NerveFullMessage,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown kind of reminder.")
    };
}
