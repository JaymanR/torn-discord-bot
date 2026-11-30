namespace TornDiscordBot.Models.ApiKey;

/// <summary>What checking a user's saved API key showed.</summary>
/// <param name="KeyStatus">What Torn said about the key, or <see langword="null"/> if the user isn't registered.</param>
/// <param name="IsResumingReminders">
/// Whether the user had been warned that the key was rejected and has reminders that now carry on.
/// </param>
/// <param name="IsMissingBarsAccess">Whether a reminder that's on needs bars that the key can't read.</param>
/// <param name="IsMissingCompanyAccess">
/// Whether the addiction alert is on and the key can't read company addiction.
/// </param>
/// <param name="IsMissingStatsAccess">
/// Whether the daily report is on and the key can't read some or all of its stats.
/// </param>
public sealed record KeyVerificationResult(
    TornKeyStatus? KeyStatus,
    bool IsResumingReminders = false,
    bool IsMissingBarsAccess = false,
    bool IsMissingCompanyAccess = false,
    bool IsMissingStatsAccess = false);
