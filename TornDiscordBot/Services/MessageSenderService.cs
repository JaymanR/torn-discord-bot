using NetCord.Rest;
using TornDiscordBot.Interfaces;

namespace TornDiscordBot.Services;

/// <summary>Sends messages through the Discord REST API.</summary>
public class MessageSenderService(RestClient client) : IMessageSenderService
{
    /// <summary>Discord's error code for a user who doesn't accept messages from the bot.</summary>
    private const int CannotMessageUser = 50007;

    /// <summary>Discord's error code for a user who shares no server with the bot.</summary>
    private const int NoMutualServer = 50278;

    /// <inheritdoc />
    public async Task<bool> TrySendDirectMessageAsync(ulong userId, string message)
    {
        try
        {
            var channel = await client.GetDMChannelAsync(userId);
            await client.SendMessageAsync(channel.Id, new MessageProperties { Content = message });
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
}
