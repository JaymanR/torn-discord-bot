using TornDiscordBot.Models.Stats;

namespace TornDiscordBot.Extensions;

/// <summary>Adds the dates that each <see cref="StatsPeriod"/> reaches back to.</summary>
public static class StatsPeriodExtensions
{
    /// <param name="period">How far back to go.</param>
    extension(StatsPeriod period)
    {
        /// <summary>
        /// Gets the date this long before today, at midnight in Torn time (UTC), since Torn keeps earlier stats by day.
        /// </summary>
        /// <param name="now">The current time.</param>
        public DateTimeOffset DateBefore(DateTimeOffset now)
        {
            var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);

            return period switch
            {
                StatsPeriod.Day => today.AddDays(-1),
                StatsPeriod.Week => today.AddDays(-7),
                StatsPeriod.Month => today.AddMonths(-1),
                StatsPeriod.ThreeMonths => today.AddMonths(-3),
                StatsPeriod.Year => today.AddYears(-1),
                _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
            };
        }
    }
}
