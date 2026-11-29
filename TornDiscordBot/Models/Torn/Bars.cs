namespace TornDiscordBot.Models.Torn;

/// <summary>A player's bars.</summary>
/// <param name="CurrentEnergy">The energy the player has, which can be above the energy bar's maximum.</param>
/// <param name="EnergyFullIn">Time until the energy bar is full, or zero if it already is.</param>
/// <param name="NerveFullIn">Time until the nerve bar is full, or zero if it already is.</param>
public sealed record Bars(int CurrentEnergy, TimeSpan EnergyFullIn, TimeSpan NerveFullIn);
