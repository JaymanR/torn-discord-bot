using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Services.ApiKey;

/// <summary>An <see cref="IKeyVerificationService"/> that asks Torn about the saved key.</summary>
public sealed class KeyVerificationService(
    IRegisteredUserRepository users,
    IReminderRepository reminders,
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

        var enabled = await reminders.GetEnabledTypesAsync(discordUserId);

        return new KeyVerificationResult(
            keyStatus,
            IsResumingReminders: wasWarned && enabled.Count > 0,
            IsMissingBarsAccess: await IsMissingBarsAccessAsync(discordUserId, enabled),
            IsMissingCompanyAccess: await IsMissingCompanyAccessAsync(discordUserId, enabled));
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
}
