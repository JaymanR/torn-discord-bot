using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models;

namespace TornDiscordBot.Builders;

/// <summary>Builds replies in which each warning stands out in a colored box.</summary>
public static class ReplyBuilder
{
    /// <summary>The yellow of the bar down a warning's side.</summary>
    private static readonly Color WarningColor = new(0xF0B232);

    /// <summary>Puts a reply in place of the "thinking" message that a deferred response shows.</summary>
    /// <param name="message">The message being changed.</param>
    /// <param name="reply">What to show.</param>
    public static void Fill(MessageOptions message, Reply reply) => Fill(message, CreateComponents(reply));

    /// <summary>Puts components in place of what a message holds.</summary>
    /// <param name="message">The message being changed.</param>
    /// <param name="components">What the message is to be made of.</param>
    public static void Fill(MessageOptions message, IReadOnlyList<IMessageComponentProperties> components)
    {
        message.Components = components;
        message.Flags = MessageFlags.IsComponentsV2;
    }

    /// <summary>Creates the contents of a reply: its text, then a box for each warning.</summary>
    /// <param name="reply">What to show.</param>
    public static IReadOnlyList<IMessageComponentProperties> CreateComponents(Reply reply)
    {
        List<IMessageComponentProperties> components = [];

        if (reply.Text is not null)
            components.Add(new TextDisplayProperties(reply.Text));

        components.AddRange(reply.Warnings.Select(CreateWarningBox));

        return components;
    }

    /// <summary>
    /// Creates the parts of a container that hold sections of lines, each after a dividing line. Lines that are
    /// <see langword="null"/> are left out, as is a section with none left.
    /// </summary>
    /// <param name="sections">Each section's lines, and its heading if it has one.</param>
    public static IReadOnlyList<IComponentContainerComponentProperties> CreateSections(
        IEnumerable<(string? Heading, IReadOnlyList<string?> Lines)> sections)
    {
        List<IComponentContainerComponentProperties> parts = [];

        foreach (var (heading, lines) in sections)
        {
            var written = lines.OfType<string>().ToList();
            if (written.Count == 0) continue;

            var text = string.Join("\n", written);
            parts.Add(new ComponentSeparatorProperties());
            parts.Add(new TextDisplayProperties(heading is null ? text : $"**{heading}**\n{text}"));
        }

        return parts;
    }

    /// <summary>Creates the button under a reply that switches from the version shown to the other one.</summary>
    /// <param name="isDetailed">Whether the reply shows the detail rather than the summary.</param>
    /// <param name="showDetailsId">What Discord sends back when the button that shows the detail is pressed.</param>
    /// <param name="showSummaryId">What Discord sends back when the button that shows the summary is pressed.</param>
    public static ActionRowProperties CreateViewSwitch(bool isDetailed, string showDetailsId, string showSummaryId)
    {
        var (id, label) = isDetailed
            ? (showSummaryId, "Show summary")
            : (showDetailsId, "Show details");

        return [new ButtonProperties(id, label, ButtonStyle.Secondary)];
    }

    /// <summary>Creates the box for a warning, with a row of buttons if it has any links.</summary>
    private static ComponentContainerProperties CreateWarningBox(Warning warning)
    {
        List<IComponentContainerComponentProperties> contents =
        [
            new TextDisplayProperties($"**⚠️ {warning.Title}**\n{warning.Text}")
        ];

        if (warning.Links.Count > 0)
            contents.Add(new ActionRowProperties(
            [
                .. warning.Links.Select(link => new LinkButtonProperties(link.Url, link.Label))
            ]));

        return new ComponentContainerProperties(contents) { AccentColor = WarningColor };
    }
}
