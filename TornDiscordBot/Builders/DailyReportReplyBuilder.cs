using NetCord;
using NetCord.Rest;
using TornDiscordBot.Entities;
using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Builders;

/// <summary>Builds the messages about the daily report: turning it on, and asking to see it again.</summary>
public static class DailyReportReplyBuilder
{
    /// <summary>The direct message confirming that the report has just been turned on.</summary>
    public const string Confirmation =
        "The daily report is now on. It's sent after the Torn day ends, at 00:05 TCT. Run `/daily-report` to see " +
        "the latest one again.";

    /// <summary>
    /// Creates the reply to a user who asked to see their latest report. The report is visible to everyone in the
    /// channel, and has the private stats only in a direct message. A reply saying there's no report is visible only
    /// to the user.
    /// </summary>
    /// <param name="isRegistered">Whether the user has linked a Torn API key.</param>
    /// <param name="report">The user's daily report, or <see langword="null"/> if it isn't on.</param>
    /// <param name="isDetailed">Whether the user last chose to see every stat that changed.</param>
    /// <param name="isDirectMessage">Whether the reply goes to the user's direct messages with the bot.</param>
    public static InteractionMessageProperties CreateLatestReply(
        bool isRegistered, DailyReport? report, bool isDetailed, bool isDirectMessage)
    {
        if (!isRegistered)
            return CreatePrivateReply("Link your Torn API key with `/register` first.");

        if (report is null)
            return CreatePrivateReply("The daily report is off. Turn it on in `/settings`.");

        if (report is not { PreviousSnapshot: { } previous, LatestSnapshot: { } latest })
            return CreatePrivateReply(
                "There's no report yet. The first one comes after the next 00:05 TCT. " +
                "`/stats` shows your numbers now.");

        return new InteractionMessageProperties
        {
            Components = DailyReportBuilder.Create(
                report.DiscordUserId, previous, latest, isDetailed, includePrivate: isDirectMessage),
            Flags = MessageFlags.IsComponentsV2
        };
    }

    /// <summary>
    /// Creates a report again in the chosen version, if it's the one whose stats are still saved.
    /// </summary>
    /// <param name="report">The user's daily report, or <see langword="null"/> if it isn't on.</param>
    /// <param name="reportId">Which report the message holds.</param>
    /// <param name="isDetailed">Whether to show every stat that changed instead of the summary.</param>
    /// <param name="isDirectMessage">Whether the message is in the user's direct messages with the bot.</param>
    /// <returns>
    /// The report, or <see langword="null"/> if the report is off or has newer stats than the message.
    /// </returns>
    public static IReadOnlyList<IMessageComponentProperties>? CreateSwitchedReport(
        DailyReport? report, long reportId, bool isDetailed, bool isDirectMessage) =>
        report is { PreviousSnapshot: { } previous, LatestSnapshot: { } latest } &&
        DailyReportBuilder.GetReportId(latest) == reportId
            ? DailyReportBuilder.Create(
                report.DiscordUserId, previous, latest, isDetailed, includePrivate: isDirectMessage)
            : null;

    /// <summary>Creates a private reply saying why a report's button can't switch it.</summary>
    /// <param name="report">The user's daily report, or <see langword="null"/> if it isn't on.</param>
    public static InteractionMessageProperties CreateCannotSwitchReply(DailyReport? report) =>
        CreatePrivateReply(report is null
            ? "The daily report is off, so this one can't change. Turn it on in `/settings`."
            : "The stats for this report are no longer saved, so it can't change. `/daily-report` shows your " +
              "latest one.");

    /// <summary>Creates a private reply saying that a report's button is only for the user it's about.</summary>
    public static InteractionMessageProperties CreateNotOwnerReply() => CreatePrivateReply(
        "Only the person this report is about can change it. Run `/daily-report` to see your own.");

    /// <summary>Says what turning the report on will do now, going by what Torn said about the key.</summary>
    /// <param name="start">What happened when it was turned on.</param>
    public static string DescribeStart(DailyReportStart start) => start.KeyStatus == TornKeyStatus.Unavailable
        ? "Daily report on. I couldn't reach Torn, so I'll try again shortly."
        : "Daily report on.";

    /// <summary>Gets the warnings about anything that would stop the report, or part of it, arriving.</summary>
    /// <param name="start">What happened when it was turned on.</param>
    public static IReadOnlyList<Warning> CreateStartWarnings(DailyReportStart start)
    {
        List<Warning> warnings = [];

        if (start.IsMessageBlocked)
            warnings.Add(WarningBuilder.DailyReportMessagesBlocked);

        if (start.KeyStatus == TornKeyStatus.Invalid)
            warnings.Add(WarningBuilder.DailyReportKeyRejected);
        else if (start.IsMissingStatsAccess)
            warnings.Add(WarningBuilder.MissingStatsAccess);

        return warnings;
    }

    /// <summary>Creates a reply of plain words that only the user can see.</summary>
    private static InteractionMessageProperties CreatePrivateReply(string content) => new()
    {
        Content = content,
        Flags = MessageFlags.Ephemeral
    };
}
