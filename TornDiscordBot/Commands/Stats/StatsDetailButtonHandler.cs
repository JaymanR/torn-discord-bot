using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;

namespace TornDiscordBot.Commands.Stats;

/// <summary>Handles the buttons under a <c>/stats</c> reply that switch between the summary and every stat.</summary>
public class StatsDetailButtonHandler(IRegisteredUserRepository users, ITornClient torn, TimeProvider time)
    : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>Changes the reply to show every stat.</summary>
    /// <param name="ownerId">The user who ran the command.</param>
    [ComponentInteraction(StatsBuilder.ShowDetailsButtonId)]
    public Task ShowDetailsAsync(ulong ownerId) => SwitchAsync(ownerId, isDetailed: true);

    /// <summary>Changes the reply back to the summary.</summary>
    /// <param name="ownerId">The user who ran the command.</param>
    [ComponentInteraction(StatsBuilder.ShowSummaryButtonId)]
    public Task ShowSummaryAsync(ulong ownerId) => SwitchAsync(ownerId, isDetailed: false);

    /// <summary>
    /// Saves the chosen version for next time, then reads the stats again and puts that version in place of the reply.
    /// If Torn doesn't send them, the reply is left as it is and the user is privately told why. Anyone other than the
    /// user who ran the command is privately told to run it themselves, and a user who is no longer registered is told
    /// to register first.
    /// </summary>
    private async Task SwitchAsync(ulong ownerId, bool isDetailed)
    {
        if (Context.User.Id != ownerId)
        {
            await RespondAsync(InteractionCallback.Message(StatsBuilder.CreateNotOwnerReply()));
            return;
        }

        var apiKey = await users.GetTornApiKeyAsync(ownerId);
        if (apiKey is null)
        {
            await RespondAsync(InteractionCallback.Message(StatsBuilder.CreateNotRegisteredReply()));
            return;
        }

        await users.SaveStatsDetailedAsync(ownerId, isDetailed);

        // Asking Torn can take longer than Discord waits for a response.
        await RespondAsync(InteractionCallback.DeferredModifyMessage);

        var result = await torn.GetStatsWithAddictionAsync(apiKey);
        var isDirectMessage = Context.Interaction.Context == InteractionContextType.BotDMChannel;

        var components = StatsBuilder.Create(
            result, ownerId, time.GetUtcNow(), isDetailed, includePrivate: isDirectMessage);

        if (result.Stats is null)
        {
            await FollowupAsync(new InteractionMessageProperties
            {
                Components = components,
                Flags = MessageFlags.Ephemeral | MessageFlags.IsComponentsV2
            });
            return;
        }

        await ModifyResponseAsync(message => ReplyBuilder.Fill(message, components));
    }
}
