using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Builders;

/// <summary>Builds the reply to a user who asked for their API key to be checked.</summary>
public static class KeyVerificationReplyBuilder
{
    /// <summary>Creates a reply that only the user can see, saying what the check showed and what to do next.</summary>
    /// <param name="verificationResult">What the check showed.</param>
    public static InteractionMessageProperties Create(KeyVerificationResult verificationResult) => new()
    {
        Content = Describe(verificationResult),
        Flags = MessageFlags.Ephemeral | MessageFlags.SuppressEmbeds
    };

    /// <summary>Gets the words for what the check showed.</summary>
    private static string Describe(KeyVerificationResult verificationResult) => verificationResult.KeyStatus switch
    {
        null => "Link your Torn API key with `/register` first.",
        TornKeyStatus.Valid => DescribeWorkingKey(verificationResult),
        TornKeyStatus.Invalid =>
            $"Torn still rejects your key. [Unpause it]({TornUrls.ApiKeySettings}), or " +
            $"[create a new one]({TornUrls.CreateKey}) and run `/register`.",
        TornKeyStatus.AccessLevelTooLow =>
            "Your key doesn't have enough access. " +
            $"[Create a key for this bot]({TornUrls.CreateKey}), or use a Minimal Access key, then run `/register`.",
        _ => "I couldn't reach Torn to check your key. Please try again in a moment."
    };

    /// <summary>
    /// Gets the words for a key that works, mentioning reminders only if they're resuming, with a warning if the key
    /// can't read the bars they need.
    /// </summary>
    private static string DescribeWorkingKey(KeyVerificationResult verificationResult)
    {
        var works = verificationResult.IsResumingReminders
            ? "Your key works. Reminders will now resume."
            : "Your key works.";

        return verificationResult.IsMissingBarsAccess
            ? $"{works}\n\n{ReminderFormBuilder.MissingBarsAccessWarning}"
            : works;
    }
}
