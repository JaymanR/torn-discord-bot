namespace TornDiscordBot.Models.Reminders;

/// <summary>What a reminder sends to the user.</summary>
/// <param name="Text">The message content.</param>
/// <param name="Links">The links shown as buttons under the message.</param>
public sealed record ReminderMessage(string Text, IReadOnlyList<MessageLink> Links);
