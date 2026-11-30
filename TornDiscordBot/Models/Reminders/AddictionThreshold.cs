namespace TornDiscordBot.Models.Reminders;

/// <summary>The company addiction at which a user wants to be told about it.</summary>
public static class AddictionThreshold
{
    /// <summary>What a user has until they choose otherwise.</summary>
    public const int Default = 10;

    /// <summary>The lowest threshold a user can choose.</summary>
    public const int Minimum = 1;

    /// <summary>The highest threshold a user can choose.</summary>
    public const int Maximum = 100;

    /// <summary>Reads a threshold that a user typed.</summary>
    /// <param name="text">What the user typed.</param>
    /// <param name="threshold">The threshold, if the text is a whole number in range.</param>
    /// <returns><see langword="true"/> if the text is a threshold.</returns>
    public static bool TryParse(string text, out int threshold) =>
        int.TryParse(text.Trim(), out threshold) && threshold is >= Minimum and <= Maximum;
}
