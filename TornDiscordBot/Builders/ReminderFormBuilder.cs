using NetCord.Rest;
using TornDiscordBot.Entities;
using TornDiscordBot.Models;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Builders;

/// <summary>Builds the form for choosing reminders and the replies about those choices.</summary>
public static class ReminderFormBuilder
{
    /// <summary>The ID Discord sends back when the user submits the form.</summary>
    public const string FormId = "reminder-form";

    /// <summary>The ID of the form's checkboxes.</summary>
    public const string CheckboxesId = "reminder-choices";

    public const string NotRegisteredReply = "Link your Torn API key with `/register` first, then run `/reminders`.";

    public static readonly Warning BlockedMessagesWarning = new(
        "I couldn't send you a direct message",
        "In this server's privacy settings, allow direct messages from server members. I'll keep trying once an " +
        "hour when a reminder is due.",
        []);

    public static readonly Warning RejectedKeyWarning = new(
        "Your reminders won't arrive",
        "Torn rejected your API key. If you paused it, unpause it and run `/verify-key`. If you deleted it, create " +
        "a new one and run `/register`.",
        [new MessageLink("Create a new key", TornUrls.CreateKey)]);

    public static readonly Warning MissingBarsAccessWarning = new(
        "Your API key can't read your energy or nerve bars",
        "Create a Limited Access key, then run `/register` again.",
        []);

    public static readonly Warning MissingCompanyAccessWarning = new(
        "Your API key can't read your company addiction",
        "Create a key for this bot, or use a Limited Access key, then run `/register` again.",
        [new MessageLink("Create a key for this bot", TornUrls.CreateKey)]);

    /// <summary>The reminders a user can pick from, in the order they are listed.</summary>
    private static readonly (ReminderType Type, string Label, string Description)[] Choices =
    [
        (ReminderType.DrugCooldown, "Drug cooldown", "Messages you when your drug cooldown ends"),
        (ReminderType.BoosterCooldown, "Booster cooldown", "Messages you when your booster cooldown ends"),
        (ReminderType.EnergyFull, "Energy full", "Messages you when your energy is full"),
        (ReminderType.NerveFull, "Nerve full", "Messages you when your nerve is full"),
        (ReminderType.CompanyAddiction, "Company addiction", "Messages you when it reaches your threshold in /settings")
    ];

    /// <summary>Creates the form, with a checkbox for each reminder.</summary>
    /// <param name="enabled">The reminders to show as ticked.</param>
    public static ModalProperties CreateForm(IReadOnlyCollection<ReminderType> enabled)
    {
        var options = Choices.Select(choice =>
            new CheckboxGroupOptionProperties(choice.Label, choice.Type.ToString())
            {
                Description = choice.Description,
                Default = enabled.Contains(choice.Type)
            });

        var checkboxes = new CheckboxGroupProperties(CheckboxesId, options)
        {
            MinValues = 0,
            MaxValues = Choices.Length,
            Required = false
        };

        return new ModalProperties(FormId, "Choose your reminders")
        {
            Components =
            [
                new LabelProperties("Reminders", checkboxes)
                {
                    Description = "They're sent to you in a direct message."
                }
            ]
        };
    }

    /// <summary>Lists the reminders a change turned on, turned off and left on.</summary>
    /// <param name="before">The reminders that were on before the change.</param>
    /// <param name="after">The reminders that are on now.</param>
    public static string DescribeChanges(
        IReadOnlyCollection<ReminderType> before, IReadOnlyCollection<ReminderType> after)
    {
        if (before.Count == 0 && after.Count == 0) return "No changes. You have no reminders on.";

        (string Heading, ReminderType[] Types)[] groups =
        [
            ("Turned on", after.Except(before).ToArray()),
            ("Turned off", before.Except(after).ToArray()),
            ("Still on", after.Intersect(before).ToArray())
        ];

        var lines = groups
            .Where(group => group.Types.Length > 0)
            .Select(group => $"{group.Heading}: {ListLabels(group.Types)}");

        var unchanged = before.Count == after.Count && !after.Except(before).Any();

        return string.Join("\n", unchanged ? lines.Prepend("No changes.") : lines);
    }

    /// <summary>Joins the names of the given reminders, in the order they are listed in the form.</summary>
    private static string ListLabels(ReminderType[] types) =>
        string.Join(", ", Choices.Where(choice => types.Contains(choice.Type)).Select(choice => choice.Label));
}
