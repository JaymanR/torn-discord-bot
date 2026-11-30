using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using TornDiscordBot.Clients;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Tests.Clients;

/// <summary>Tests for <see cref="TornClient"/> using a fake HTTP handler, so Torn is never called.</summary>
public class TornClientTests
{
    private const string Key = "AbCdEfGh12345678";
    private const string CooldownsJson = """{"cooldowns":{"drug":0,"medical":0,"booster":0}}""";

    [Fact]
    public async Task ValidateKeyAsync_SendsKeyInHeaderOnly()
    {
        var handler = new FakeHandler(CooldownsJson);

        await CreateClient(handler).ValidateKeyAsync(Key);

        var request = Assert.IsType<HttpRequestMessage>(handler.Request);
        Assert.Equal("https://api.torn.com/v2/user/cooldowns", request.RequestUri?.ToString());
        Assert.Equal("ApiKey", request.Headers.Authorization?.Scheme);
        Assert.Equal(Key, request.Headers.Authorization?.Parameter);
    }

    [Theory]
    [InlineData(CooldownsJson, TornKeyStatus.Valid)]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"error":{"code":18,"error":"Key paused"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"error":{"code":16,"error":"Access level too low"}}""", TornKeyStatus.AccessLevelTooLow)]
    [InlineData("""{"error":{"code":10,"error":"Federal jail"}}""", TornKeyStatus.Valid)]
    [InlineData("""{"error":{"code":5,"error":"Too many requests"}}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"unexpected":true}""", TornKeyStatus.Unavailable)]
    [InlineData("<html>Bad gateway</html>", TornKeyStatus.Unavailable)]
    public async Task ValidateKeyAsync_MapsResponse(string body, TornKeyStatus expected)
    {
        var result = await CreateClient(new FakeHandler(body)).ValidateKeyAsync(Key);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task ValidateKeyAsync_ReturnsUnavailable_WhenRequestFails()
    {
        var handler = new FakeHandler(new HttpRequestException("offline"));

        var result = await CreateClient(handler).ValidateKeyAsync(Key);

        Assert.Equal(TornKeyStatus.Unavailable, result);
    }

    [Fact]
    public async Task GetCooldownsAsync_ReadsDrugAndBoosterCooldownsInSeconds()
    {
        var handler = new FakeHandler("""{"cooldowns":{"drug":3600,"medical":5,"booster":10}}""");

        var result = await CreateClient(handler).GetCooldownsAsync(Key);

        Assert.Equal(TornKeyStatus.Valid, result.TornKeyStatus);
        Assert.Equal(new Cooldowns(Drug: TimeSpan.FromHours(1), Booster: TimeSpan.FromSeconds(10)), result.Cooldowns);
    }

    [Theory]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""")]
    [InlineData("""{"error":{"code":10,"error":"Federal jail"}}""")]
    [InlineData("""{"cooldowns":{}}""")]
    [InlineData("""{"cooldowns":{"drug":0}}""")]
    [InlineData("""{"cooldowns":{"booster":0}}""")]
    public async Task GetCooldownsAsync_ReturnsNoCooldowns_WhenTornDoesNotSendThem(string body)
    {
        var result = await CreateClient(new FakeHandler(body)).GetCooldownsAsync(Key);

        Assert.Null(result.Cooldowns);
    }

    [Fact]
    public async Task GetBarsAsync_ReadsCurrentEnergyAndSecondsUntilFull()
    {
        var handler = new FakeHandler("""
            {"bars":{"energy":{"current":100,"maximum":150,"increment":5,"interval":600,"tick_time":320,"full_time":5720},
                     "nerve":{"current":110,"maximum":120,"increment":1,"interval":300,"tick_time":20,"full_time":2720}}}
            """);

        var result = await CreateClient(handler).GetBarsAsync(Key);

        Assert.Equal("https://api.torn.com/v2/user/bars", handler.Request?.RequestUri?.ToString());
        Assert.Equal(Key, handler.Request?.Headers.Authorization?.Parameter);
        Assert.Equal(TornKeyStatus.Valid, result.TornKeyStatus);
        var expected = new Bars(
            CurrentEnergy: 100,
            EnergyFullIn: TimeSpan.FromSeconds(5720),
            NerveFullIn: TimeSpan.FromSeconds(2720));
        Assert.Equal(expected, result.Bars);
    }

    [Theory]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"error":{"code":16,"error":"Access level too low"}}""", TornKeyStatus.AccessLevelTooLow)]
    [InlineData("""{"error":{"code":10,"error":"Federal jail"}}""", TornKeyStatus.Valid)]
    [InlineData("""{"bars":{}}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"bars":{"energy":{"current":100}}}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"bars":{"energy":{"full_time":0}}}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"bars":{"energy":{"current":100,"full_time":0}}}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"bars":{"energy":{"current":100,"full_time":0},"nerve":{}}}""", TornKeyStatus.Unavailable)]
    public async Task GetBarsAsync_ReturnsNoBars_WhenTornDoesNotSendThem(string body, TornKeyStatus expected)
    {
        var result = await CreateClient(new FakeHandler(body)).GetBarsAsync(Key);

        Assert.Equal(expected, result.TornKeyStatus);
        Assert.Null(result.Bars);
    }

    [Fact]
    public async Task GetPersonalStatsAsync_ReadsOnlyTheStatsTheReportUses()
    {
        var handler = new FakeHandler("""
            {"personalstats":{"networth":{"total":5000000000,"loans":-250,"unknown":1},
                              "drugs":{"xanax":12},"crimes":{"offenses":{"total":40},"version":"new crimes"},
                              "finishing_hits":{"pistols":3}}}
            """);

        var result = await CreateClient(handler).GetPersonalStatsAsync(Key);

        Assert.Equal("https://api.torn.com/v2/user/personalstats?cat=all", handler.Request?.RequestUri?.ToString());
        Assert.Equal(Key, handler.Request?.Headers.Authorization?.Parameter);
        Assert.Equal(TornKeyStatus.Valid, result.TornKeyStatus);
        Assert.Equal(
            new Dictionary<string, long>
            {
                [PersonalStats.Networth] = 5_000_000_000,
                ["networth.loans"] = -250,
                [PersonalStats.Xanax] = 12,
                [PersonalStats.Offenses] = 40
            },
            result.Stats);
    }

    [Theory]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"error":{"code":16,"error":"Access level too low"}}""", TornKeyStatus.AccessLevelTooLow)]
    [InlineData("""{"error":{"code":10,"error":"Federal jail"}}""", TornKeyStatus.Valid)]
    [InlineData("""{"personalstats":{}}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"personalstats":[]}""", TornKeyStatus.Unavailable)]
    [InlineData("""{"personalstats":{"drugs":{"xanax":"many"}}}""", TornKeyStatus.Unavailable)]
    public async Task GetPersonalStatsAsync_ReturnsNoStats_WhenTornDoesNotSendThem(string body, TornKeyStatus expected)
    {
        var result = await CreateClient(new FakeHandler(body)).GetPersonalStatsAsync(Key);

        Assert.Equal(expected, result.TornKeyStatus);
        Assert.Null(result.Stats);
    }

    private static readonly DateTimeOffset PastDate = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetPersonalStatsAtAsync_AsksForTenStatsAtATimeByTornsNames()
    {
        var handler = new FakeHandler(
            """
            {"personalstats":[{"name":"networth","value":5000000000,"timestamp":1735603200},
                              {"name":"xantaken","value":12,"timestamp":1735689600},
                              {"name":"unasked","value":1,"timestamp":1999999999}]}
            """,
            """{"personalstats":[{"name":"overdosed","value":2,"timestamp":1735516800}]}""");
        string[] stats =
        [
            PersonalStats.Networth, PersonalStats.Xanax, PersonalStats.BattleStats, PersonalStats.Offenses,
            PersonalStats.AttacksWon, PersonalStats.AttacksLost, PersonalStats.AttackAssists,
            PersonalStats.DefendsWon, PersonalStats.DefendsLost, PersonalStats.EnergyRefills,
            PersonalStats.NerveRefills, PersonalStats.Overdoses
        ];

        var result = await CreateClient(handler).GetPersonalStatsAtDateAsync(Key, PastDate, stats);

        const string address = "https://api.torn.com/v2/user/personalstats?stat=";
        Assert.Equal(
            [
                address + "networth,xantaken,totalstats,criminaloffenses,attackswon,attackslost,attacksassisted," +
                "defendswon,defendslost,refills&timestamp=1735689600",
                address + "nerverefills,overdosed&timestamp=1735689600"
            ],
            handler.Requests.Select(request => request.RequestUri?.ToString()));
        Assert.All(handler.Requests, request => Assert.Equal(Key, request.Headers.Authorization?.Parameter));
        Assert.Equal(TornKeyStatus.Valid, result.TornKeyStatus);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1735689600), result.Snapshot?.TakenAt);
        Assert.Equal(
            new Dictionary<string, long>
            {
                [PersonalStats.Networth] = 5_000_000_000,
                [PersonalStats.Xanax] = 12,
                [PersonalStats.Overdoses] = 2
            },
            result.Snapshot?.Stats);
    }

    [Theory]
    [InlineData("""{"personalstats":[]}""")]
    [InlineData("""{"personalstats":[{"name":"xantaken"},{"value":1,"timestamp":1},7]}""")]
    public async Task GetPersonalStatsAtAsync_ReturnsNoStats_WhenTornHasNoneFromThen(string body)
    {
        var result = await CreateClient(new FakeHandler(body))
            .GetPersonalStatsAtDateAsync(Key, PastDate, [PersonalStats.Xanax]);

        Assert.Equal(new PersonalStatsHistoryResult(TornKeyStatus.Valid), result);
    }

    [Theory]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"error":{"code":16,"error":"Access level too low"}}""", TornKeyStatus.AccessLevelTooLow)]
    [InlineData("""{"personalstats":{"drugs":{"xanax":1}}}""", TornKeyStatus.Unavailable)]
    public async Task GetPersonalStatsAtAsync_StopsWithoutStats_WhenARequestFails(
        string body, TornKeyStatus expected)
    {
        var handler = new FakeHandler(body);

        var result = await CreateClient(handler).GetPersonalStatsAtDateAsync(
            Key, PastDate, [.. PersonalStats.HistoryNames.Keys]);

        Assert.Equal(new PersonalStatsHistoryResult(expected), result);
        Assert.Single(handler.Requests);
    }

    private const string InCompanyJson = """{"info":{"user":{"id":7,"faction_id":null,"company_id":99}}}""";

    [Fact]
    public async Task GetCompanyAddictionAsync_FindsThePlayerAmongTheEmployees()
    {
        var handler = new FakeHandler(InCompanyJson, """
            {"employees":[{"id":6,"effectiveness":{"addiction":-30,"total":50}},
                          {"id":7,"effectiveness":{"addiction":-12,"total":90}}]}
            """);

        var result = await CreateClient(handler).GetCompanyAddictionAsync(Key);

        Assert.Equal(new CompanyAddictionResult(TornKeyStatus.Valid, Points: 12), result);
        Assert.Equal(
            ["https://api.torn.com/v2/key/info", "https://api.torn.com/v2/company/employees"],
            handler.Requests.Select(request => request.RequestUri?.ToString()));
        Assert.All(handler.Requests, request => Assert.Equal(Key, request.Headers.Authorization?.Parameter));
    }

    [Theory]
    [InlineData("""{"employees":[{"id":7,"effectiveness":{"addiction":12}}]}""", 12)]
    [InlineData("""{"employees":[{"id":7,"effectiveness":{"total":90}}]}""", 0)]
    [InlineData("""{"employees":[{"id":6,"effectiveness":{"addiction":-30}}]}""", 0)]
    [InlineData("""{"employees":[]}""", 0)]
    public async Task GetCompanyAddictionAsync_ReadsThePoints(string employees, int expected)
    {
        var result = await CreateClient(new FakeHandler(InCompanyJson, employees)).GetCompanyAddictionAsync(Key);

        Assert.Equal(new CompanyAddictionResult(TornKeyStatus.Valid, expected), result);
    }

    [Fact]
    public async Task GetCompanyAddictionAsync_IsZeroWithoutACompany_AndDoesNotAskForEmployees()
    {
        var handler = new FakeHandler("""{"info":{"user":{"id":7,"faction_id":null,"company_id":null}}}""");

        var result = await CreateClient(handler).GetCompanyAddictionAsync(Key);

        Assert.Equal(new CompanyAddictionResult(TornKeyStatus.Valid, Points: 0), result);
        Assert.Single(handler.Requests);
    }

    [Theory]
    [InlineData("""{"employees":[{"id":7,"name":"Player"}]}""", TornKeyStatus.AccessLevelTooLow)]
    [InlineData("""{"error":{"code":16,"error":"Access level too low"}}""", TornKeyStatus.AccessLevelTooLow)]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"employees":{}}""", TornKeyStatus.Unavailable)]
    public async Task GetCompanyAddictionAsync_ReturnsNoPoints_WhenTheEmployeesDoNotShowThem(
        string employees, TornKeyStatus expected)
    {
        var result = await CreateClient(new FakeHandler(InCompanyJson, employees)).GetCompanyAddictionAsync(Key);

        Assert.Equal(new CompanyAddictionResult(expected), result);
    }

    [Theory]
    [InlineData("""{"error":{"code":2,"error":"Incorrect key"}}""", TornKeyStatus.Invalid)]
    [InlineData("""{"info":{}}""", TornKeyStatus.Unavailable)]
    public async Task GetCompanyAddictionAsync_ReturnsNoPoints_WhenTheOwnerCannotBeRead(
        string info, TornKeyStatus expected)
    {
        var result = await CreateClient(new FakeHandler(info)).GetCompanyAddictionAsync(Key);

        Assert.Equal(new CompanyAddictionResult(expected), result);
    }

    private static TornClient CreateClient(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.torn.com/v2/") },
            NullLogger<TornClient>.Instance);

    /// <summary>Returns a canned response, or throws, and records the request.</summary>
    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Queue<string> _bodies = new();
        private readonly Exception? _exception;

        /// <summary>Answers the requests with the given bodies, in order.</summary>
        public FakeHandler(params string[] bodies) => _bodies = new Queue<string>(bodies);

        public FakeHandler(Exception exception) => _exception = exception;

        public List<HttpRequestMessage> Requests { get; } = [];

        public HttpRequestMessage? Request => Requests.LastOrDefault();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);

            return _exception is not null
                ? Task.FromException<HttpResponseMessage>(_exception)
                : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_bodies.Dequeue())
                });
        }
    }
}
