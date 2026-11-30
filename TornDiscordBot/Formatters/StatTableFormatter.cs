using TornDiscordBot.Models;

namespace TornDiscordBot.Formatters;

/// <summary>
/// Writes stats as tables with the names in one column and the values in another. Discord only lines columns up in a
/// code block, so each table is one.
/// </summary>
public static class StatTableFormatter
{
    /// <summary>The fewest spaces between a name and its value.</summary>
    private const string Gap = "  ";

    /// <summary>The widest a table is made where that can be helped, so that it's likely to fit a phone.</summary>
    private const int WidestLine = 33;

    /// <summary>Creates a stat's row, if there's a value for it.</summary>
    /// <param name="label">The name of the stat.</param>
    /// <param name="value">The stat's value in words.</param>
    /// <param name="note">Words to put after the value, such as a percentage.</param>
    /// <returns>The row, or <see langword="null"/> if there's no value.</returns>
    public static StatRow? Row(string label, string? value, string? note = null) =>
        value is null ? null : new StatRow(label, value, Note: note);

    /// <summary>Puts the rows that there are under a heading.</summary>
    /// <returns>The heading and its rows, or <see langword="null"/> if there are no rows.</returns>
    public static StatRow? Group(string heading, params StatRow?[] rows)
    {
        var written = rows.OfType<StatRow>().ToList();

        return written.Count > 0 ? new StatRow(heading, Rows: written) : null;
    }

    /// <summary>
    /// Writes each section's rows as tables, with the values of every section lined up on the right in one column and
    /// any notes after it. Rows that aren't under a heading share a table, and each heading's rows have their own,
    /// with the heading in bold above it.
    /// </summary>
    /// <param name="sections">
    /// Each section's heading, if it has one, with its rows and headings in order. Any rows that are
    /// <see langword="null"/> are left out.
    /// </param>
    /// <returns>
    /// Each heading with its tables as its lines, one for each. A section without rows has no lines.
    /// </returns>
    public static (string? Heading, IReadOnlyList<string?> Lines)[] Tables(
        params (string? Heading, IReadOnlyList<StatRow?> Rows)[] sections)
    {
        var split = sections.Select(section => (section.Heading, Tables: Split(section.Rows))).ToList();
        var columnEnd = FindColumnEnd(split.SelectMany(section => section.Tables).SelectMany(table => table.Stats));

        return
        [
            .. split.Select(section => (section.Heading,
                (IReadOnlyList<string?>)[.. section.Tables.Select(table => Write(table, columnEnd))]))
        ];
    }

    /// <summary>
    /// Puts rows into tables: a new one for each heading, and one for each run of rows that have none.
    /// </summary>
    private static List<StatTable> Split(IEnumerable<StatRow?> rows)
    {
        List<StatTable> tables = [];
        List<StatRow>? withoutHeading = null;

        foreach (var row in rows.OfType<StatRow>())
        {
            if (row.Rows is { } under)
            {
                tables.Add(new StatTable(row.Label, under));
                withoutHeading = null;
                continue;
            }

            if (withoutHeading is null)
            {
                withoutHeading = [];
                tables.Add(new StatTable(Heading: null, withoutHeading));
            }

            withoutHeading.Add(row);
        }

        return tables;
    }

    /// <summary>
    /// Finds the character at which the column of values ends: where the longest stat needs it to, but no further
    /// than leaves room within the widest line for the longest note.
    /// </summary>
    private static int FindColumnEnd(IEnumerable<StatRow> rows)
    {
        var stats = rows.ToList();
        if (stats.Count == 0) return 0;

        var longestStat = stats.Max(stat => stat.Label.Length + Gap.Length + stat.Value!.Length);
        var noteRoom = stats.Max(stat => string.IsNullOrEmpty(stat.Note) ? 0 : stat.Note.Length + 1);

        return Math.Min(longestStat, WidestLine - noteRoom);
    }

    /// <summary>
    /// Writes a table as a code block, with each value ending at the same character. A stat too long for that keeps
    /// its value just after its name.
    /// </summary>
    private static string Write(StatTable table, int columnEnd)
    {
        var lines = table.Stats.Select(stat =>
        {
            var room = Math.Max(0, columnEnd - stat.Label.Length - Gap.Length);

            return $"{stat.Label}{Gap}{stat.Value!.PadLeft(room)} {stat.Note}".TrimEnd();
        });

        var block = $"```\n{string.Join("\n", lines)}\n```";

        return table.Heading is null ? block : $"**{table.Heading}**\n{block}";
    }

    /// <summary>Rows that are written as one code block, with the heading above it if they have one.</summary>
    private sealed record StatTable(string? Heading, IReadOnlyList<StatRow> Stats);
}
