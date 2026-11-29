using TornDiscordBot.Entities;
using TornDiscordBot.Models;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Builders;

/// <summary>Builds the direct messages about reminders.</summary>
public static class ReminderMessageBuilder
{
    /// <summary>Creates the message for a kind of reminder, with buttons that open the matching Torn pages.</summary>
    /// <param name="type">The kind of reminder.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind of reminder is unknown.</exception>
    public static ReminderMessage Create(ReminderType type) => type switch
    {
        ReminderType.DrugCooldown => new ReminderMessage("Your drug cooldown is over.",
        [
            new MessageLink("Items - Drugs", "https://www.torn.com/item.php#drugs-items")
        ]),
        ReminderType.BoosterCooldown => new ReminderMessage("Your booster cooldown is over.",
        [
            new MessageLink("Items", "https://www.torn.com/item.php")
        ]),
        ReminderType.EnergyFull => new ReminderMessage("Your energy is full.",
        [
            new MessageLink("Gym", "https://www.torn.com/gym.php")
        ]),
        ReminderType.NerveFull => new ReminderMessage("Your nerve is full.",
        [
            new MessageLink("Crimes", "https://www.torn.com/page.php?sid=crimes#/"),
            new MessageLink("Jail", "https://www.torn.com/jailview.php")
        ]),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown kind of reminder.")
    };

    /// <summary>
    /// Creates the warning that Torn rejects the user's key, with buttons that create a new key or open the user's
    /// API key settings.
    /// </summary>
    public static ReminderMessage CreateRejectedKeyWarning() => new(
        "⚠️ Torn rejected your API key, so your reminders have stopped. If you paused it, unpause it. If you deleted " +
        "it, create a new one and run `/register`. Reminders resume within an hour.",
        [
            new MessageLink("Create a new key", TornUrls.CreateKey),
            new MessageLink("API settings", "https://www.torn.com/preferences.php#tab=api")
        ]);
}
