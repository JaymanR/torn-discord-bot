using System.Globalization;

namespace TornDiscordBot.Formatters;

/// <summary>Writes numbers, money and times, and lines made of them, the way the bot's messages show them.</summary>
public static class StatFormatter
{
    /// <summary>What separates the entries on one line.</summary>
    private const string Separator = " · ";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>Puts words in front of a line, if there is a line.</summary>
    public static string? Prefix(string prefix, string? line) => line is null ? null : $"{prefix} {line}";

    /// <summary>Joins the entries that there are onto one line.</summary>
    /// <returns>The line, or <see langword="null"/> if there are no entries.</returns>
    public static string? Join(params string?[] entries)
    {
        var line = string.Join(Separator, entries.OfType<string>());

        return line.Length > 0 ? line : null;
    }

    /// <summary>Writes a whole number with separators between thousands, such as "48,210".</summary>
    public static string Number(long number) => number.ToString("N0", Culture);

    /// <summary>Writes a change with its sign.</summary>
    public static string Signed(long change) => change > 0 ? $"+{Number(change)}" : Number(change);

    /// <summary>Writes a number of things, such as "1 booster" or "3 boosters".</summary>
    public static string Count(long count, string thing) => $"{Number(count)} {thing}{(count == 1 ? "" : "s")}";

    /// <summary>Writes a change as a share of an amount, with its sign, such as "+0.8%".</summary>
    /// <param name="change">How much the amount changed.</param>
    /// <param name="whole">The amount it changed from, which isn't zero.</param>
    public static string SignedPercent(long change, long whole) =>
        $"{(change > 0 ? "+" : "")}{(change * 100m / whole).ToString("0.##", Culture)}%";

    /// <summary>Writes an amount of money, shortened to thousands, millions or billions, such as "$12.4m".</summary>
    public static string Money(long amount)
    {
        var size = Math.Abs((decimal)amount);
        var sign = amount < 0 ? "-" : "";

        var (divisor, unit) = size switch
        {
            >= 999_950_000 => (1_000_000_000m, "b"),
            >= 999_950 => (1_000_000m, "m"),
            >= 1_000 => (1_000m, "k"),
            _ => (1m, "")
        };

        var format = unit == "b" ? "0.##" : "0.#";

        return $"{sign}${(size / divisor).ToString(format, Culture)}{unit}";
    }

    /// <summary>Writes an amount of money to the dollar, such as "$1,250,000,000".</summary>
    public static string FullMoney(long amount) =>
        $"{(amount < 0 ? "-" : "")}${Math.Abs((decimal)amount).ToString("N0", Culture)}";

    /// <summary>Writes a change in money with its sign.</summary>
    public static string SignedMoney(long change) => change > 0 ? $"+{Money(change)}" : Money(change);

    /// <summary>Writes a length of time by its two largest units, such as "52d 4h" or "3h 20m".</summary>
    public static string Duration(TimeSpan duration) => duration switch
    {
        { TotalDays: >= 1 } => $"{Number(duration.Days)}d {duration.Hours}h",
        { TotalHours: >= 1 } => $"{duration.Hours}h {duration.Minutes}m",
        _ => $"{duration.Minutes}m"
    };

    /// <summary>Writes a moment as Discord's timestamp, which shows its date and time on the reader's clock.</summary>
    public static string ToDiscordTime(DateTimeOffset time) => $"<t:{time.ToUnixTimeSeconds()}:f>";
}
