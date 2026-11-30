using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces.ApiKey;

namespace TornDiscordBot.Commands.ApiKey;

/// <summary>Handles the button on the rejected key warning that checks the user's key.</summary>
public class CheckKeyButtonHandler(IKeyVerificationService keyVerification)
    : ComponentInteractionModule<ButtonInteractionContext>
{
    /// <summary>Checks the saved key, as <c>/verify-key</c> does, and privately replies with the result.</summary>
    [ComponentInteraction(ReminderMessageBuilder.CheckKeyButtonId)]
    public async Task CheckTornApiKeyAsync()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));

        var verification = await keyVerification.VerifyAsync(Context.User.Id);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        await ModifyResponseAsync(message => ReplyBuilder.Fill(message, reply));
    }
}
