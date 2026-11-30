namespace TornDiscordBot.Models.Torn;

/// <summary>
/// The stats that the daily report uses and saves. Apart from <see cref="CompanyAddiction"/>, they are personal stats,
/// each named by its path in Torn's response.
/// </summary>
/// <remarks>The database stores these names, so changing one loses what was saved under it.</remarks>
public static class PersonalStats
{
    public const string Networth = "networth.total";
    public const string MoneyMugged = "attacking.networth.money_mugged";
    public const string BazaarProfit = "trading.bazaar.profit";
    public const string ItemMarketRevenue = "trading.item_market.revenue";
    public const string StockProfit = "investments.stocks.net_profits";

    public const string Strength = "battle_stats.strength";
    public const string Defense = "battle_stats.defense";
    public const string Speed = "battle_stats.speed";
    public const string Dexterity = "battle_stats.dexterity";
    public const string BattleStats = "battle_stats.total";

    public const string ManualLabor = "jobs.stats.manual";
    public const string Intelligence = "jobs.stats.intelligence";
    public const string Endurance = "jobs.stats.endurance";
    public const string TrainsReceived = "jobs.trains_received";

    public const string Xanax = "drugs.xanax";
    public const string EnergyRefills = "other.refills.energy";
    public const string NerveRefills = "other.refills.nerve";
    public const string EnergyDrinks = "items.used.energy_drinks";
    public const string Candy = "items.used.candy";
    public const string Boosters = "items.used.boosters";
    public const string StatEnhancers = "items.used.stat_enhancers";

    /// <summary>The count of crimes for a player on Torn's current crimes.</summary>
    public const string Offenses = "crimes.offenses.total";

    /// <summary>The count of crimes for a player still on Torn's original crimes.</summary>
    public const string OriginalCrimes = "crimes.total";

    public const string AttacksWon = "attacking.attacks.won";
    public const string AttacksLost = "attacking.attacks.lost";
    public const string AttackAssists = "attacking.attacks.assist";
    public const string DefendsWon = "attacking.defends.won";
    public const string DefendsLost = "attacking.defends.lost";
    public const string Elo = "attacking.elo";
    public const string Respect = "attacking.faction.respect";
    public const string RankedWarHits = "attacking.faction.ranked_war_hits";

    public const string TimePlayed = "other.activity.time";
    public const string ActivityStreak = "other.activity.streak.current";
    public const string Busts = "jail.busts.success";
    public const string Revives = "hospital.reviving.revives";
    public const string BountiesCollected = "bounties.collected.amount";
    public const string BountyRewards = "bounties.collected.value";
    public const string Missions = "missions.missions";
    public const string MissionCredits = "missions.credits";
    public const string RacesEntered = "racing.races.entered";
    public const string RacesWon = "racing.races.won";
    public const string Trips = "travel.total";
    public const string ItemsBoughtAbroad = "travel.items_bought";

    public const string Overdoses = "drugs.overdoses";
    public const string Rehabs = "drugs.rehabilitations.amount";
    public const string RehabFees = "drugs.rehabilitations.fees";
    public const string TimesHospitalized = "hospital.times_hospitalized";
    public const string TimesJailed = "jail.times_jailed";

    /// <summary>
    /// The company effectiveness the player loses to addiction. It isn't a personal stat, so it's read from their
    /// company.
    /// </summary>
    public const string CompanyAddiction = "company.addiction";

    /// <summary>The parts that make up networth, with the words that name them.</summary>
    public static readonly IReadOnlyList<(string Path, string Label)> NetworthParts =
    [
        ("networth.wallet", "Wallet"),
        ("networth.vaults", "Vaults"),
        ("networth.bank", "Bank"),
        ("networth.overseas_bank", "Overseas bank"),
        ("networth.piggy_bank", "Piggy bank"),
        ("networth.points", "Points"),
        ("networth.inventory", "Inventory"),
        ("networth.display_case", "Display case"),
        ("networth.bazaar", "Bazaar"),
        ("networth.item_market", "Item market"),
        ("networth.auction_house", "Auction house"),
        ("networth.property", "Property"),
        ("networth.stock_market", "Stocks"),
        ("networth.company", "Company"),
        ("networth.enlisted_cars", "Enlisted cars"),
        ("networth.bookie", "Bookie"),
        ("networth.pending", "Pending"),
        ("networth.loans", "Loans"),
        ("networth.unpaid_fees", "Unpaid fees")
    ];

