using TornDiscordBot.Entities;

namespace TornDiscordBot.Models.Reminders;

/// <summary>When a user doesn't want to be sent reminders, week after week.</summary>
/// <param name="TimeZoneId">The IANA name of the time zone that the periods' times are in.</param>
/// <param name="Periods">The quiet periods of a week, at most one starting on each day.</param>
public sealed record QuietHours(string TimeZoneId, IReadOnlyList<QuietPeriod> Periods)
{
    /// <summary>The time zone of Torn time, which is UTC.</summary>
    public const string TornTimeZoneId = "Etc/UTC";

    private static readonly TimeSpan Week = TimeSpan.FromDays(7);

    /// <summary>What a user has until they choose otherwise: no quiet periods, in Torn time.</summary>
    public static readonly QuietHours Default = new(TornTimeZoneId, []);

    /// <summary>Gets the quiet period that starts on a day.</summary>
    /// <param name="day">The day of the week.</param>
    /// <returns>The period, or <see langword="null"/> if none starts that day.</returns>
    public QuietPeriod? On(DayOfWeek day) => Periods.SingleOrDefault(period => period.Day == day);

    /// <summary>Creates a copy in which the given days have a quiet period with these times.</summary>
    /// <param name="days">The days to set. Any periods they already have are replaced.</param>
    /// <param name="from">The time each period starts.</param>
    /// <param name="until">The time each period ends.</param>
    public QuietHours WithDays(IReadOnlyCollection<DayOfWeek> days, TimeOnly from, TimeOnly until) => this with
    {
        Periods =
        [
            .. WithoutDays(days).Periods,
            .. days.Select(day => new QuietPeriod { Day = day, From = from, Until = until })
        ]
    };

    /// <summary>Creates a copy in which the given days have no quiet period.</summary>
    /// <param name="days">The days to clear.</param>
    public QuietHours WithoutDays(IReadOnlyCollection<DayOfWeek> days) => this with
    {
        Periods = Periods.Where(period => !days.Contains(period.Day)).ToList()
    };

    /// <summary>
    /// Gets when it stops being quiet, following on through any periods that touch or overlap the one under way.
    /// </summary>
    /// <param name="time">The moment to look from.</param>
    /// <returns>
    /// The end, or <see langword="null"/> if it isn't quiet at that moment. If quiet periods fill the whole week, the
    /// result is a week or more later.
    /// </returns>
    public DateTimeOffset? EndsAt(DateTimeOffset time)
    {
        var end = time;

        while (end - time < Week && LatestEndOfPeriodsCovering(end) is { } later)
            end = later;

        return end > time ? end : null;
    }

    /// <summary>Gets when the next quiet period starts.</summary>
    /// <param name="time">The moment to look from.</param>
    /// <returns>The start, or <see langword="null"/> if there are no quiet periods.</returns>
    public DateTimeOffset? NextStartAfter(DateTimeOffset time) =>
        PeriodsAround(time)
            .Where(period => period.Start > time)
            .Min(period => (DateTimeOffset?)period.Start);

    /// <summary>Gets the latest end among the periods under way at a moment, if there are any.</summary>
    private DateTimeOffset? LatestEndOfPeriodsCovering(DateTimeOffset time) =>
        PeriodsAround(time)
            .Where(period => period.Start <= time && time < period.End)
            .Max(period => (DateTimeOffset?)period.End);

    /// <summary>Gets the periods that start from the day before a moment's date to a week after it.</summary>
    private IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> PeriodsAround(DateTimeOffset time)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, timeZone).DateTime);

        for (var date = today.AddDays(-1); date <= today.AddDays(7); date = date.AddDays(1))
        {
            if (On(date.DayOfWeek) is not { } period) continue;

            var endDate = period.Until > period.From ? date : date.AddDays(1);

            yield return (
                ToMoment(date.ToDateTime(period.From), timeZone),
                ToMoment(endDate.ToDateTime(period.Until), timeZone));
        }
    }

    /// <summary>
    /// Converts a time on the clock to a moment. A time skipped when the clocks go forward counts as an hour later.
    /// </summary>
    private static DateTimeOffset ToMoment(DateTime clockTime, TimeZoneInfo timeZone)
    {
        if (timeZone.IsInvalidTime(clockTime))
            clockTime = clockTime.AddHours(1);

        return new DateTimeOffset(clockTime, timeZone.GetUtcOffset(clockTime));
    }
}
