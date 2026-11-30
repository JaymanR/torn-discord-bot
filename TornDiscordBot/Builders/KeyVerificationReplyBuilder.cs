using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Builders;

/// <summary>Builds the reply to a user who asked for their API key to be checked.</summary>
public static class KeyVerificationReplyBuilder
{
    private static readonly Warning RejectedKeyWarning = new(
        "Torn still rejects your key",
        "Unpause it, or create a new one and run `/register`.",
        [
            new MessageLink("Unpause it", TornUrls.ApiKeySettings),
            new MessageLink("Create a new key", TornUrls.CreateKey)
        ]);

    private static readonly Warning LowAccessWarning = new(
        "Your key doesn't have enough access",
        "Create a key for this bot, or use a Limited Access key, then run `/register`.",
        [new MessageLink("Create a key for this bot", TornUrls.CreateKey)]);

    /// <summary>Creates a reply saying what the check showed and what to do next.</summary>
    /// <param name="verificationResult">What the check showed.</param>
    public static Reply Create(KeyVerificationResult verificationResult) => verificationResult.KeyStatus switch
    {
        null => new Reply("Link your Torn API key with `/register` first.", []),
        TornKeyStatus.Valid => CreateForWorkingKey(verificationResult),
        TornKeyStatus.Invalid => new Reply(Text: null, [RejectedKeyWarning]),
        TornKeyStatus.AccessLevelTooLow => new Reply(Text: null, [LowAccessWarning]),
        _ => new Reply("I couldn't reach Torn to check your key. Please try again in a moment.", [])
    };

    /// <summary>
    /// Creates the reply for a key that works, mentioning reminders only if they're resuming, with a warning for
    /// anything they need that the key can't read.
    /// </summary>
    private static Reply CreateForWorkingKey(KeyVerificationResult verificationResult)
    {
        var works = verificationResult.IsResumingReminders
            ? "Your key works. Reminders will now resume."
            : "Your key works.";

        List<Warning> warnings = [];

        if (verificationResult.IsMissingBarsAccess)
            warnings.Add(ReminderFormBuilder.MissingBarsAccessWarning);

        if (verificationResult.IsMissingCompanyAccess)
            warnings.Add(ReminderFormBuilder.MissingCompanyAccessWarning);

        if (verificationResult.IsMissingStatsAccess)
            warnings.Add(DailyReportBuilder.MissingStatsAccessWarning);

        return new Reply(works, warnings);
    }
}
