using TornDiscordBot.Extensions;
using TornDiscordBot.Models.Stats;

namespace TornDiscordBot.Tests.Extensions;

/// <summary>Tests for the dates that earlier stats are asked for.</summary>
public sealed class StatsPeriodExtensionsTests
{
    [Theory]
    [InlineData(StatsPeriod.Day, "2026-03-30")]
    [InlineData(StatsPeriod.Week, "2026-03-24")]
    [InlineData(StatsPeriod.Month, "2026-02-28")]
    [InlineData(StatsPeriod.ThreeMonths, "2025-12-31")]
    [InlineData(StatsPeriod.Year, "2025-03-31")]
    public void DateBefore_IsMidnightInTornTimeThatLongBeforeToday(StatsPeriod period, string expected)
    {
        var now = new DateTimeOffset(2026, 4, 1, 1, 30, 0, TimeSpan.FromHours(2));

        var date = period.DateBefore(now);

        Assert.Equal(DateTimeOffset.Parse($"{expected}T00:00:00Z"), date);
        Assert.Equal(TimeSpan.Zero, date.Offset);
    }
}
