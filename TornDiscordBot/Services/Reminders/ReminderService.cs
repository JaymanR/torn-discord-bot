using Microsoft.Extensions.Logging;
using TornDiscordBot.Entities;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;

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

    /// <inheritdoc />
    public async Task ProcessDueAsync()
    {
        var dueUserIds = await reminders.GetDueUserIdsAsync(ReminderType.DrugCooldown, time.GetUtcNow());

        foreach (var userId in dueUserIds)
        {
            try
            {
                await ProcessDrugCooldownAsync(userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Drug cooldown reminder failed for Discord user {UserId}", userId);
            }
        }
    }

    /// <summary>Asks Torn for the user's drug cooldown, sends a reminder if one is due, and saves the progress.</summary>
    private async Task ProcessDrugCooldownAsync(ulong userId)
    {
        var apiKey = await users.GetTornApiKeyAsync(userId);
        if (apiKey is null) return;

        var result = await torn.GetCooldownsAsync(apiKey);
        var reminder = await reminders.GetAsync(userId, ReminderType.DrugCooldown);
        if (reminder is null) return;

        var now = time.GetUtcNow();

        if (result.Cooldowns is not { } cooldowns)
        {
            reminder.Postpone(result.KeyStatus, now);
        }
        else
        {
            reminder.Update(cooldowns.Drug, now);

            if (reminder.IsMessageDue(cooldowns.Drug, now))
            {
                if (await messages.TrySendDirectMessageAsync(userId, DrugCooldownMessage))
                {
                    reminder.MarkSent(now);
                }
                else
                {
                    reminder.PostponeBlockedMessage(now);
                    logger.LogInformation("Discord user {UserId} can't be sent direct messages", userId);
                }
            }
        }

        await reminders.UpdateAsync(reminder);
    }
}
