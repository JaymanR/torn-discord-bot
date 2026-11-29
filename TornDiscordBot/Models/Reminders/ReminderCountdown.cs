using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Models.Reminders;

/// <summary>How long a reminder has left to wait, according to Torn.</summary>
/// <param name="KeyStatus">What the request showed about the API key.</param>
/// <param name="Remaining">The time left, zero if the wait is over, or <see langword="null"/> if Torn didn't say.</param>
/// <param name="IsStackingEnergy">Whether the user is stacking energy, so shouldn't be reminded about it yet.</param>
public sealed record ReminderCountdown(KeyValidationResult KeyStatus, TimeSpan? Remaining, bool IsStackingEnergy = false);
