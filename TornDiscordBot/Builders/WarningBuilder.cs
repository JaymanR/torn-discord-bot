using TornDiscordBot.Models;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Builders;

/// <summary>Builds the warnings that the bot's replies point out.</summary>
public static class WarningBuilder
{
    /// <summary>What to do about a key that can't read something the bot needs.</summary>
    private const string UseAnotherKey =
        "Create a key for this bot, or use a Limited Access key, then run `/register`";

    // The buttons come first, as the warnings below are built from them in the order written.
    private static readonly MessageLink CreateKeyForBot = new("Create a key for this bot", TornUrls.CreateKey);
    private static readonly MessageLink CreateNewKey = new("Create a new key", TornUrls.CreateKey);

    /// <summary>For reminders that can't be delivered.</summary>
    public static readonly Warning ReminderMessagesBlocked = CreateBlockedMessages("a reminder is due");

    /// <summary>For a daily report that can't be delivered.</summary>
    public static readonly Warning DailyReportMessagesBlocked = CreateBlockedMessages("a report is waiting");

    /// <summary>For reminders that a rejected key stops.</summary>
    public static readonly Warning RemindersKeyRejected = CreateKeyRejected("Your reminders won't arrive");

    /// <summary>For a daily report that a rejected key stops.</summary>
    public static readonly Warning DailyReportKeyRejected = CreateKeyRejected("Your daily report won't arrive");

    /// <summary>For a key that Torn still rejects when the user asks for it to be checked.</summary>
    public static readonly Warning KeyStillRejected = new(
        "Torn still rejects your key",
        "Unpause it, or create a new one and run `/register`.",
        [new MessageLink("Unpause it", TornUrls.ApiKeySettings), CreateNewKey]);

    /// <summary>For a key that can't be used at all.</summary>
    public static readonly Warning KeyAccessTooLow = new(
        "Your key doesn't have enough access",
        $"{UseAnotherKey}.",
        [CreateKeyForBot]);

    /// <summary>For energy or nerve reminders with a key that can't read the bars.</summary>
    public static readonly Warning MissingBarsAccess = new(
        "Your API key can't read your energy or nerve bars",
        "Create a Limited Access key, then run `/register` again.",
        []);

    /// <summary>For the addiction alert with a key that can't read company addiction.</summary>
    public static readonly Warning MissingCompanyAccess =
        CreateMissingAccess("Your API key can't read your company addiction");

    /// <summary>For the daily report with a key that can't read some or all of its stats.</summary>
    public static readonly Warning MissingStatsAccess =
        CreateMissingAccess("Your API key can't read all your stats");

    /// <summary>
    /// Gets the warnings for what a working key can't read. A single thing gets its own warning, while several share
    /// one that lists them, so that the same advice isn't repeated.
    /// </summary>
    /// <param name="isMissingBars">Whether energy and nerve bars can't be read.</param>
    /// <param name="isMissingCompanyAddiction">Whether company addiction can't be read.</param>
    /// <param name="isMissingStats">Whether some or all of the daily report's stats can't be read.</param>
    public static IReadOnlyList<Warning> ForMissingAccess(
        bool isMissingBars, bool isMissingCompanyAddiction, bool isMissingStats)
    {
        (bool IsMissing, Warning Alone, string Name)[] needs =
        [
            (isMissingBars, MissingBarsAccess, "Energy and nerve bars"),
            (isMissingCompanyAddiction, MissingCompanyAccess, "Company addiction"),
            (isMissingStats, MissingStatsAccess, "Daily report stats")
        ];

        var missing = needs.Where(need => need.IsMissing).ToList();
        if (missing.Count < 2) return [.. missing.Select(need => need.Alone)];

        var list = string.Join("\n", missing.Select(need => $"- {need.Name}"));

        return [CreateMissingAccess("Your API key can't read everything it needs", $"{list}\n\n")];
    }

    /// <summary>Creates the warning that direct messages are blocked.</summary>
    /// <param name="whenRetried">When the bot goes on trying, to finish the sentence.</param>
    private static Warning CreateBlockedMessages(string whenRetried) => new(
        "I couldn't send you a direct message",
        "In this server's privacy settings, allow direct messages from server members. I'll keep trying once an " +
        $"hour when {whenRetried}.",
        []);

    /// <summary>Creates the warning that Torn rejects the key.</summary>
    /// <param name="title">What the rejected key stops.</param>
    private static Warning CreateKeyRejected(string title) => new(
        title,
        "Torn rejected your API key. If you paused it, unpause it and run `/verify-key`. If you deleted it, create " +
        "a new one and run `/register`.",
        [CreateNewKey]);

    /// <summary>Creates the warning that the key works but can't read something that's turned on.</summary>
    /// <param name="title">What the key can't read.</param>
    /// <param name="details">Words to put before what to do about it.</param>
    private static Warning CreateMissingAccess(string title, string details = "") => new(
        title,
        $"{details}{UseAnotherKey} again.",
        [CreateKeyForBot]);
}
