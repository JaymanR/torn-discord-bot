namespace TornDiscordBot.Models.Reminders;

/// <summary>A user's company addiction beside the threshold they chose.</summary>
/// <param name="Points">The company effectiveness the user loses to addiction.</param>
/// <param name="Threshold">The addiction at which they want to be told.</param>
public sealed record CompanyAddiction(int Points, int Threshold);
