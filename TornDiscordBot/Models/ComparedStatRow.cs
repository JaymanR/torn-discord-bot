namespace TornDiscordBot.Models;

/// <summary>One row of a table comparing stats with what they were earlier.</summary>
/// <param name="Label">The name of the stat.</param>
/// <param name="Now">The stat's value now, in words.</param>
/// <param name="Then">The stat's earlier value in words, or <see langword="null"/> if there isn't one.</param>
/// <param name="Change">How much it changed, in words, or <see langword="null"/> if that can't be said.</param>
public sealed record ComparedStatRow(string Label, string Now, string? Then = null, string? Change = null);
