using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Commands;

/// <summary>Handles selections in the menu opened by <c>/reminders</c>.</summary>
public class ReminderMenuSelectionHandler(
    IRegisteredUserRepository users,
    IReminderRepository reminders,
    IMessageSenderService messages) : ComponentInteractionModule<StringMenuInteractionContext>
{
    /// <summary>
    /// Turns on the selected reminders, turns off the rest, and updates the message to confirm. If any are on, it
    /// also sends a direct message and adds a warning if that isn't possible.
    /// </summary>
    [ComponentInteraction(ReminderMenuBuilder.MenuId)]
    public async Task SelectAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.ModifyMessage(message =>
            {
                message.Content = ReminderMenuBuilder.NotRegisteredReply;
                message.Components = [];
            }));
            return;
        }

        var selectedReminderTypes = Context.SelectedValues.Select(Enum.Parse<ReminderType>).ToList();
        await reminders.SetEnabledTypesAsync(Context.User.Id, selectedReminderTypes);
        var summary = ReminderMenuBuilder.Summarize(selectedReminderTypes);

        await RespondAsync(InteractionCallback.ModifyMessage(message =>
        {
            message.Content = summary;
            message.Components = [ReminderMenuBuilder.CreateMenu(selectedReminderTypes)];
        }));

        if (selectedReminderTypes.Count == 0) return;

        if (!await messages.TrySendDirectMessageAsync(Context.User.Id, ReminderMenuBuilder.ConfirmationMessage))
        {
            await ModifyResponseAsync(message =>
                message.Content = $"{summary}\n\n{ReminderMenuBuilder.BlockedMessagesWarning}");
        }
    }
}
