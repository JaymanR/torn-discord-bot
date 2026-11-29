using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models.Reminders;

namespace TornDiscordBot.Builders;

/// <summary>Builds the panel that shows a user's settings, with buttons to change them.</summary>
public static class SettingsPanelBuilder
{
    /// <summary>The ID Discord sends back when the user presses the button that changes snooze.</summary>
    public const string ChangeSnoozeButtonId = "change-snooze";

    /// <summary>Creates a reply holding the panel, which only the user can see.</summary>
    /// <param name="snooze">How the user's reminders repeat.</param>
    public static InteractionMessageProperties CreateReply(SnoozeSettings snooze) => new()
    {
        Components = CreateComponents(snooze),
        Flags = MessageFlags.Ephemeral | MessageFlags.IsComponentsV2
    };

    /// <summary>Creates a private reply telling a user who isn't registered to register first.</summary>
    public static InteractionMessageProperties CreateNotRegisteredReply() => new()
    {
        Content = "Link your Torn API key with `/register` first, then run `/settings`.",
        Flags = MessageFlags.Ephemeral
    };

    /// <summary>Creates the contents of the panel.</summary>
    /// <param name="snooze">How the user's reminders repeat.</param>
    /// <param name="notice">A line to show under the settings, such as what has just changed.</param>
    public static IReadOnlyList<IMessageComponentProperties> CreateComponents(
        SnoozeSettings snooze, string? notice = null)
    {
        var changeSnooze = new ButtonProperties(ChangeSnoozeButtonId, "Change snooze", ButtonStyle.Primary);

        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties("## Your settings"),
            new ComponentSectionProperties(changeSnooze,
            [
                new TextDisplayProperties($"**Snooze**\n{DescribeSnooze(snooze)}")
            ])
        ];

        if (notice is not null)
            contents.Add(new TextDisplayProperties($"-# {notice}"));

        return [new ComponentContainerProperties(contents)];
    }

    /// <summary>Says whether a change to snooze made a difference and, if it did, what it was before.</summary>
    /// <param name="before">The settings before the change.</param>
    /// <param name="after">The settings now.</param>
    public static string DescribeSnoozeChange(SnoozeSettings before, SnoozeSettings after) =>
        DescribeSnooze(before) == DescribeSnooze(after)
            ? "No changes."
            : $"Saved. Before: {DescribeSnooze(before)}";

    /// <summary>Puts how reminders repeat into words. The time between repeats is left out if there are none.</summary>
    private static string DescribeSnooze(SnoozeSettings snooze)
    {
        var interval = SnoozeFormBuilder.DescribeInterval(snooze.Interval);

        return snooze.Repeats switch
        {
            0 => "Off. Each reminder is sent once.",
            1 => $"If user takes no action. Repeats once, {interval} after the reminder.",
            _ => $"Repeats {snooze.Repeats} times if user does not take action, {interval} apart."
        };
    }
}
