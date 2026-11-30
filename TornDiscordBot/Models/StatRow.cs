namespace TornDiscordBot.Models;

/// <summary>One row of a table of stats: a stat with its value, or a heading with the rows under it.</summary>
/// <param name="Label">The name of the stat, or the heading.</param>
/// <param name="Value">The stat's value in words, or <see langword="null"/> for a heading.</param>
/// <param name="Rows">The rows under a heading, or <see langword="null"/> for a stat.</param>
/// <param name="Note">Words to put after the value, outside the column of values.</param>
public sealed record StatRow(
    string Label, string? Value = null, IReadOnlyList<StatRow>? Rows = null, string? Note = null);
