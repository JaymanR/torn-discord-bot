using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using TornDiscordBot.Builders;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Interfaces.ApiKey;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Commands.ApiKey;

/// <summary>Slash commands for managing a user's Torn API key.</summary>
public class KeyCommands(IRegisteredUserRepository userRepository, IKeyVerificationService keyVerification)
    : ApplicationCommandModule<ApplicationCommandContext>
{
    public const string RegisterModalId = "register-key";
    public const string KeyInputId = "torn-api-key";

    /// <summary>Opens a private modal where the user enters their Torn API key.</summary>
    [SlashCommand("register", "Link your Torn API key so the bot can check your cooldowns, bars and company addiction")]
    public Task RegisterAsync()
    {
        var modal = new ModalProperties(RegisterModalId, "Link your Torn API key")
        {
            Components =
            [
                new TextDisplayProperties(
                    $"[Create a key for this bot]({TornUrls.CreateKey}), or paste a Limited Access key."),
                new LabelProperties(
                    "Torn API key",
                    new TextInputProperties(KeyInputId, TextInputStyle.Short)
                    {
                        MinLength = 16,
                        MaxLength = 16,
                        Required = true,
                        Placeholder = "16 characters"
                    })
            ]
        };

        return RespondAsync(InteractionCallback.Modal(modal));
    }

    /// <summary>Checks the user's stored key, resumes their reminders if it works, and privately replies.</summary>
    [SlashCommand("verify-key", "Check your saved Torn API key and resume your reminders")]
    public async Task VerifyKeyAsync()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));

        var verification = await keyVerification.VerifyAsync(Context.User.Id);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        await ModifyResponseAsync(message => ReplyBuilder.Fill(message, reply));
    }

    /// <summary>Deletes the user's stored Torn API key.</summary>
    [SlashCommand("forget", "Delete your stored Torn API key")]
    public async Task ForgetAsync()
    {
        var deleted = await userRepository.DeleteAsync(Context.User.Id);

        await RespondAsync(InteractionCallback.Message(new InteractionMessageProperties
        {
            Content = deleted
                ? "Your API key has been deleted. You can also revoke it in your Torn API settings."
                : "You don't have a key stored.",
            Flags = MessageFlags.Ephemeral
        }));
    }
}
