namespace TornDiscordBot.Models.Torn;

/// <summary>Addresses of Torn pages that the bot links to from more than one place.</summary>
public static class TornUrls
{
    /// <summary>Opens Torn's new API key form, filled in with only the access the bot needs.</summary>
    public const string CreateKey =
        "https://www.torn.com/preferences.php#tab=api?step=addNewKey&title=Torn%20Discord%20Bot&user=bars,cooldowns";
}
