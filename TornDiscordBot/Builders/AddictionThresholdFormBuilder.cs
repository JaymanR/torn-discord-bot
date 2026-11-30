using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Builders;

/// <summary>Builds the form for choosing the company addiction threshold.</summary>
public static class AddictionThresholdFormBuilder
{
    /// <summary>The ID Discord sends back when the user submits the form.</summary>
    public const string FormId = "addiction-threshold-form";

    /// <summary>The ID of the box the threshold is typed in.</summary>
    public const string InputId = "addiction-threshold";

    /// <summary>The words for a submission that isn't a threshold.</summary>
    public static readonly string InvalidNotice =
        $"Not saved. Enter a whole number from {AddictionThreshold.Minimum} to {AddictionThreshold.Maximum}.";

    /// <summary>Creates the form, filled in with the current threshold.</summary>
    /// <param name="current">The user's threshold.</param>
    public static ModalProperties CreateForm(int current)
    {
        var input = new TextInputProperties(InputId, TextInputStyle.Short)
        {
            MinLength = 1,
            MaxLength = AddictionThreshold.Maximum.ToString().Length,
            Required = true,
            Value = current.ToString()
        };

        return new ModalProperties(FormId, "Company addiction")
        {
            Components =
            [
                new LabelProperties("Threshold", input)
                {
                    Description = $"You're told when your addiction reaches this number, from " +
                                  $"{AddictionThreshold.Minimum} to {AddictionThreshold.Maximum}."
                }
            ]
        };
    }
}
