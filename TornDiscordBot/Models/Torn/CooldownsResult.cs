using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Models.Torn;

/// <summary>The response to a request for a player's cooldowns.</summary>
/// <param name="TornKeyStatus">What the request showed about the API key.</param>
/// <param name="Cooldowns">The cooldowns, or <see langword="null"/> if Torn didn't return them.</param>
public sealed record CooldownsResult(TornKeyStatus TornKeyStatus, Cooldowns? Cooldowns = null);
