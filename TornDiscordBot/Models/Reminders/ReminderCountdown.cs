using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Models.Reminders;

/// <summary>How long a reminder has left to wait, according to Torn.</summary>
/// <param name="TornKeyStatus">What the request showed about the API key.</param>
/// <param name="Remaining">The time left, zero if the wait is over, or <see langword="null"/> if Torn didn't say.</param>
/// <param name="IsStackingEnergy">Whether the user is stacking energy, so shouldn't be reminded about it yet.</param>
/// <param name="Addiction">The company addiction, for that alert if Torn said what it is.</param>
public sealed record ReminderCountdown(
    TornKeyStatus TornKeyStatus,
    TimeSpan? Remaining,
    bool IsStackingEnergy = false,
    CompanyAddiction? Addiction = null);
