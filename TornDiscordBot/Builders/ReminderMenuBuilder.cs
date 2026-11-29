using NetCord.Rest;
using TornDiscordBot.Entities;

namespace TornDiscordBot.Builders;

/// <summary>Builds the menu for choosing reminders and the text shown with it.</summary>
public static class ReminderMenuBuilder
{
    /// <summary>The ID Discord sends back when the user makes a selection.</summary>
    public const string MenuId = "reminder-menu";

    public const string NotRegisteredReply = "Link your Torn API key with `/register` first, then run `/reminders`.";

    /// <summary>The direct message that checks the user can receive reminders.</summary>
    public const string ConfirmationMessage = "Your reminders are on. I'll send them to you here.";

    public const string BlockedMessagesWarning =
        "⚠️ I couldn't send you a direct message. In this server's privacy settings, allow direct messages from " +
        "server members. I'll keep trying once an hour when a reminder is due.";

    public const string MissingBarsAccessWarning =
        "⚠️ Your API key can't read your energy or nerve bars. Create a Minimal Access key, then run `/register` again.";

    /// <summary>The reminders a user can pick from, in the order they are listed.</summary>
    private static readonly (ReminderType Type, string Label, string Description)[] Choices =
    [
        (ReminderType.DrugCooldown, "Drug cooldown", "Messages you when your drug cooldown ends"),
        (ReminderType.BoosterCooldown, "Booster cooldown", "Messages you when your booster cooldown ends"),
        (ReminderType.EnergyFull, "Energy full", "Messages you when your energy is full"),
        (ReminderType.NerveFull, "Nerve full", "Messages you when your nerve is full")
    ];

    /// <summary>Creates the menu for picking any number of reminders, including none.</summary>
    /// <param name="enabled">The reminders to show as selected.</param>
    public static StringMenuProperties CreateMenu(IReadOnlyCollection<ReminderType> enabled)
    {
        var menuOptions = Choices.Select(choice =>
            new StringMenuSelectOptionProperties(choice.Label, choice.Type.ToString())
            {
                Description = choice.Description,
                Default = enabled.Contains(choice.Type)
            });

        return new StringMenuProperties(MenuId, menuOptions)
        {
            Placeholder = "No reminders selected",
            MinValues = 0,
            MaxValues = Choices.Length
        };
    }

    /// <summary>Describes which reminders are on and how they are sent.</summary>
    /// <param name="enabled">The reminders that are on.</param>
    public static string Summarize(IReadOnlyCollection<ReminderType> enabled)
    {
        var labels = Choices.Where(choice => enabled.Contains(choice.Type)).Select(choice => choice.Label).ToList();

        return labels.Count == 0
            ? "You have no reminders on. Pick the ones you want below. They're sent to you in a direct message."
            : $"Reminders on: **{string.Join(", ", labels)}**. They're sent to you in a direct message. " +
              "Change your choice below at any time.";
    }
}
