namespace TornDiscordBot.Models;

/// <summary>A link under a message shown as a button that opens a web page.</summary>
/// <param name="Label">The text on the button.</param>
/// <param name="Url">The address of the page.</param>
public sealed record MessageLink(string Label, string Url);
