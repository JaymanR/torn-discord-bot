using TornDiscordBot.Models;
using TornDiscordBot.Models.ApiKey;

namespace TornDiscordBot.Builders;

/// <summary>Builds the reply to a user who asked for their API key to be checked.</summary>
public static class KeyVerificationReplyBuilder
{
    /// <summary>Creates a reply saying what the check showed and what to do next.</summary>
    /// <param name="verificationResult">What the check showed.</param>
    public static Reply Create(KeyVerificationResult verificationResult) => verificationResult.KeyStatus switch
    {
        null => new Reply("Link your Torn API key with `/register` first.", []),
        TornKeyStatus.Valid => CreateForWorkingKey(verificationResult),
        TornKeyStatus.Invalid => new Reply(Text: null, [WarningBuilder.KeyStillRejected]),
        TornKeyStatus.AccessLevelTooLow => new Reply(Text: null, [WarningBuilder.KeyAccessTooLow]),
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

        var warnings = WarningBuilder.ForMissingAccess(
            verificationResult.IsMissingBarsAccess,
            verificationResult.IsMissingCompanyAccess,
            verificationResult.IsMissingStatsAccess);

        return new Reply(works, warnings);
    }
}
