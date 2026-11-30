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
    public static void Fill(MessageOptions message, Reply reply)
    {
        message.Components = CreateComponents(reply);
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
