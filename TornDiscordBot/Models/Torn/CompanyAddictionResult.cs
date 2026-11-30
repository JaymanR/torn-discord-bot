using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Models.Torn;

/// <summary>The response to a request for a player's company addiction.</summary>
/// <param name="TornKeyStatus">What the request showed about the API key.</param>
/// <param name="Points">
/// The company effectiveness the player loses to addiction, zero if there is none or they have no company, or
/// <see langword="null"/> if Torn didn't say.
/// </param>
public sealed record CompanyAddictionResult(TornKeyStatus TornKeyStatus, int? Points = null);
