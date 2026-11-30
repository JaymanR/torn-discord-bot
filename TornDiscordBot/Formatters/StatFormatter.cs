using System.Globalization;

namespace TornDiscordBot.Formatters;

/// <summary>Writes numbers, money and times the way the bot's messages show them.</summary>
public static class StatFormatter
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    /// <summary>The smallest amount written in millions, which is the first that rounds to "1m".</summary>
    private const int SmallestMillion = 999_950;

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

    /// <summary>
    /// Writes a change as a percentage short enough for a narrow column, such as "+4.13%" or "-12.5%". It has fewer
    /// decimals the larger it is, and anything that rounds to 1,000% or more is written as "999%+".
    /// </summary>
    /// <param name="change">How much the amount changed.</param>
    /// <param name="before">The amount it changed from.</param>
    /// <returns>
    /// The percentage, or <see langword="null"/> for a change from zero, which isn't a share of anything.
    /// </returns>
    public static string? ShortPercent(long change, long before)
    {
        if (change == 0) return "0%";
        if (before == 0) return null;

        var sign = change > 0 ? "+" : "-";
        var size = Math.Abs(change * 100m / before);
        if (size >= 999.5m) return $"{sign}999%+";

        var format = size switch
        {
            < 9.995m => "0.##",
            < 99.95m => "0.#",
            _ => "0"
        };

        return $"{sign}{size.ToString(format, Culture)}%";
    }

    /// <summary>Writes an amount of money, shortened to thousands, millions or billions, such as "$12.4m".</summary>
    public static string Money(long amount) => $"{(amount < 0 ? "-" : "")}${Shorten(Math.Abs((decimal)amount))}";

    /// <summary>
    /// Writes a whole number, shortened from a million up, such as "48.2m". A smaller one is written in full.
    /// </summary>
    public static string ShortNumber(long number)
    {
        var size = Math.Abs((decimal)number);

        return size < SmallestMillion ? Number(number) : $"{(number < 0 ? "-" : "")}{Shorten(size)}";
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

    /// <summary>Writes an amount in thousands, millions or billions, whichever suits its size.</summary>
    /// <param name="size">The amount, which isn't negative.</param>
    private static string Shorten(decimal size)
    {
        var (divisor, unit) = size switch
        {
            >= 999_950_000 => (1_000_000_000m, "b"),
            >= SmallestMillion => (1_000_000m, "m"),
            >= 1_000 => (1_000m, "k"),
            _ => (1m, "")
        };

        var format = unit == "b" ? "0.##" : "0.#";

        return $"{(size / divisor).ToString(format, Culture)}{unit}";
    }
}
