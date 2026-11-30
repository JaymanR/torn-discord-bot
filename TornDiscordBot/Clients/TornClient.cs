using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models.ApiKey;
using TornDiscordBot.Models.DailyReports;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Clients;

/// <summary>An <see cref="ITornClient"/> for Torn API v2.</summary>
public sealed class TornClient(HttpClient http, ILogger<TornClient> logger) : ITornClient
{
    /// <summary>The most stats Torn answers for in one request about the past.</summary>
    private const int HistoryStatsPerRequest = 10;

    /// <inheritdoc />
    public async Task<TornKeyStatus> ValidateKeyAsync(string apiKey) =>
        (await GetCooldownsAsync(apiKey)).TornKeyStatus;

    /// <inheritdoc />
    public async Task<CooldownsResult> GetCooldownsAsync(string apiKey)
    {
        var (keyStatus, cooldowns) = await GetUserDataAsync(apiKey, "cooldowns", ReadCooldowns);
        return new CooldownsResult(keyStatus, cooldowns);
    }

    /// <inheritdoc />
    public async Task<BarsResult> GetBarsAsync(string apiKey)
    {
        var (keyStatus, bars) = await GetUserDataAsync(apiKey, "bars", ReadBars);
        return new BarsResult(keyStatus, bars);
    }

    /// <inheritdoc />
    public async Task<CompanyAddictionResult> GetCompanyAddictionAsync(string apiKey)
    {
        var (infoStatus, info) = await GetDataAsync(apiKey, "key/info", "info", ReadKeyOwner);
        if (info is null) return new CompanyAddictionResult(infoStatus);
        if (info.CompanyId is null) return new CompanyAddictionResult(infoStatus, Points: 0);

        var (keyStatus, employee) = await GetDataAsync(apiKey, "company/employees", "employees",
            employees => ReadEmployee(employees, info.UserId));
        if (employee is null) return new CompanyAddictionResult(keyStatus);

        return employee is { IsListed: true, Addiction: null }
            ? new CompanyAddictionResult(TornKeyStatus.AccessLevelTooLow)
            : new CompanyAddictionResult(keyStatus, Points: employee.Addiction ?? 0);
    }

    /// <inheritdoc />
    public async Task<PersonalStatsResult> GetPersonalStatsAsync(string apiKey)
    {
        var (keyStatus, stats) = await GetDataAsync(
            apiKey, "user/personalstats?cat=all", "personalstats", ReadPersonalStats);
        return new PersonalStatsResult(keyStatus, stats);
    }

    /// <inheritdoc />
    public async Task<PersonalStatsHistoryResult> GetPersonalStatsAtDateAsync(
        string apiKey, DateTimeOffset date, IReadOnlyCollection<string> stats)
    {
        var values = new Dictionary<string, long>();
        var lastUpdated = 0L;

        foreach (var batch in stats.Chunk(HistoryStatsPerRequest))
        {
            var paths = batch.ToDictionary(path => PersonalStats.HistoryNames[path]);
            var (keyStatus, read) = await GetDataAsync(apiKey,
                $"user/personalstats?stat={string.Join(",", paths.Keys)}&timestamp={date.ToUnixTimeSeconds()}",
                "personalstats", ReadHistory);
            if (read is null) return new PersonalStatsHistoryResult(keyStatus);

            foreach (var stat in read)
            {
                if (!paths.TryGetValue(stat.Name, out var path)) continue;

                values[path] = stat.Value;
                lastUpdated = Math.Max(lastUpdated, stat.Timestamp);
            }
        }

        return new PersonalStatsHistoryResult(TornKeyStatus.Valid, values.Count > 0
            ? new StatsSnapshot(DateTimeOffset.FromUnixTimeSeconds(lastUpdated), values)
            : null);
    }

    /// <summary>Requests one kind of data about the key's owner.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <param name="selection">The name of the data, used in the address and as the response's property.</param>
    /// <param name="read">Reads the data, returning <see langword="null"/> if any of it is missing.</param>
    /// <returns>The data if Torn returned it, with the status of the key.</returns>
    /// <remarks>The key is sent in the <c>Authorization</c> header and is never logged.</remarks>
    private Task<(TornKeyStatus KeyStatus, T? Data)> GetUserDataAsync<T>(
        string apiKey, string selection, Func<JsonElement, T?> read) where T : class =>
        GetDataAsync(apiKey, $"user/{selection}", selection, read);

    /// <summary>Requests data from Torn with the user's key.</summary>
    /// <param name="apiKey">The user's Torn API key.</param>
    /// <param name="path">The address of the data, after the API's base address.</param>
    /// <param name="property">The name of the response's property that holds the data.</param>
    /// <param name="read">Reads the data, returning <see langword="null"/> if any of it is missing.</param>
    /// <returns>The data if Torn returned it, with the status of the key.</returns>
    /// <remarks>The key is sent in the <c>Authorization</c> header and is never logged.</remarks>
    private async Task<(TornKeyStatus KeyStatus, T? Data)> GetDataAsync<T>(
        string apiKey, string path, string property, Func<JsonElement, T?> read) where T : class
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", apiKey);

            using var response = await http.SendAsync(request);
            await using var body = await response.Content.ReadAsStreamAsync();
            using var json = await JsonDocument.ParseAsync(body);
            var root = json.RootElement;

