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
    public async Task<bool> TrySendDirectMessageAsync(ulong userId, string message,
        IReadOnlyList<MessageLink>? links = null)
    {
        try
        {
            var channel = await client.GetDMChannelAsync(userId);
            await client.SendMessageAsync(channel.Id, CreateMessage(message, links));
            return true;
        }
        catch (RestException ex) when (ex.Error?.Code is CannotMessageUser or NoMutualServer)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public Task SendMessageInChannelAsync(ulong channelId, string message)
    {
        return client.SendMessageAsync(channelId, new MessageProperties { Content = message });
    }

    /// <summary>Creates a message with a row of link buttons, if there are any links.</summary>
    private static MessageProperties CreateMessage(string content, IReadOnlyList<MessageLink>? links)
    {
        var message = new MessageProperties { Content = content };

        if (links is { Count: > 0 })
        {
            var buttons = links.Select(link => new LinkButtonProperties(link.Url, link.Label));
            message.Components = [new ActionRowProperties(buttons)];
        }

        return message;
    }
}
