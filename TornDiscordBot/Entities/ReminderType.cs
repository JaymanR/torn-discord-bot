namespace TornDiscordBot.Entities;

/// <summary>The kinds of reminder a user can turn on.</summary>
/// <remarks>The database stores these numbers, so never change or reuse one.</remarks>
public enum ReminderType
{
    /// <summary>The reminder for when the drug cooldown ends.</summary>
    DrugCooldown = 1,

    /// <summary>The reminder for when the booster cooldown ends.</summary>
    BoosterCooldown = 2,

    /// <summary>The reminder for when the energy bar is full.</summary>
    EnergyFull = 3,

    /// <summary>The reminder for when the nerve bar is full.</summary>
    NerveFull = 4,

    /// <summary>The alert for when company addiction reaches the user's threshold.</summary>
    CompanyAddiction = 5
}
