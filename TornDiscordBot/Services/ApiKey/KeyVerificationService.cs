using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.DailyReports;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Services.ApiKey;

/// <summary>An <see cref="IKeyVerificationService"/> that asks Torn about the saved key.</summary>
public sealed class KeyVerificationService(
    IRegisteredUserRepository users,
    IReminderRepository reminders,
    IDailyReportRepository dailyReports,
    ITornClient torn,
    IKeyWarningService keyWarnings) : IKeyVerificationService
{
    /// <inheritdoc />
    public async Task<KeyVerificationResult> VerifyAsync(ulong discordUserId)
    {
        var apiKey = await users.GetTornApiKeyAsync(discordUserId);
        if (apiKey is null) return new KeyVerificationResult(KeyStatus: null);

        var keyStatus = await torn.ValidateKeyAsync(apiKey);
        if (keyStatus != TornKeyStatus.Valid) return new KeyVerificationResult(keyStatus);

        var wasWarned = await users.IsRejectedKeyWarningSentAsync(discordUserId);

        await keyWarnings.ReportKeyStatusAsync(discordUserId, keyStatus);
        await reminders.MakeDueAsync(discordUserId);
        await dailyReports.MakeDueAsync(discordUserId);

        var enabled = await reminders.GetEnabledTypesAsync(discordUserId);

        return new KeyVerificationResult(
            keyStatus,
            IsResumingReminders: wasWarned && enabled.Count > 0,
            IsMissingBarsAccess: await IsMissingBarsAccessAsync(discordUserId, enabled),
            IsMissingCompanyAccess: await IsMissingCompanyAccessAsync(discordUserId, enabled),
            IsMissingStatsAccess: await IsMissingStatsAccessAsync(discordUserId));
    }

    /// <inheritdoc />
    public async Task<bool> IsKeyRejectedAsync(ulong discordUserId, IReadOnlyCollection<ReminderType> types)
    {
        if (types.Count == 0) return false;

        var apiKey = await users.GetTornApiKeyAsync(discordUserId);

        return apiKey is not null && await torn.ValidateKeyAsync(apiKey) == TornKeyStatus.Invalid;
    }

    /// <inheritdoc />
    public async Task<bool> IsMissingBarsAccessAsync(ulong discordUserId, IReadOnlyCollection<ReminderType> types)
    {
        if (!types.Any(type => type is ReminderType.EnergyFull or ReminderType.NerveFull)) return false;

        var apiKey = await users.GetTornApiKeyAsync(discordUserId);

        return apiKey is not null &&
               (await torn.GetBarsAsync(apiKey)).TornKeyStatus == TornKeyStatus.AccessLevelTooLow;
    }

    /// <inheritdoc />
    public async Task<bool> IsMissingCompanyAccessAsync(ulong discordUserId, IReadOnlyCollection<ReminderType> types)
    {
        if (!types.Contains(ReminderType.CompanyAddiction)) return false;

        var apiKey = await users.GetTornApiKeyAsync(discordUserId);

        return apiKey is not null &&
               (await torn.GetCompanyAddictionAsync(apiKey)).TornKeyStatus == TornKeyStatus.AccessLevelTooLow;
    }

    /// <summary>Checks whether the daily report is on while the user's key can't read all of its stats.</summary>
    /// <returns><see langword="true"/> only if Torn shows that the key's access is too low.</returns>
    private async Task<bool> IsMissingStatsAccessAsync(ulong discordUserId)
    {
        if (!await dailyReports.IsOnAsync(discordUserId)) return false;

        var apiKey = await users.GetTornApiKeyAsync(discordUserId);

        return apiKey is not null && (await torn.GetPersonalStatsAsync(apiKey)).IsMissingAccess;
    }
}
