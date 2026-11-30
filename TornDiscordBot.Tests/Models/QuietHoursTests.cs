using TornDiscordBot.Entities;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Tests.Models;

/// <summary>Tests for working out when it is quiet.</summary>
public sealed class QuietHoursTests
{
    [Fact]
    public void Default_IsNeverQuiet()
    {
        Assert.Null(QuietHours.Default.EndsAt(January(2, 3)));
        Assert.Null(QuietHours.Default.NextStartAfter(January(2, 3)));
    }

    [Theory]
    [InlineData(2, 12, 59, false)]
    [InlineData(2, 13, 0, true)]
    [InlineData(2, 14, 59, true)]
    [InlineData(2, 15, 0, false)]
    [InlineData(3, 14, 0, false)] // the same time the next day
    public void EndsAt_IsSetOnlyWhileQuiet(int day, int hour, int minute, bool isQuiet)
    {
        var quietHours = Quiet(Period(DayOfWeek.Friday, 13, 15));

        var end = quietHours.EndsAt(January(day, hour, minute));

        Assert.Equal(isQuiet ? January(2, 15) : null, end);
    }

    [Theory]
    [InlineData(2, 23)]
    [InlineData(3, 0)]
    [InlineData(3, 6)]
    public void EndsAt_FollowsAPeriodPastMidnight(int day, int hour)
    {
        var quietHours = Quiet(Period(DayOfWeek.Friday, 23, 7));

        Assert.Equal(January(3, 7), quietHours.EndsAt(January(day, hour)));
    }

    [Fact]
    public void EndsAt_LastsADay_WhenItEndsAtTheTimeItStarts()
    {
        var quietHours = Quiet(Period(DayOfWeek.Friday, 9, 9));

        Assert.Equal(January(3, 9), quietHours.EndsAt(January(2, 9)));
    }

    [Theory]
    [InlineData(7)] // starts as the first ends
    [InlineData(6)] // starts before the first ends
    public void EndsAt_CarriesOnThroughAFollowingPeriod(int secondStart)
    {
        var quietHours = Quiet(Period(DayOfWeek.Friday, 23, 7), Period(DayOfWeek.Saturday, secondStart, 10));

        Assert.Equal(January(3, 10), quietHours.EndsAt(January(2, 23)));
    }

    [Fact]
    public void EndsAt_IsAtLeastAWeekAway_WhenTheWholeWeekIsQuiet()
    {
        var quietHours = QuietHours.Default.WithDays(Enum.GetValues<DayOfWeek>(), new(0, 0), new(0, 0));

        var end = quietHours.EndsAt(January(2, 12));

        Assert.True(end >= January(9, 12));
    }

    [Theory]
    [InlineData(2, 12, 2)]
    [InlineData(2, 23, 9)] // one is under way, so the next is a week later
    public void NextStartAfter_FindsTheNextPeriod(int day, int hour, int expectedDay)
    {
        var quietHours = Quiet(Period(DayOfWeek.Friday, 23, 7));

        Assert.Equal(January(expectedDay, 23), quietHours.NextStartAfter(January(day, hour)));
    }

    [Theory]
    [InlineData(1, 23)] // winter, when London is on UTC
    [InlineData(7, 22)] // summer, an hour ahead
    public void Periods_FollowDaylightSaving(int month, int expectedUtcHour)
    {
        var quietHours = new QuietHours("Europe/London", [Period(DayOfWeek.Friday, 23, 7)]);
        var thursday = new DateTimeOffset(2026, month, month == 1 ? 1 : 2, 12, 0, 0, TimeSpan.Zero);

        var start = quietHours.NextStartAfter(thursday);

        Assert.Equal(expectedUtcHour, start!.Value.UtcDateTime.Hour);
        Assert.Equal(DayOfWeek.Friday, start.Value.UtcDateTime.DayOfWeek);
    }

    [Fact]
    public void Periods_StartAnHourLater_WhenTheClocksSkipTheStartTime()
    {
        // London's clocks go from 01:00 to 02:00 on 29 March 2026.
        var quietHours = new QuietHours("Europe/London", [Period(DayOfWeek.Sunday, 1, 3)]);
        var before = new DateTimeOffset(2026, 3, 29, 0, 30, 0, TimeSpan.Zero);

        Assert.Equal(new DateTimeOffset(2026, 3, 29, 1, 0, 0, TimeSpan.Zero), quietHours.NextStartAfter(before));
        Assert.Equal(
            new DateTimeOffset(2026, 3, 29, 2, 0, 0, TimeSpan.Zero),
            quietHours.EndsAt(before.AddHours(1)));
    }

    [Fact]
    public void WithDays_ReplacesThoseDaysOnly()
    {
        var quietHours = Quiet(Period(DayOfWeek.Monday, 1, 2), Period(DayOfWeek.Tuesday, 1, 2));

        var changed = quietHours.WithDays([DayOfWeek.Tuesday, DayOfWeek.Friday], new(3, 0), new(4, 0));

        Assert.Equal(
            [(DayOfWeek.Monday, 1, 2), (DayOfWeek.Tuesday, 3, 4), (DayOfWeek.Friday, 3, 4)],
            ListHours(changed));
    }

    [Fact]
    public void WithoutDays_ClearsThoseDaysOnly()
    {
        var quietHours = Quiet(Period(DayOfWeek.Monday, 1, 2), Period(DayOfWeek.Tuesday, 1, 2));

        var changed = quietHours.WithoutDays([DayOfWeek.Monday, DayOfWeek.Friday]);

        Assert.Equal([(DayOfWeek.Tuesday, 1, 2)], ListHours(changed));
    }

    /// <summary>A moment in January 2026, in UTC. The 2nd is a Friday.</summary>
    private static DateTimeOffset January(int day, int hour, int minute = 0) =>
        new(2026, 1, day, hour, minute, 0, TimeSpan.Zero);

    private static QuietHours Quiet(params QuietPeriod[] periods) => new(QuietHours.TornTimeZoneId, periods);

    private static QuietPeriod Period(DayOfWeek day, int from, int until) =>
        new() { Day = day, From = new TimeOnly(from, 0), Until = new TimeOnly(until, 0) };

    /// <summary>Lists each period's day and the hours it starts and ends, in the order of the days.</summary>
    private static IEnumerable<(DayOfWeek Day, int From, int Until)> ListHours(QuietHours quietHours) =>
        quietHours.Periods.Select(p => (p.Day, p.From.Hour, p.Until.Hour)).Order();
}
