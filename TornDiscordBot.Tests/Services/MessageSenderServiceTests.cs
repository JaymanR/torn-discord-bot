using System.Net;
using System.Text;
using System.Text.Json;
using NetCord;
using NetCord.Rest;
using TornDiscordBot.Models;
using TornDiscordBot.Services;

namespace TornDiscordBot.Tests.Services;

/// <summary>Tests for <see cref="MessageSenderService"/> using a fake request handler, so Discord is never called.</summary>
public sealed class MessageSenderServiceTests
{
    private const ulong UserId = 42;

    /// <summary>What Discord returns for a message that was sent.</summary>
    private const string SentMessageJson = """
        {"id":"2000","channel_id":"1000","content":"Hello","type":0,"timestamp":"2026-01-01T00:00:00Z",
         "author":{"id":"1","username":"bot","discriminator":"0","avatar":null},
         "mentions":[],"mention_roles":[],"attachments":[],"embeds":[]}
        """;

    [Fact]
    public async Task SendAsync_SendsToTheChannel()
    {
        var discord = new FakeDiscord(HttpStatusCode.OK, SentMessageJson);

        await CreateSender(discord).SendMessageInChannelAsync(1000, "Hello");

        var (path, body) = Assert.Single(discord.Requests);
        Assert.EndsWith("/channels/1000/messages", path);
        Assert.Contains("Hello", body);
    }

    [Fact]
    public async Task TrySendDirectMessageAsync_SendsToTheUsersDirectMessageChannel()
    {
        var discord = new FakeDiscord(HttpStatusCode.OK, SentMessageJson);

        var sent = await CreateSender(discord).TrySendDirectMessageAsync(UserId, "Hello");

        Assert.True(sent);
        Assert.Collection(discord.Requests,
            request =>
            {
                Assert.EndsWith("/users/@me/channels", request.Path);
                Assert.Contains($"{UserId}", request.Body);
            },
            request =>
            {
                Assert.EndsWith("/channels/1000/messages", request.Path);
                Assert.Contains("Hello", request.Body);
            });
    }

    [Fact]
    public async Task TrySendDirectComponentsAsync_SendsTheComponentsToTheUser()
    {
        var discord = new FakeDiscord(HttpStatusCode.OK, SentMessageJson);

        var sent = await CreateSender(discord)
            .TrySendDirectComponentsAsync(UserId, [new TextDisplayProperties("Your report")]);

        Assert.True(sent);
        var body = discord.Requests[^1].Body;
        Assert.Contains("Your report", body);
        Assert.Contains($"\"flags\":{(int)MessageFlags.IsComponentsV2}", body);
    }

    [Fact]
    public async Task TrySendDirectMessageAsync_SendsLinksAsButtons()
    {
        var discord = new FakeDiscord(HttpStatusCode.OK, SentMessageJson);
        MessageLink[] links =
        [
            new("Crimes", "https://www.torn.com/page.php?sid=crimes#/"),
            new("Jail", "https://www.torn.com/jailview.php")
        ];

        await CreateSender(discord).TrySendDirectMessageAsync(UserId, "Hello", links);

        using var body = JsonDocument.Parse(discord.Requests[^1].Body);
        var row = Assert.Single(body.RootElement.GetProperty("components").EnumerateArray());
        var buttons = row.GetProperty("components").EnumerateArray().Select(button =>
            new MessageLink(button.GetProperty("label").GetString()!, button.GetProperty("url").GetString()!));
        Assert.Equal(links, buttons);
    }

    [Fact]
    public async Task TrySendDirectMessageAsync_SendsAnActionButtonBeforeTheLinks()
    {
        var discord = new FakeDiscord(HttpStatusCode.OK, SentMessageJson);
        MessageLink[] links = [new("API settings", "https://www.torn.com/preferences.php#tab=api")];

        await CreateSender(discord).TrySendDirectMessageAsync(
            UserId, "Hello", links, new MessageAction("Check my key", "check-key"));

        using var body = JsonDocument.Parse(discord.Requests[^1].Body);
        var row = Assert.Single(body.RootElement.GetProperty("components").EnumerateArray());
        var buttons = row.GetProperty("components").EnumerateArray().ToList();
        Assert.Equal(["Check my key", "API settings"], buttons.Select(b => b.GetProperty("label").GetString()));
        Assert.Equal("check-key", buttons[0].GetProperty("custom_id").GetString());
    }

    [Fact]
    public async Task TrySendDirectMessageAsync_SendsNoButtons_WithoutLinks()
    {
        var discord = new FakeDiscord(HttpStatusCode.OK, SentMessageJson);

        await CreateSender(discord).TrySendDirectMessageAsync(UserId, "Hello");

        Assert.DoesNotContain("\"url\"", discord.Requests[^1].Body);
    }

    [Theory]
    [InlineData(50007)]
    [InlineData(50278)]
    public async Task TrySendDirectMessageAsync_ReturnsFalse_WhenTheUserCannotBeMessaged(int errorCode)
    {
        var discord = new FakeDiscord(HttpStatusCode.Forbidden,
            $$"""{"code":{{errorCode}},"message":"Cannot send messages to this user"}""");

        var sent = await CreateSender(discord).TrySendDirectMessageAsync(UserId, "Hello");

        Assert.False(sent);
    }

    [Fact]
    public async Task TrySendDirectMessageAsync_Throws_OnOtherErrors()
    {
        var discord = new FakeDiscord(HttpStatusCode.Forbidden, """{"code":50013,"message":"Missing Permissions"}""");

        await Assert.ThrowsAsync<RestException>(() => CreateSender(discord).TrySendDirectMessageAsync(UserId, "Hello"));
    }

    private static MessageSenderService CreateSender(FakeDiscord discord) =>
        new(new RestClient(new RestClientConfiguration { RequestHandler = discord }));

    /// <summary>
    /// Opens a direct message channel with ID 1000, answers messages to it with the given response, and records
    /// every request.
    /// </summary>
    private sealed class FakeDiscord(HttpStatusCode messageStatus, string messageBody) : IRestRequestHandler
    {
        public List<(string Path, string Body)> Requests { get; } = [];

        public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            Requests.Add((path, await request.Content!.ReadAsStringAsync(ct)));

            var (status, body) = path.EndsWith("/users/@me/channels")
                ? (HttpStatusCode.OK, """{"id":"1000","type":1,"recipients":[]}""")
                : (messageStatus, messageBody);

            return new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
        }

        public void AddDefaultHeader(string name, IEnumerable<string> values)
        {
        }

        public void Dispose()
        {
        }
    }
}
