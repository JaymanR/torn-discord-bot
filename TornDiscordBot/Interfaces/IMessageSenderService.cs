using TornDiscordBot.Models;

namespace TornDiscordBot.Interfaces;

/// <summary>Sends messages to Discord.</summary>
public interface IMessageSenderService
{
    /// <summary>Sends a user a direct message.</summary>
    /// <param name="userId">The ID of the Discord user.</param>
    /// <param name="message">The message content.</param>
    /// <param name="links">Buttons to show under the message, five at most.</param>
    /// <returns>
    /// <see langword="false"/> if Discord doesn't let the bot message this user, for example because they block direct
    /// messages. Other failures throw.
    /// </returns>
    public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
        IReadOnlyList<MessageLink>? links = null);
    
    /// <summary>Sends a text message to a channel.</summary>
    /// <param name="channelId">The ID of the target channel.</param>
    /// <param name="message">The message content.</param>
    public Task SendMessageInChannelAsync(ulong channelId, string message);
}
