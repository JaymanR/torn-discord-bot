using NetCord.Rest;
using TornDiscordBot.Models;

namespace TornDiscordBot.Interfaces;

/// <summary>Sends messages to Discord.</summary>
public interface IMessageSenderService
{
    /// <summary>Sends a user a direct message.</summary>
    /// <param name="userId">The ID of the Discord user.</param>
    /// <param name="message">The message content.</param>
    /// <param name="links">Buttons under the message that open web pages.</param>
    /// <param name="action">
    /// A button under the message that the bot responds to, shown before the links. There can be five buttons in all.
    /// </param>
    /// <returns>
    /// <see langword="false"/> if Discord doesn't let the bot message this user, for example because they block direct
    /// messages. Other failures throw.
    /// </returns>
    public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
        IReadOnlyList<MessageLink>? links = null, MessageAction? action = null);

    /// <summary>Sends a user a direct message laid out with components.</summary>
    /// <param name="userId">The ID of the Discord user.</param>
    /// <param name="components">What the message is made of.</param>
    /// <returns>
    /// <see langword="false"/> if Discord doesn't let the bot message this user, for example because they block direct
    /// messages. Other failures throw.
    /// </returns>
    public Task<bool> TrySendDirectComponentsAsync(ulong userId,
        IReadOnlyList<IMessageComponentProperties> components);
    
    /// <summary>Sends a text message to a channel.</summary>
    /// <param name="channelId">The ID of the target channel.</param>
    /// <param name="message">The message content.</param>
    public Task SendMessageInChannelAsync(ulong channelId, string message);
}