    /// <summary>The kinds of crime, with the words that name them.</summary>
    public static readonly IReadOnlyList<(string Path, string Label)> CrimeTypes =
    [
        ("crimes.offenses.vandalism", "Vandalism"),
        ("crimes.offenses.theft", "Theft"),
        ("crimes.offenses.fraud", "Fraud"),
        ("crimes.offenses.counterfeiting", "Counterfeiting"),
        ("crimes.offenses.illicit_services", "Illicit services"),
        ("crimes.offenses.cybercrime", "Cybercrime"),
        ("crimes.offenses.extortion", "Extortion"),
        ("crimes.offenses.illegal_production", "Illegal production"),
        ("crimes.offenses.organized_crimes", "Organized crimes")
    ];

    /// <summary>The crime skills, with the words that name them.</summary>
    public static readonly IReadOnlyList<(string Path, string Label)> CrimeSkills =
    [
        ("crimes.skills.search_for_cash", "Search for cash"),
        ("crimes.skills.bootlegging", "Bootlegging"),
        ("crimes.skills.graffiti", "Graffiti"),
        ("crimes.skills.shoplifting", "Shoplifting"),
        ("crimes.skills.pickpocketing", "Pickpocketing"),
        ("crimes.skills.card_skimming", "Card skimming"),
        ("crimes.skills.burglary", "Burglary"),
        ("crimes.skills.hustling", "Hustling"),
        ("crimes.skills.disposal", "Disposal"),
        ("crimes.skills.cracking", "Cracking"),
        ("crimes.skills.forgery", "Forgery"),
        ("crimes.skills.scamming", "Scamming"),
        ("crimes.skills.arson", "Arson")
    ];

    /// <summary>
    /// The stats whose earlier values are read from Torn, each with the name Torn takes when asked for them.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> HistoryNames = new Dictionary<string, string>
    {
        [Networth] = "networth",
        [BattleStats] = "totalstats",
        [Offenses] = "criminaloffenses",
        [OriginalCrimes] = "criminaloffensesold",
        [AttacksWon] = "attackswon",
        [AttacksLost] = "attackslost",
        [AttackAssists] = "attacksassisted",
        [DefendsWon] = "defendswon",
        [DefendsLost] = "defendslost",
        [Xanax] = "xantaken",
        [EnergyRefills] = "refills",
        [NerveRefills] = "nerverefills",
        [Overdoses] = "overdosed"
    };

    /// <summary>The stats that Torn doesn't show to everyone, so others shouldn't see them unasked.</summary>
    public static readonly IReadOnlySet<string> Private = new HashSet<string>(
    [
        Strength, Defense, Speed, Dexterity, BattleStats,
        ManualLabor, Intelligence, Endurance, StockProfit, CompanyAddiction,
        .. NetworthParts.Select(part => part.Path)
    ]);

    /// <summary>Every personal stat that is read from Torn.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Networth, MoneyMugged, BazaarProfit, ItemMarketRevenue, StockProfit,
        Strength, Defense, Speed, Dexterity, BattleStats,
        ManualLabor, Intelligence, Endurance, TrainsReceived,
        Xanax, EnergyRefills, NerveRefills, EnergyDrinks, Candy, Boosters, StatEnhancers,
        Offenses, OriginalCrimes,
        AttacksWon, AttacksLost, AttackAssists, DefendsWon, DefendsLost, Elo, Respect, RankedWarHits,
        TimePlayed, ActivityStreak, Busts, Revives, BountiesCollected, BountyRewards, Missions, MissionCredits,
        RacesEntered, RacesWon, Trips, ItemsBoughtAbroad,
        Overdoses, Rehabs, RehabFees, TimesHospitalized, TimesJailed,
        .. NetworthParts.Select(part => part.Path),
        .. CrimeTypes.Select(type => type.Path),
        .. CrimeSkills.Select(skill => skill.Path)
    ];
}
