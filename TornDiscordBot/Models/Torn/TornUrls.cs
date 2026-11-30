namespace TornDiscordBot.Models.Torn;

/// <summary>The addresses on Torn that the bot calls or links to.</summary>
public static class TornUrls
{
    /// <summary>The base address of Torn API v2.</summary>
    public const string ApiBase = "https://api.torn.com/v2/";

    /// <summary>The user's items.</summary>
    public const string Items = "https://www.torn.com/item.php";

    /// <summary>The drugs among the user's items.</summary>
    public const string DrugItems = "https://www.torn.com/item.php#drugs-items";

    /// <summary>The gym, where energy is spent.</summary>
    public const string Gym = "https://www.torn.com/gym.php";

    /// <summary>The crimes page, where nerve is spent.</summary>
    public const string Crimes = "https://www.torn.com/page.php?sid=crimes#/";

    /// <summary>The jail, where nerve is also spent.</summary>
    public const string Jail = "https://www.torn.com/jailview.php";

    /// <summary>The travel agency, for flying to Switzerland's rehab clinic.</summary>
    public const string TravelAgency = "https://www.torn.com/page.php?sid=travel";

    /// <summary>The user's API key settings.</summary>
    public const string ApiKeySettings = "https://www.torn.com/preferences.php#tab=api";

    /// <summary>Opens Torn's new API key form, filled in with only the access the bot needs.</summary>
    public const string CreateKey =
        "https://www.torn.com/preferences.php#tab=api?step=addNewKey&user=bars,cooldowns,personalstats" +
        "&title=Torn%20Discord%20Bot&company=employees&sensitiveData=1";
}
