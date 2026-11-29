using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TornDiscordBot.Interfaces;
using TornDiscordBot.Models.Torn;

namespace TornDiscordBot.Clients;

/// <summary>An <see cref="ITornClient"/> for Torn API v2.</summary>
public sealed class TornClient(HttpClient http, ILogger<TornClient> logger) : ITornClient
{
    /// <inheritdoc />
    public async Task<KeyValidationResult> ValidateKeyAsync(string apiKey) =>
        (await GetCooldownsAsync(apiKey)).KeyStatus;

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

    /// <summary>Requests one kind of data about the key's owner.</summary>
    /// <param name="apiKey">The owner's Torn API key.</param>
    /// <param name="selection">The name of the data, used in the address and as the response's property.</param>
    /// <param name="read">Reads the data, returning <see langword="null"/> if any of it is missing.</param>
    /// <returns>The data if Torn returned it, with the status of the key.</returns>
    /// <remarks>The key is sent in the <c>Authorization</c> header and is never logged.</remarks>
    private async Task<(KeyValidationResult KeyStatus, T? Data)> GetUserDataAsync<T>(
        string apiKey, string selection, Func<JsonElement, T?> read) where T : class
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"user/{selection}");
            request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", apiKey);

            using var response = await http.SendAsync(request);
            await using var body = await response.Content.ReadAsStreamAsync();
            using var json = await JsonDocument.ParseAsync(body);
            var root = json.RootElement;

            if (!root.TryGetProperty("error", out var error) || !error.TryGetProperty("code", out var codeElement))
                return root.TryGetProperty(selection, out var element) && read(element) is { } data
                    ? (KeyValidationResult.Valid, data)
                    : (KeyValidationResult.Unavailable, null);
            var code = (TornApiErrorCode)codeElement.GetInt32();
            switch (code)
            {
                case TornApiErrorCode.IncorrectKey:
                case TornApiErrorCode.ApiKeyPaused:
                    return (KeyValidationResult.Invalid, null);
                case TornApiErrorCode.AccessLevelTooLow:
                    return (KeyValidationResult.AccessLevelTooLow, null);
                case TornApiErrorCode.KeyOwnerInFederalJail:
                    return (KeyValidationResult.Valid, null);
                default:
                    logger.LogWarning("Torn API returned error code {Code} while reading {Selection}",
                        (int)code, selection);
                    return (KeyValidationResult.Unavailable, null);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            logger.LogWarning("Could not read {Selection} from Torn: {ExceptionType}", selection, ex.GetType().Name);
            return (KeyValidationResult.Unavailable, null);
        }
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
}
