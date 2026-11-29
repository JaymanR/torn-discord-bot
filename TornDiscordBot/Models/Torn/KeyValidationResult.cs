namespace TornDiscordBot.Models.Torn;

/// <summary>The outcome of checking a Torn API key.</summary>
public enum KeyValidationResult
{
    /// <summary>Key works and can read the requested data.</summary>
    Valid,

    /// <summary>Torn says the key does not exist or is disabled.</summary>
    Invalid,

    /// <summary>Key exists but lacks the access needed to read the requested data.</summary>
    AccessLevelTooLow,

    /// <summary>Torn could not be reached or returned something unexpected; try again later.</summary>
    Unavailable
}
