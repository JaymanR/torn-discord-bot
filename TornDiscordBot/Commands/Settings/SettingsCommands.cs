using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;

namespace TornDiscordBot.Commands.Settings;

/// <summary>Slash command for seeing and changing settings.</summary>
public class SettingsCommands(IRegisteredUserRepository users) : ApplicationCommandModule<ApplicationCommandContext>
{
    /// <summary>
    /// Privately shows the user their settings, with buttons to change them. A user who isn't registered is told to
    /// register first.
    /// </summary>
    [SlashCommand("settings", "Change how your reminders behave")]
    public async Task SettingsAsync()
    {
        if (!await users.IsRegisteredAsync(Context.User.Id))
        {
            await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateNotRegisteredReply()));
            return;
        }

        var snooze = await users.GetSnoozeSettingsAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Message(SettingsPanelBuilder.CreateReply(snooze)));
    }
}
