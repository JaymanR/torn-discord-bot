using TornDiscordBot.Builders;
using TornDiscordBot.Entities;
using TornDiscordBot.Models;

namespace TornDiscordBot.Tests.Builders;

/// <summary>Tests for the message each kind of reminder sends.</summary>
public sealed class ReminderMessageBuilderTests
{
    [Fact]
    public void Create_HasAMessageWithButtonsForEveryReminderType()
    {
        Assert.All(Enum.GetValues<ReminderType>(), type =>
        {
            var message = ReminderMessageBuilder.Create(type);

            Assert.NotEmpty(message.Text);
            Assert.InRange(message.Links.Count, 1, 5); // Discord allows five buttons in a row
        });
    }

    [Theory]
    [InlineData(ReminderType.DrugCooldown, "Items - Drugs", "https://www.torn.com/item.php#drugs-items")]
    [InlineData(ReminderType.BoosterCooldown, "Items", "https://www.torn.com/item.php")]
    public void Create_LinksCooldownRemindersToItems(ReminderType type, string label, string url)
    {
        var message = ReminderMessageBuilder.Create(type);

        Assert.Equal([new MessageLink(label, url)], message.Links);
    }

    [Fact]
    public void Create_LinksEnergyToTheGym()
    {
        var message = ReminderMessageBuilder.Create(ReminderType.EnergyFull);

        Assert.Equal([new MessageLink("Gym", "https://www.torn.com/gym.php")], message.Links);
    }

    [Fact]
    public void Create_LinksNerveToCrimesAndJail()
    {
        var message = ReminderMessageBuilder.Create(ReminderType.NerveFull);

        MessageLink[] expected =
        [
            new("Crimes", "https://www.torn.com/page.php?sid=crimes#/"),
            new("Jail", "https://www.torn.com/jailview.php")
        ];
        Assert.Equal(expected, message.Links);
    }
}
