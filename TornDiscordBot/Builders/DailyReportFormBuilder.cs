using NetCord.Rest;

namespace TornDiscordBot.Builders;

/// <summary>Builds the form for choosing how much the daily report and <c>/stats</c> say.</summary>
public static class DailyReportFormBuilder
{
    /// <summary>The ID Discord sends back when the user submits the form.</summary>
    public const string FormId = "daily-report-form";

    /// <summary>The ID of the checkbox that asks for the detailed report.</summary>
    public const string DetailedId = "daily-report-detailed";

    /// <summary>Creates the form.</summary>
    /// <param name="isDetailed">Whether to show the checkbox as ticked.</param>
    public static ModalProperties CreateForm(bool isDetailed) => new(FormId, "Daily report")
    {
        Components =
        [
            new LabelProperties("Detailed report", new CheckboxProperties(DetailedId) { Default = isDetailed })
            {
                Description = "Every stat in the report and /stats, instead of a short summary."
            }
        ]
    };
}
