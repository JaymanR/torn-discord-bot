namespace TornDiscordBot.Models;

/// <summary>A problem to point out in a reply, set apart from the rest of it.</summary>
/// <param name="Title">What's wrong, in a few words.</param>
/// <param name="Text">More about the problem, and what to do about it.</param>
/// <param name="Links">Pages that help, shown as buttons.</param>
public sealed record Warning(string Title, string Text, IReadOnlyList<MessageLink> Links);
