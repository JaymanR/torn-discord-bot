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
    public void Create_AlwaysSaysSomething(TornKeyStatus? status)
    {
        var reply = KeyVerificationReplyBuilder.Create(new KeyVerificationResult(status));

        Assert.True(reply.Text is not null || reply.Warnings.Count > 0);
    }

    [Theory]
    [InlineData(true, "Your key works. Reminders will now resume.")]
    [InlineData(false, "Your key works.")]
    public void Create_MentionsReminders_OnlyWhenTheyAreResuming(bool resuming, string expected)
    {
        var verification = new KeyVerificationResult(TornKeyStatus.Valid, IsResumingReminders: resuming);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        Assert.Equal(expected, reply.Text);
        Assert.Empty(reply.Warnings);
    }

    [Fact]
    public void Create_WarnsWhenTheKeyCannotReadTheDailyReportStats()
    {
        var verification = new KeyVerificationResult(TornKeyStatus.Valid, IsMissingStatsAccess: true);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        Assert.Equal(DailyReportBuilder.MissingStatsAccessWarning, Assert.Single(reply.Warnings));
    }

    [Fact]
    public void Create_AddsTheBarsWarning_WhenAWorkingKeyCannotReadThem()
    {
        var verification = new KeyVerificationResult(TornKeyStatus.Valid, IsMissingBarsAccess: true);

        var reply = KeyVerificationReplyBuilder.Create(verification);

        Assert.Equal(ReminderFormBuilder.MissingBarsAccessWarning, Assert.Single(reply.Warnings));
    }

    [Fact]
    public void Create_WarnsWithLinksToUnpausingAndCreatingAKey_WhenTornRejectsTheKey()
    {
        var reply = KeyVerificationReplyBuilder.Create(new KeyVerificationResult(TornKeyStatus.Invalid));

        var warning = Assert.Single(reply.Warnings);
        Assert.Equal("Torn still rejects your key", warning.Title);
        Assert.Equal([TornUrls.ApiKeySettings, TornUrls.CreateKey], warning.Links.Select(link => link.Url));
    }

    [Fact]
    public void Create_WarnsWithALinkToCreatingAKey_WhenTheKeyHasTooLittleAccess()
    {
        var reply = KeyVerificationReplyBuilder.Create(
            new KeyVerificationResult(TornKeyStatus.AccessLevelTooLow));

        var warning = Assert.Single(reply.Warnings);
        Assert.Equal(TornUrls.CreateKey, Assert.Single(warning.Links).Url);
    }
}
