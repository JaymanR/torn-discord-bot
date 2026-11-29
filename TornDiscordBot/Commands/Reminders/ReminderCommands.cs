using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.Reminders;

namespace TornDiscordBot.Commands.Reminders;

/// <summary>Slash command for choosing which reminders to receive.</summary>
public class ReminderCommands(
    IRegisteredUserRepository users,
    IReminderRepository reminders) : ApplicationCommandModule<ApplicationCommandContext>
{
    /// <summary>
    /// Opens a form for choosing reminders, with the ones that are on already ticked. A user who isn't registered
    /// is privately told to register first.
    /// </summary>
    [SlashCommand("reminders", "Choose which reminders you get")]
    public async Task RemindersAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(new InteractionMessageProperties
            {
                Content = ReminderFormBuilder.NotRegisteredReply,
                Flags = MessageFlags.Ephemeral
            }));
            return;
        }

        var enabledReminderTypes = await reminders.GetEnabledTypesAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Modal(ReminderFormBuilder.CreateForm(enabledReminderTypes)));
    }
}
