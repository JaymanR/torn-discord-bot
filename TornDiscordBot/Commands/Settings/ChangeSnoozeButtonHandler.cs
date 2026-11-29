using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles the button on the settings panel that changes snooze.</summary>
public class ChangeSnoozeButtonHandler(IRegisteredUserRepository users)
    : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>
    /// Opens the snooze form, with the user's settings selected. A user who is no longer registered is privately told
    /// to register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.ChangeSnoozeButtonId)]
    public async Task OpenSnoozeFormAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Modal(SnoozeFormBuilder.CreateForm(snooze)));
    }
}
