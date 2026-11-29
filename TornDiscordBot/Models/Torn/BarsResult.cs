namespace TornDiscordBot.Models.Torn;

/// <summary>The response to a request for a player's bars.</summary>
/// <param name="KeyStatus">What the request showed about the API key.</param>
/// <param name="Bars">The bars, or <see langword="null"/> if Torn didn't return them.</param>
public sealed record BarsResult(KeyValidationResult KeyStatus, Bars? Bars = null);
