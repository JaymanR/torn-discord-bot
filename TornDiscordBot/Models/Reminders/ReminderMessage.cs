namespace TornDiscordBot.Models.Reminders;

/// <summary>What a reminder sends to the user.</summary>
/// <param name="Text">The message content.</param>
/// <param name="Links">The links shown as buttons under the message.</param>
/// <param name="Action">A button under the message that the bot responds to, if it has one.</param>
public sealed record ReminderMessage(string Text, IReadOnlyList<MessageLink> Links, MessageAction? Action = null);
