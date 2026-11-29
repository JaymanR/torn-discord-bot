using NetCord;
using TornDiscordBot.Builders;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the reply to a key check.</summary>
public sealed class KeyVerificationReplyBuilderTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(TornKeyStatus.Valid)]
    [InlineData(TornKeyStatus.Invalid)]
    [InlineData(TornKeyStatus.AccessLevelTooLow)]
    [InlineData(TornKeyStatus.Unavailable)]
    public void Create_RepliesPrivately(TornKeyStatus? status)
    {
        var reply = KeyVerificationReplyBuilder.Create(new KeyVerificationResult(status));

        Assert.True(reply.Flags!.Value.HasFlag(MessageFlags.Ephemeral));
        Assert.NotEmpty(reply.Content!);
    }

    [Theory]
    [InlineData(true, "Your key works. Reminders will now resume.")]
    [InlineData(false, "Your key works.")]
    public void Create_MentionsReminders_OnlyWhenTheyAreResuming(bool resuming, string expected)
    {
        var verification = new KeyVerificationResult(TornKeyStatus.Valid, IsResumingReminders: resuming);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        Assert.Equal(expected, reply.Content);
    }

    [Fact]
    public void Create_AddsTheBarsWarning_WhenAWorkingKeyCannotReadThem()
    {
        var verification = new KeyVerificationResult(TornKeyStatus.Valid, IsMissingBarsAccess: true);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        Assert.EndsWith(ReminderFormBuilder.MissingBarsAccessWarning, reply.Content);
    }

    [Fact]
    public void Create_LinksToUnpausingAndCreatingAKey_WhenTornRejectsTheKey()
    {
        var reply = KeyVerificationReplyBuilder.Create(new KeyVerificationResult(TornKeyStatus.Invalid));

        Assert.Equal(
            $"Torn still rejects your key. [Unpause it]({TornUrls.ApiKeySettings}), or " +
            $"[create a new one]({TornUrls.CreateKey}) and run `/register`.",
            reply.Content);
    }
}
