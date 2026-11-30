namespace TornDiscordBot.Models;

/// <summary>What the bot answers a user with.</summary>
/// <param name="Text">The ordinary words, or <see langword="null"/> if there are only warnings.</param>
/// <param name="Warnings">The problems to point out.</param>
public sealed record Reply(string? Text, IReadOnlyList<Warning> Warnings);
