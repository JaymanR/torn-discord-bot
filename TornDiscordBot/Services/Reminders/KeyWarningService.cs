using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Services.Reminders;

/// <summary>An <see cref="IKeyWarningService"/> that warns users by direct message.</summary>
public sealed class KeyWarningService(IRegisteredUserRepository users, IMessageSenderService messages)
    : IKeyWarningService
{
    /// <inheritdoc />
    public async Task ReportKeyStatusAsync(ulong discordUserId, KeyValidationResult keyStatus)
    {
        switch (keyStatus)
        {
            case KeyValidationResult.Valid:
                await users.SetRejectedKeyWarningSentAsync(discordUserId, false);
                break;
            case KeyValidationResult.Invalid when !await users.IsRejectedKeyWarningSentAsync(discordUserId):
                await SendWarningAsync(discordUserId);
                break;
            default:
                break; // already warned, or nothing to act on
        }
    }

    /// <summary>
    /// Sends the warning and records it. One that can't be delivered isn't recorded, so it's tried again later.
    /// </summary>
    private async Task SendWarningAsync(ulong discordUserId)
    {
        var warning = ReminderMessageBuilder.CreateRejectedKeyWarning();

        if (await messages.TrySendDirectMessageAsync(discordUserId, warning.Text, warning.Links))
            await users.SetRejectedKeyWarningSentAsync(discordUserId, true);
    }
}
