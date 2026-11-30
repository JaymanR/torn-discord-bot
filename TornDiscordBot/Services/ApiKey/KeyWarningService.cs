using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Services.ApiKey;

/// <summary>An <see cref="IKeyWarningService"/> that warns users by direct message.</summary>
public sealed class KeyWarningService(
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    IMessageSenderService messages,
    TimeProvider time) : IKeyWarningService
{
    /// <summary>
    /// Lets one report be handled at a time, as the reminders and the daily report could otherwise both find that a
    /// warning is unsent and each send it.
    /// </summary>
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    /// <inheritdoc />
    public async Task ReportKeyStatusAsync(ulong discordUserId, TornKeyStatus tornKeyStatus)
    {
        switch (tornKeyStatus)
        {
            case TornKeyStatus.Valid:
                await users.SetRejectedKeyWarningSentAsync(discordUserId, false);
                break;
            case TornKeyStatus.Invalid when !await users.IsRejectedKeyWarningSentAsync(discordUserId)
                                            && !await IsQuietAsync(discordUserId):
                await SendWarningOnceAsync(discordUserId);
                break;
            default:
                break;
        }
    }

    /// <summary>Checks whether it's the user's quiet hours now.</summary>
    private async Task<bool> IsQuietAsync(ulong discordUserId) =>
        (await quietHours.GetAsync(discordUserId)).EndsAt(time.GetUtcNow()) is not null;

    /// <summary>Sends the warning, unless another caller has just sent it.</summary>
    private async Task SendWarningOnceAsync(ulong discordUserId)
    {
        await OneAtATime.WaitAsync();

        try
        {
            if (!await users.IsRejectedKeyWarningSentAsync(discordUserId))
                await SendWarningAsync(discordUserId);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    /// <summary>
    /// Sends the warning and records it. One that can't be delivered isn't recorded, so it's tried again later.
    /// </summary>
    private async Task SendWarningAsync(ulong discordUserId)
    {
        var warning = ReminderMessageBuilder.CreateRejectedKeyWarning();

        var sent = await messages.TrySendDirectMessageAsync(
            discordUserId, warning.Text, warning.Links, warning.Action);

        if (sent)
            await users.SetRejectedKeyWarningSentAsync(discordUserId, true);
    }
}
