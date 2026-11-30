using NetCord;
using NetCord.Rest;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models;

namespace TornDiscordBot.Services;

/// <summary>Sends messages through the Discord REST API.</summary>
public class MessageSenderService(RestClient client) : IMessageSenderService
{
    /// <summary>Discord's error code for a user who doesn't accept messages from the bot.</summary>
    private const int CannotMessageUser = 50007;

    /// <summary>Discord's error code for a user who shares no server with the bot.</summary>
    private const int NoMutualServer = 50278;

    /// <inheritdoc />
    public Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
        IReadOnlyList<MessageLink>? links = null, MessageAction? action = null) =>
        TrySendToUserAsync(userId, CreateMessage(message, links, action));

    /// <inheritdoc />
    public Task<bool> TrySendDirectComponentsAsync(ulong userId,
        IReadOnlyList<IMessageComponentProperties> components) =>
        TrySendToUserAsync(userId,
            new MessageProperties { Components = components, Flags = MessageFlags.IsComponentsV2 });

    /// <inheritdoc />
    public Task SendMessageInChannelAsync(ulong channelId, string message)
    {
        return client.SendMessageAsync(channelId, new MessageProperties { Content = message });
    }

    /// <summary>Sends a message to a user's direct message channel.</summary>
    /// <returns><see langword="false"/> if Discord doesn't let the bot message the user.</returns>
    private async Task<bool> TrySendToUserAsync(ulong userId, MessageProperties message)
    {
        try
        {
            var channel = await client.GetDMChannelAsync(userId);
            await client.SendMessageAsync(channel.Id, message);
            return true;
        }
        catch (RestException ex) when (ex.Error?.Code is CannotMessageUser or NoMutualServer)
        {
            return false;
        }
    }

    /// <summary>Creates a message with a row of buttons, if there are any.</summary>
    private static MessageProperties CreateMessage(
        string content, IReadOnlyList<MessageLink>? links, MessageAction? action)
    {
        List<IActionRowComponentProperties> buttons = [];

        if (action is not null)
            buttons.Add(new ButtonProperties(action.Id, action.Label, ButtonStyle.Primary));

        buttons.AddRange((links ?? []).Select(link => new LinkButtonProperties(link.Url, link.Label)));

        var message = new MessageProperties { Content = content };

        if (buttons.Count > 0)
            message.Components = [new ActionRowProperties(buttons)];

        return message;
    }
}
