using System.Globalization;
using NetCord.Rest;
using TornDiscordBot.Entities;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Builders;

/// <summary>Builds the forms for setting and clearing quiet hours.</summary>
public static class QuietHoursFormBuilder
{
    /// <summary>The ID Discord sends back when the user submits the form that sets quiet hours.</summary>
    public const string SetFormId = "quiet-hours-form";

    /// <summary>The ID Discord sends back when the user submits the form that clears days.</summary>
    public const string ClearFormId = "clear-quiet-hours-form";

    /// <summary>The ID of the checkboxes of days, in either form.</summary>
    public const string DaysId = "quiet-days";

    /// <summary>The ID of the choice of when quiet hours start.</summary>
    public const string FromId = "quiet-from";

    /// <summary>The ID of the choice of when quiet hours end.</summary>
    public const string UntilId = "quiet-until";

    /// <summary>The ID of the choice of time zone.</summary>
    public const string TimeZoneId = "quiet-time-zone";

    private static readonly TimeOnly SuggestedFrom = new(23, 0);
    private static readonly TimeOnly SuggestedUntil = new(7, 0);

    /// <summary>The days of the week in the order they are listed.</summary>
    public static readonly IReadOnlyList<DayOfWeek> Week =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday,
        DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    /// <summary>
    /// The time zones a user can pick from, by IANA name. A Discord dropdown can't offer more than 25.
    /// </summary>
    private static readonly (string Id, string Name)[] TimeZones =
    [
        (QuietHours.TornTimeZoneId, "Torn time (UTC)"),
        ("Pacific/Honolulu", "Hawaii"),
        ("America/Anchorage", "Alaska"),
        ("America/Los_Angeles", "US Pacific (Los Angeles)"),
        ("America/Denver", "US Mountain (Denver)"),
        ("America/Phoenix", "Arizona"),
        ("America/Chicago", "US Central (Chicago)"),
        ("America/New_York", "US Eastern (New York)"),
        ("America/Halifax", "Atlantic Canada (Halifax)"),
        ("America/Sao_Paulo", "Brazil (São Paulo)"),
        ("Europe/London", "UK and Ireland"),
        ("Europe/Berlin", "Central Europe"),
        ("Europe/Athens", "Eastern Europe"),
        ("Africa/Johannesburg", "South Africa"),
        ("Europe/Moscow", "Moscow"),
        ("Asia/Dubai", "Gulf (Dubai)"),
        ("Asia/Karachi", "Pakistan"),
        ("Asia/Kolkata", "India"),
        ("Asia/Bangkok", "Thailand and Vietnam"),
        ("Asia/Singapore", "Singapore, China and Perth"),
        ("Asia/Tokyo", "Japan and Korea"),
        ("Australia/Adelaide", "Adelaide"),
        ("Australia/Brisbane", "Brisbane"),
        ("Australia/Sydney", "Sydney and Melbourne"),
        ("Pacific/Auckland", "New Zealand")
    ];

    /// <summary>
    /// Creates the form that gives the ticked days the same quiet hours. A day's value is its English name and a
    /// time's value is its hour.
    /// </summary>
    /// <param name="current">The user's quiet hours, whose time zone is shown as selected.</param>
    public static ModalProperties CreateSetForm(QuietHours current)
    {
        var days = Week.Select(day => new CheckboxGroupOptionProperties(day.ToString(), day.ToString()));

        var timeZones = TimeZones.Select(timeZone =>
            new StringMenuSelectOptionProperties(timeZone.Name, timeZone.Id)
            {
                Default = timeZone.Id == current.TimeZoneId
            });

        return new ModalProperties(SetFormId, "Quiet hours")
        {
            Components =
            [
                new LabelProperties("Days they start on", CreateDayCheckboxes(days, Week.Count))
                {
                    Description = "These hours replace any that the ticked days already have."
                },
                new LabelProperties("From", CreateHourMenu(FromId, SuggestedFrom)),
                new LabelProperties("Until", CreateHourMenu(UntilId, SuggestedUntil))
                {
                    Description = "If this isn't later than From, it means the next day."
                },
                new LabelProperties("Your time zone", new StringMenuProperties(TimeZoneId, timeZones))
            ]
        };
    }

    /// <summary>Creates the form that removes the quiet hours of the ticked days.</summary>
    /// <param name="current">The user's quiet hours. At least one day has some.</param>
    public static ModalProperties CreateClearForm(QuietHours current)
    {
        var days = Week
            .Select(current.On)
            .OfType<QuietPeriod>()
            .Select(period => new CheckboxGroupOptionProperties(period.Day.ToString(), period.Day.ToString())
            {
                Description = DescribeTimes(period.From, period.Until)
            });

        return new ModalProperties(ClearFormId, "Clear quiet hours")
        {
            Components =
            [
                new LabelProperties("Days to clear", CreateDayCheckboxes(days, current.Periods.Count))
            ]
        };
    }

    /// <summary>Gets the name of a time zone as the form lists it.</summary>
    /// <param name="timeZoneId">The IANA name of the time zone.</param>
    /// <returns>The listed name, or the IANA name if the form doesn't offer that time zone.</returns>
    public static string DescribeTimeZone(string timeZoneId) =>
        TimeZones.FirstOrDefault(timeZone => timeZone.Id == timeZoneId).Name ?? timeZoneId;

    /// <summary>Puts the start and end of a quiet period into words, such as "23:00 – 07:00".</summary>
    /// <param name="from">The time it starts.</param>
    /// <param name="until">The time it ends.</param>
    public static string DescribeTimes(TimeOnly from, TimeOnly until) =>
        $"{DescribeTime(from)} – {DescribeTime(until)}";

    /// <summary>Creates checkboxes of days, of which at least one must be ticked.</summary>
    private static CheckboxGroupProperties CreateDayCheckboxes(
        IEnumerable<CheckboxGroupOptionProperties> days, int count) =>
        new(DaysId, days)
        {
            MinValues = 1,
            MaxValues = count
        };

    /// <summary>Creates a dropdown of the hours of the day.</summary>
    private static StringMenuProperties CreateHourMenu(string id, TimeOnly selected) =>
        new(id, Enumerable.Range(0, 24).Select(hour =>
            new StringMenuSelectOptionProperties(DescribeTime(new TimeOnly(hour, 0)), hour.ToString())
            {
                Default = hour == selected.Hour
            }));

    /// <summary>Writes a time on the 24 hour clock.</summary>
    private static string DescribeTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);
}
