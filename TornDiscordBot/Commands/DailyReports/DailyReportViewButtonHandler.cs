using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces.DailyReports;

namespace TornDiscordBot.Commands.DailyReports;

/// <summary>
/// Handles the buttons under a daily report that switch between the summary and every stat that changed.
/// </summary>
public class DailyReportViewButtonHandler(IDailyReportRepository reports)
    : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>Changes the report to show every stat that changed.</summary>
    /// <param name="ownerId">The user the report is about.</param>
    /// <param name="reportId">Which of their reports the message holds.</param>
    [ComponentInteraction(DailyReportBuilder.ShowDetailsButtonId)]
    public Task ShowDetailsAsync(ulong ownerId, long reportId) => SwitchAsync(ownerId, reportId, isDetailed: true);

    /// <summary>Changes the report back to the summary.</summary>
    /// <param name="ownerId">The user the report is about.</param>
    /// <param name="reportId">Which of their reports the message holds.</param>
    [ComponentInteraction(DailyReportBuilder.ShowSummaryButtonId)]
    public Task ShowSummaryAsync(ulong ownerId, long reportId) => SwitchAsync(ownerId, reportId, isDetailed: false);

    /// <summary>
    /// Puts the chosen version in place of the report, and saves the choice for the reports to come. If the stats the
    /// report was made from are no longer saved, it's left as it is and the user is privately told why. Anyone other
    /// than the user it's about is privately told to ask for their own.
    /// </summary>
    private async Task SwitchAsync(ulong ownerId, long reportId, bool isDetailed)
    {
        if (Context.User.Id != ownerId)
        {
            await RespondAsync(InteractionCallback.Message(DailyReportReplyBuilder.CreateNotOwnerReply()));
            return;
        }

        // Discord waits only a few seconds for the first response, so it goes before the database.
        await RespondAsync(InteractionCallback.DeferredModifyMessage);

        var report = await reports.GetAsync(ownerId);
        var isDirectMessage = Context.Interaction.Context == InteractionContextType.BotDMChannel;

        var components = DailyReportReplyBuilder.CreateSwitchedReport(report, reportId, isDetailed, isDirectMessage);
        if (components is null)
        {
            await FollowupAsync(DailyReportReplyBuilder.CreateCannotSwitchReply(report));
            return;
        }

        await reports.ToggleDetailedAsync(ownerId, isDetailed);
        await ModifyResponseAsync(message => ReplyBuilder.Fill(message, components));
    }
}
