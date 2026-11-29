using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Commands;

/// <summary>Handles selections in the menu opened by <c>/reminders</c>.</summary>
public class ReminderMenuSelectionHandler(
    IRegisteredUserRepository users,
    IReminderRepository reminders,
    ITornClient torn,
    IMessageSenderService messages) : ComponentInteractionModule<StringMenuInteractionContext>
{
    /// <summary>
    /// Turns on the selected reminders, turns off the rest, and updates the message to confirm. If any are on, it
    /// also sends a direct message, and adds a warning about anything that would stop a reminder arriving.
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

        List<string> warnings = [];

        if (!await messages.TrySendDirectMessageAsync(Context.User.Id, ReminderMenuBuilder.ConfirmationMessage))
            warnings.Add(ReminderMenuBuilder.BlockedMessagesWarning);

        var needsBars = selectedReminderTypes.Any(type => type is ReminderType.EnergyFull or ReminderType.NerveFull);

        if (needsBars && await IsMissingBarsAccessAsync())
            warnings.Add(ReminderMenuBuilder.MissingBarsAccessWarning);

        if (warnings.Count > 0)
            await ModifyResponseAsync(message => message.Content = string.Join("\n\n", [summary, ..warnings]));
    }

    /// <summary>Checks whether Torn refuses to show the user's bars because of their API key's access.</summary>
    private async Task<bool> IsMissingBarsAccessAsync()
    {
        var apiKey = await users.GetTornApiKeyAsync(Context.User.Id);

        return apiKey is not null &&
               (await torn.GetBarsAsync(apiKey)).KeyStatus == KeyValidationResult.AccessLevelTooLow;
    }
}
