using Microsoft.Extensions.Logging;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Extensions;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;

namespace TornDiscordBot.Services.DailyReports;

/// <summary>An <see cref="IDailyReportService"/> that sends reports by direct message.</summary>
public sealed class DailyReportService(
    IDailyReportRepository reports,
    IRegisteredUserRepository users,
    IQuietHoursRepository quietHours,
    ITornClient torn,
    IMessageSenderService messages,
    IKeyWarningService keyWarnings,
    TimeProvider time,
    ILogger<DailyReportService> logger) : IDailyReportService
{
    /// <summary>How long to wait before trying to message a user who couldn't be messaged.</summary>
    private static readonly TimeSpan BlockedMessageInterval = TimeSpan.FromHours(1);

    /// <summary>How long to wait before trying again if sending a report fails unexpectedly.</summary>
    private static readonly TimeSpan FailedSendInterval = TimeSpan.FromMinutes(5);

    /// <inheritdoc />
    public async Task<DailyReportStart?> TurnOnAsync(ulong discordUserId)
    {
        if (await reports.IsOnAsync(discordUserId)) return null;

        var apiKey = await users.GetTornApiKeyAsync(discordUserId);
        if (apiKey is null) return null;

        var result = await torn.GetStatsWithAddictionAsync(apiKey);
        var now = time.GetUtcNow();
        var report = new DailyReport { DiscordUserId = discordUserId };

        if (result.Stats is { } stats)
            report.Add(new StatsSnapshot(now, stats));

        report.NextCheckAt = result.Stats is null
            ? DailyReportExtensions.NextSnapshotRetry(result.TornKeyStatus, now)
            : report.NextSnapshotAt;

        await reports.AddAsync(report);

        var isSent = await messages.TrySendDirectMessageAsync(discordUserId, DailyReportReplyBuilder.Confirmation);

        return new DailyReportStart(
            result.TornKeyStatus,
            IsMissingStatsAccess: result.IsMissingAccess,
            IsMessageBlocked: !isSent);
    }

    /// <inheritdoc />
    public async Task ProcessDueAsync()
    {
        var dueUserIds = await reports.GetDueUserIdsAsync(time.GetUtcNow());

        foreach (var userId in dueUserIds)
        {
            try
            {
                await ProcessUserAsync(userId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The daily report failed for Discord user {UserId}", userId);
            }
        }
    }

    /// <summary>
    /// Reads the user's stats if they're due, sends the report if one is waiting, and sets when to look again.
    /// </summary>
    private async Task ProcessUserAsync(ulong userId)
    {
        var apiKey = await users.GetTornApiKeyAsync(userId);
        var report = await reports.GetAsync(userId);
        if (apiKey is null || report is null) return;

        var now = time.GetUtcNow();
        TornKeyStatus? keyStatus = null;
        DateTimeOffset? snapshotRetryAt = null;

        if (report.NextSnapshotAt <= now)
        {
            var result = await torn.GetStatsWithAddictionAsync(apiKey);
            keyStatus = result.TornKeyStatus;
            now = time.GetUtcNow();

            if (result.Stats is { } stats)
                report.Add(new StatsSnapshot(now, stats));
            else
                snapshotRetryAt = DailyReportExtensions.NextSnapshotRetry(result.TornKeyStatus, now);
        }

        DateTimeOffset? sendRetryAt = null;

        if (report.IsReportPending)
        {
            report.NextCheckAt = now + FailedSendInterval;
            await reports.UpdateAsync(report);

            sendRetryAt = await TrySendAsync(report, now);
        }

        var nextSnapshotAt = snapshotRetryAt ?? report.NextSnapshotAt;
        report.NextCheckAt = sendRetryAt < nextSnapshotAt ? sendRetryAt.Value : nextSnapshotAt;
        await reports.UpdateAsync(report);

        if (keyStatus is { } status)
            await keyWarnings.ReportKeyStatusAsync(userId, status);
    }

    /// <summary>Sends the waiting report, unless it's the user's quiet hours.</summary>
    /// <returns>When to try again, or <see langword="null"/> if the report was sent.</returns>
    private async Task<DateTimeOffset?> TrySendAsync(DailyReport report, DateTimeOffset now)
    {
        var quiet = await quietHours.GetAsync(report.DiscordUserId);
        if (quiet.EndsAt(now) is { } quietEndsAt) return quietEndsAt;

        var isDetailed = await reports.IsDetailedAsync(report.DiscordUserId);
        var message = DailyReportBuilder.Create(
            report.DiscordUserId, report.PreviousSnapshot!, report.LatestSnapshot!, isDetailed);

        if (await messages.TrySendDirectComponentsAsync(report.DiscordUserId, message))
        {
            report.IsReportPending = false;
            return null;
        }

        logger.LogInformation("Discord user {UserId} can't be sent direct messages", report.DiscordUserId);
        return now + BlockedMessageInterval;
    }
}
