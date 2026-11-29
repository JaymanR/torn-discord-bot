namespace TornDiscordBot.Models;

/// <summary>A button under a message that the bot responds to when it's pressed.</summary>
/// <param name="Label">The text on the button.</param>
/// <param name="Id">What Discord sends back when the button is pressed.</param>
public sealed record MessageAction(string Label, string Id);
