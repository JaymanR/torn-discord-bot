using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Handles the button on the settings panel that changes the addiction threshold.</summary>
public class ChangeAddictionThresholdButtonHandler(IRegisteredUserRepository users)
    : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>
    /// Opens the threshold form, filled in with the user's threshold. A user who is no longer registered is privately
    /// told to register first.
    /// </summary>
    [ComponentInteraction(SettingsPanelBuilder.ChangeAddictionThresholdButtonId)]
    public async Task OpenThresholdFormAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var threshold = await users.GetAddictionThresholdAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Modal(AddictionThresholdFormBuilder.CreateForm(threshold)));
    }
}
