using TornDiscordBot.Entities;
using TornDiscordBot.Models;
using TornDiscordBot.Models.Reminders;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Builders;

/// <summary>Builds the direct messages about reminders.</summary>
public static class ReminderMessageBuilder
{
    /// <summary>The ID Discord sends back when the user presses the button that checks their key.</summary>
    public const string CheckKeyButtonId = "check-key";

    /// <summary>Creates the message for a kind of reminder, with buttons that open the matching Torn pages.</summary>
    /// <param name="type">The kind of reminder.</param>
    /// <param name="addiction">The numbers for the addiction alert to quote.</param>
    /// <exception cref="ArgumentOutOfRangeException">The kind of reminder is unknown.</exception>
    public static ReminderMessage Create(ReminderType type, CompanyAddiction? addiction = null) => type switch
    {
        ReminderType.DrugCooldown => new ReminderMessage("Your drug cooldown is over.",
        [
            new MessageLink("Items - Drugs", TornUrls.DrugItems)
        ]),
        ReminderType.BoosterCooldown => new ReminderMessage("Your booster cooldown is over.",
        [
            new MessageLink("Items", TornUrls.Items)
        ]),
        ReminderType.EnergyFull => new ReminderMessage("Your energy is full.",
        [
            new MessageLink("Gym", TornUrls.Gym)
        ]),
        ReminderType.NerveFull => new ReminderMessage("Your nerve is full.",
        [
            new MessageLink("Crimes", TornUrls.Crimes),
            new MessageLink("Jail", TornUrls.Jail)
        ]),
        ReminderType.CompanyAddiction => new ReminderMessage(DescribeAddiction(addiction),
        [
            new MessageLink("Travel Agency", TornUrls.TravelAgency)
        ]),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown kind of reminder.")
    };

    /// <summary>Creates the message confirming reminders that have just been turned on.</summary>
    /// <param name="turnedOn">The reminders that were turned on. At least one.</param>
    public static ReminderMessage CreateConfirmation(IReadOnlyCollection<ReminderType> turnedOn)
    {
        var subjects = turnedOn.Order().Select(GetSubject).ToList();
        var named = subjects.Count == 1
            ? subjects[0]
            : $"{string.Join(", ", subjects.SkipLast(1))} and {subjects[^1]}";

        return new ReminderMessage($"Reminders for {named} are now on.", []);
    }

    /// <summary>
    /// Creates the warning that Torn rejects the user's key, with buttons that check the key again, create a new one
    /// or open the user's API key settings.
    /// </summary>
    public static ReminderMessage CreateRejectedKeyWarning() => new(
        "Torn rejected your API key, so your reminders have stopped. If you paused it, unpause it and run " +
        "`/verify-key`. If you deleted it, create a new one and run `/register`.",
        [
            new MessageLink("Create a new key", TornUrls.CreateKey),
            new MessageLink("API settings", TornUrls.ApiKeySettings)
        ],
        new MessageAction("Check my key", CheckKeyButtonId));

    /// <summary>Gets the words of the addiction alert, with the numbers if they're known.</summary>
    private static string DescribeAddiction(CompanyAddiction? addiction) => addiction is null
        ? "Your company addiction has reached your threshold."
        : $"Your company addiction is {addiction.Points}. Your threshold is {addiction.Threshold}.";

    /// <summary>Gets the words that name what a kind of reminder is about, for use in a sentence.</summary>
    private static string GetSubject(ReminderType type) => type switch
    {
        ReminderType.DrugCooldown => "the drug cooldown",
        ReminderType.BoosterCooldown => "the booster cooldown",
        ReminderType.EnergyFull => "a full energy bar",
        ReminderType.NerveFull => "a full nerve bar",
        ReminderType.CompanyAddiction => "company addiction",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown kind of reminder.")
    };
}