            if (!root.TryGetProperty("error", out var error) || !error.TryGetProperty("code", out var codeElement))
                return root.TryGetProperty(property, out var element) && read(element) is { } data
                    ? (TornKeyStatus.Valid, data)
                    : (TornKeyStatus.Unavailable, null);
            var code = (TornApiErrorCode)codeElement.GetInt32();
            switch (code)
            {
                case TornApiErrorCode.IncorrectKey:
                case TornApiErrorCode.ApiKeyPaused:
                    return (TornKeyStatus.Invalid, null);
                case TornApiErrorCode.AccessLevelTooLow:
                    return (TornKeyStatus.AccessLevelTooLow, null);
                case TornApiErrorCode.KeyOwnerInFederalJail:
                    return (TornKeyStatus.Valid, null);
                default:
                    logger.LogWarning("Torn API returned error code {Code} while reading {Path}",
                        (int)code, path);
                    return (TornKeyStatus.Unavailable, null);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning("Could not read {Path} from Torn: {ExceptionType}", path, ex.GetType().Name);
            return (TornKeyStatus.Unavailable, null);
        }
    }

    /// <summary>Reads who the key belongs to, or returns <see langword="null"/> if that is missing.</summary>
    private static KeyOwner? ReadKeyOwner(JsonElement info) =>
        info.TryGetProperty("user", out var user) &&
        user.TryGetProperty("id", out var id) &&
        user.TryGetProperty("company_id", out var companyId)
            ? new KeyOwner(
                UserId: id.GetInt64(),
                CompanyId: companyId.ValueKind == JsonValueKind.Null ? null : companyId.GetInt64())
            : null;

    /// <summary>
    /// Finds one player among a company's employees and reads their addiction. Nothing about anyone else is read
    /// beyond their ID.
    /// </summary>
    /// <returns><see langword="null"/> if the response isn't a list of employees.</returns>
    private static Employee? ReadEmployee(JsonElement employees, long userId)
    {
        if (employees.ValueKind != JsonValueKind.Array) return null;

        foreach (var employee in employees.EnumerateArray())
        {
            if (!employee.TryGetProperty("id", out var id) || id.GetInt64() != userId) continue;

            // A key without enough access gets the list without anyone's effectiveness.
            if (!employee.TryGetProperty("effectiveness", out var effectiveness))
                return new Employee(IsListed: true);

            // Torn counts addiction against effectiveness, so only its size matters here.
            var points = effectiveness.TryGetProperty("addiction", out var addiction)
                ? Math.Abs(addiction.GetInt32())
                : 0;

            return new Employee(IsListed: true, points);
        }

        return new Employee(IsListed: false);
    }

    /// <summary>Reads the cooldowns, or returns <see langword="null"/> if any are missing.</summary>
    private static Cooldowns? ReadCooldowns(JsonElement cooldowns) =>
        cooldowns.TryGetProperty("drug", out var drug) && cooldowns.TryGetProperty("booster", out var booster)
            ? new Cooldowns(
                Drug: TimeSpan.FromSeconds(drug.GetInt32()),
                Booster: TimeSpan.FromSeconds(booster.GetInt32()))
            : null;

    /// <summary>Reads the bars, or returns <see langword="null"/> if any of the energy or nerve data is missing.</summary>
    private static Bars? ReadBars(JsonElement bars) =>
        bars.TryGetProperty("energy", out var energy) &&
        energy.TryGetProperty("current", out var currentEnergy) &&
        energy.TryGetProperty("full_time", out var energyFullTime) &&
        bars.TryGetProperty("nerve", out var nerve) &&
        nerve.TryGetProperty("full_time", out var nerveFullTime)
            ? new Bars(
                CurrentEnergy: currentEnergy.GetInt32(),
                EnergyFullIn: TimeSpan.FromSeconds(energyFullTime.GetInt32()),
                NerveFullIn: TimeSpan.FromSeconds(nerveFullTime.GetInt32()))
            : null;

    /// <summary>
    /// Reads whichever of the <see cref="PersonalStats"/>s are present, or returns <see langword="null"/> if none are.
    /// </summary>
    private static Dictionary<string, long>? ReadPersonalStats(JsonElement personalStats)
    {
        var stats = new Dictionary<string, long>();

        foreach (var path in PersonalStats.All)
        {
            if (ReadNumber(personalStats, path) is { } value)
                stats[path] = value;
        }

        return stats.Count > 0 ? stats : null;
    }

    /// <summary>
    /// Reads the earlier values of stats, or returns <see langword="null"/> if the response isn't a list of them. Torn
    /// leaves out a stat it has no value for, so the list can be empty.
    /// </summary>
    private static List<HistoricStat>? ReadHistory(JsonElement personalStats) =>
        personalStats.ValueKind == JsonValueKind.Array
            ? [.. personalStats.EnumerateArray().Select(ReadHistoricStat).OfType<HistoricStat>()]
            : null;

    /// <summary>Reads one earlier value, or returns <see langword="null"/> if any of it is missing.</summary>
    private static HistoricStat? ReadHistoricStat(JsonElement stat) =>
        stat.ValueKind == JsonValueKind.Object &&
        stat.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String &&
        ReadNumber(stat, "value") is { } value &&
        ReadNumber(stat, "timestamp") is { } timestamp
            ? new HistoricStat(name.GetString()!, value, timestamp)
            : null;

    /// <summary>Reads the whole number at a dotted path, if there is one.</summary>
    /// <returns>The number, or <see langword="null"/> if there isn't one.</returns>
    private static long? ReadNumber(JsonElement element, string path)
    {
        foreach (var name in path.Split('.'))
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out element))
                return null;
        }

        return element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var number) ? number : null;
    }

    /// <summary>The player a key belongs to, and the company they work for if they have one.</summary>
    private sealed record KeyOwner(long UserId, long? CompanyId);

    /// <summary>What a company's list of employees says about one player.</summary>
    private sealed record Employee(bool IsListed, int? Addiction = null);

    /// <summary>What one stat was, and when Torn last updated it, in seconds since 1970.</summary>
    private sealed record HistoricStat(string Name, long Value, long Timestamp);
}
