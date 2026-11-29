using NetCord.Rest;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Builders;

/// <summary>Builds the form for choosing how reminders repeat.</summary>
public static class SnoozeFormBuilder
{
    /// <summary>The ID Discord sends back when the user submits the form.</summary>
    public const string FormId = "snooze-form";

    /// <summary>The ID of the choice of how many times a reminder repeats.</summary>
    public const string RepeatsId = "snooze-repeats";

    /// <summary>The ID of the choice of time between repeats.</summary>
    public const string IntervalId = "snooze-interval";

    /// <summary>The numbers of repeats a user can pick from.</summary>
    private static readonly int[] RepeatChoices = [0, 1, 2, 3, 5];

    /// <summary>
    /// The minutes between repeats a user can pick from. None is shorter than the time between checks of a reminder.
    /// </summary>
    private static readonly int[] IntervalMinuteChoices = [5, 15, 30, 60, 120];

    /// <summary>Creates the form. A choice's value is the number of repeats, or of minutes.</summary>
    /// <param name="current">The settings to show as selected.</param>
    public static ModalProperties CreateForm(SnoozeSettings current)
    {
        var repeats = RepeatChoices.Select(count =>
            new RadioGroupOptionProperties(DescribeRepeats(count), count.ToString())
            {
                Default = count == current.Repeats
            });

        var intervals = IntervalMinuteChoices.Select(minutes =>
            new RadioGroupOptionProperties(DescribeInterval(TimeSpan.FromMinutes(minutes)), minutes.ToString())
            {
                Default = minutes == (int)current.Interval.TotalMinutes
            });

        return new ModalProperties(FormId, "Snooze")
        {
            Components =
            [
                new LabelProperties("Repeat a reminder", new RadioGroupProperties(RepeatsId, repeats))
                {
                    Description = "How many more times to send it if you haven't acted on it."
                },
                new LabelProperties("Time between repeats", new RadioGroupProperties(IntervalId, intervals))
            ]
        };
    }

    /// <summary>Puts a time between repeats into words, such as "15 minutes" or "1 hour".</summary>
    /// <param name="interval">A whole number of minutes. Whole hours are named as hours.</param>
    public static string DescribeInterval(TimeSpan interval)
    {
        var minutes = (int)interval.TotalMinutes;

        if (minutes % 60 != 0) return $"{minutes} minutes";

        return minutes == 60 ? "1 hour" : $"{minutes / 60} hours";
    }

    /// <summary>Gets the name of a number of repeats.</summary>
    private static string DescribeRepeats(int count) => count switch
    {
        0 => "Never",
        1 => "Once",
        _ => $"{count} times"
    };
}
