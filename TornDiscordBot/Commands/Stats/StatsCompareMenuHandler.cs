using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models.Stats;

namespace TornDiscordBot.Commands.Stats;

/// <summary>Handles the menu under a <c>/stats</c> summary that compares it with an earlier time.</summary>
public class StatsCompareMenuHandler(IRegisteredUserRepository users, ITornClient torn, TimeProvider time)
    : ComponentInteractionModule<StringMenuInteractionContext>
{
    /// <summary>
    /// Reads the stats again, with what they were at the picked time, and puts the summary with the changes in place of
    /// the reply. If Torn doesn't send the earlier stats, the summary is shown without them and the user is privately
    /// told why. If it doesn't send the current ones, the reply is left as it is. Anyone other than the user who ran
    /// the command is privately told to run it themselves, and a user who is no longer registered is told to register
    /// first.
    /// </summary>
    /// <param name="ownerId">The user who ran the command.</param>
    [ComponentInteraction(StatsBuilder.CompareMenuId)]
    public async Task CompareAsync(ulong ownerId)
    {
        if (Context.User.Id != ownerId)
        {
            await RespondAsync(InteractionCallback.Message(StatsBuilder.CreateNotOwnerReply()));
            return;
        }

        await RespondAsync(InteractionCallback.DeferredModifyMessage);

        var apiKey = await users.GetTornApiKeyAsync(ownerId);
        if (apiKey is null)
        {
            await FollowupAsync(StatsBuilder.CreateNotRegisteredReply());
            return;
        }

        var result = await torn.GetStatsWithAddictionAsync(apiKey);
        var now = time.GetUtcNow();
        var isDirectMessage = Context.Interaction.Context == InteractionContextType.BotDMChannel;

        if (result.Stats is not { } current)
        {
            await FollowupAsync(new InteractionMessageProperties
            {
                Components = StatsBuilder.Create(
                    result, ownerId, now, isDetailed: false, includePrivate: isDirectMessage),
                Flags = MessageFlags.Ephemeral | MessageFlags.IsComponentsV2
            });
            return;
        }

        var period = StatsBuilder.ReadPeriod(Context.SelectedValues[0]);
        var earlier = period is { } picked
            ? await torn.GetPersonalStatsAtDateAsync(
                apiKey, picked.DateBefore(now), StatsBuilder.GetComparedStats(current, isDirectMessage))
            : null;
        var comparison = period is { } compared && earlier?.Snapshot is { } snapshot
            ? new StatsComparison(compared, snapshot)
            : null;

        var components = StatsBuilder.Create(
            result, ownerId, now, isDetailed: false, includePrivate: isDirectMessage, comparison);

        await ModifyResponseAsync(message => ReplyBuilder.Fill(message, components));

        if (earlier is { Snapshot: null })
            await FollowupAsync(StatsBuilder.CreateNoComparisonReply(earlier.TornKeyStatus));
    }
}
