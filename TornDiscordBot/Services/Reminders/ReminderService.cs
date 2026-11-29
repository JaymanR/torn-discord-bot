using Microsoft.Extensions.Logging;
using TornDiscordBot.Entities;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Torn;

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
    private const string DrugCooldownMessage =
        "Your drug cooldown is over. Go to https://www.torn.com/item.php to use one.";

    private const string BoosterCooldownMessage =
        "Your booster cooldown is over. Go to https://www.torn.com/item.php to use one.";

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

    /// <summary>Asks Torn for the user's cooldowns once and applies them to each of the user's due reminders.</summary>
    private async Task ProcessUserAsync(ulong userId)
    {
        var apiKey = await users.GetTornApiKeyAsync(userId);
        if (apiKey is null) return;

        var result = await torn.GetCooldownsAsync(apiKey);
        var now = time.GetUtcNow();

        foreach (var reminder in await reminders.GetDueAsync(userId, now))
            await ProcessReminderAsync(reminder, result, now);
    }

    /// <summary>Applies Torn's answer to a reminder, sends its message if one is due, and saves the progress.</summary>
    private async Task ProcessReminderAsync(Reminder reminder, CooldownsResult result, DateTimeOffset now)
    {
        if (result.Cooldowns is not { } cooldowns)
        {
            reminder.Postpone(result.KeyStatus, now);
        }
        else
        {
            var remainingTime = GetRemainingCooldownTime(cooldowns, reminder.Type);
            reminder.Update(remainingTime, now);

            if (reminder.IsMessageDue(remainingTime, now))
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

    /// <summary>Gets the time left on the cooldown that a kind of reminder is about.</summary>
    private static TimeSpan GetRemainingCooldownTime(Cooldowns cooldowns, ReminderType type) => type switch
    {
        ReminderType.DrugCooldown => cooldowns.Drug,
        ReminderType.BoosterCooldown => cooldowns.Booster,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown kind of reminder.")
    };

    /// <summary>Gets the message that a kind of reminder sends.</summary>
    private static string GetMessage(ReminderType type) => type switch
    {
        ReminderType.DrugCooldown => DrugCooldownMessage,
        ReminderType.BoosterCooldown => BoosterCooldownMessage,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown kind of reminder.")
    };
}
