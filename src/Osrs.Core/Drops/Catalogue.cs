namespace Osrs.Core.Drops;

/// <summary>
/// Everything the site tracks. Rates come from the OSRS Wiki and Jagex update posts, checked 24 December 2026.
/// When Jagex changes a rate, add a new <see cref="RatePeriod"/> instead of editing the old one.
/// </summary>
public static class Catalogue
{
    public const string FracturedArchiveSlug = "fractured-archive";
    public const string ObligatorKey = "obligator";
    private const string Wiki = "https://oldschool.runescape.wiki/w/";

    public static Content FracturedArchive { get; } = new(
        FracturedArchiveSlug, "The Fractured Archive", "The Fractured Archive",
        [
            // Chance is 1 because the real chance depends on each raid: see FracturedArchiveRates.
            Table("Uniques",
                [
                    DropGoal.Single(ObligatorKey, "Obligator", 34717),
                    DropGoal.Single("ascension-crossbows", "Ascension crossbows", 34681),
                    DropGoal.Single("horn-of-bran", "Horn of Bran", 34679),
                    DropGoal.Single("zoryas-tome", "Zorya's tome", 34727),
                    DropGoal.Single("rondache", "Rondache", 34719)
                ],
                new(2026, 10, 20), 1, [1 / 15d, 2 / 15d, 3 / 15d, 4 / 15d, 5 / 15d]),
            Pet("orion", "Orion", new(2026, 10, 20), 750)
        ],
        Wiki + "The_Fractured_Archive",
        "Assumes no deaths and an equal share of the points. Deaths lower the real chance, but Jagex hasn't published by how much.",
        IsRaid: true,
        KcMilestones: [100, 500, 1000, 1500, 2000]);

    public static IReadOnlyList<Content> Bosses { get; } =
    [
        new("phosanis-nightmare", "Phosani's Nightmare", "Phosani's Nightmare",
            [
                new DropTable("Inquisitor's and staff",
                    [
                        DropGoal.Single("inquisitors-great-helm", "Inquisitor's great helm", 24419),
                        DropGoal.Single("inquisitors-hauberk", "Inquisitor's hauberk", 24420),
                        DropGoal.Single("inquisitors-plateskirt", "Inquisitor's plateskirt", 24421),
                        DropGoal.Single("inquisitors-mace", "Inquisitor's mace", 24417),
                        DropGoal.Single("nightmare-staff", "Nightmare staff", 24422)
                    ],
                    [
                        // 1 in 200.
                        PhosaniPeriod(new(2021, 6, 30), 1 / 1000d, 1 / 2000d, 3 / 2000d),
                        // 1 in 140; a staff has an 8% chance of turning into a mace.
                        PhosaniPeriod(new(2024, 5, 29), 1 / 700d, 31 / 35000d, 69 / 35000d)
                    ]),
                new DropTable("Orbs",
                    [
                        DropGoal.Single("harmonised-orb", "Harmonised orb", 24511),
                        DropGoal.Single("eldritch-orb", "Eldritch orb", 24517),
                        DropGoal.Single("volatile-orb", "Volatile orb", 24514)
                    ],
                    [
                        OrbPeriod(new(2021, 6, 30), 1 / 1000d),
                        OrbPeriod(new(2024, 5, 29), 3 / 1600d)
                    ]),
                Pet("little-nightmare", "Little Nightmare", new(2021, 6, 30), 1400)
            ],
            Wiki + "Phosani%27s_Nightmare",
            "Orb rates are the Wiki's estimate."),

        DesertTreasure("duke-sucellus", "Duke Sucellus", 90, "Magus", 28313, "Eye of the Duke", "Baron", 2500),
        DesertTreasure("the-leviathan", "The Leviathan", 96, "Venator", 28310, "Leviathan's lure", "Lil'viathan", 2500),
        DesertTreasure("the-whisperer", "The Whisperer", 64, "Bellator", 28316, "Siren's staff", "Wisp", 2000),
        DesertTreasure("vardorvis", "Vardorvis", 136, "Ultor", 28307, "Executioner's axe head", "Butch", 3000),

        new("araxxor", "Araxxor", "Araxxor",
            [
                Table("Uniques",
                    [
                        new DropGoal("noxious-halberd", "Noxious halberd", GoalKind.Set,
                            [
                                new("noxious-pommel", "Noxious pommel"),
                                new("noxious-point", "Noxious point"),
                                new("noxious-blade", "Noxious blade")
                            ], 29796),
                        DropGoal.Single("araxyte-fang", "Araxyte fang", 29801, "Amulet of rancour")
                    ],
                    new(2024, 8, 28), 1 / 150d, [3 / 4d, 1 / 4d]),
                Pet("nid", "Nid", new(2024, 8, 28), 3000)
            ],
            Wiki + "Araxxor",
            "Assumes you harvest every kill. Destroying the corpse doubles the pet chance but gives no uniques.")
    ];

    public static IReadOnlyList<Content> All { get; } = [FracturedArchive, .. Bosses];

    public static Content? Find(string slug) => All.FirstOrDefault(c => c.Slug == slug);

    /// <summary>
    /// The rarest unique of each raid, as the OSRS Wiki defines the term. Kodai insignia and elder maul are only sometimes
    /// included, so they are left out.
    /// </summary>
    public static IReadOnlyList<MegaRare> MegaRares { get; } =
    [
        new("twisted-bow", "Twisted bow", 20997, "Chambers of Xeric",
            ["Chambers of Xeric", "Chambers of Xeric: Challenge Mode"]),
        new("scythe-of-vitur", "Scythe of Vitur", 22486, "Theatre of Blood",
            ["Theatre of Blood", "Theatre of Blood: Hard Mode"]),
        new("tumekens-shadow", "Tumeken's shadow", 27277, "Tombs of Amascut",
            ["Tombs of Amascut", "Tombs of Amascut: Expert Mode"]),
        new(ObligatorKey, "Obligator", 34717, "The Fractured Archive", ["The Fractured Archive"])
    ];

    /// <summary>Every Grand Exchange item id the site needs a price for.</summary>
    public static IReadOnlySet<int> PricedItemIds { get; } =
        All.SelectMany(c => c.Tables).SelectMany(t => t.Goals).Select(g => g.PriceItemId).OfType<int>()
            .Concat(MegaRares.Select(m => m.PriceItemId)).ToHashSet();

    private static Content DesertTreasure(
        string slug, string name, int oneIn, string vestige, int ringId, string special, string pet, int petOneIn)
    {
        var ring = $"{vestige} ring";
        var vestigeKey = $"{vestige.ToLowerInvariant()}-vestige";
        return new Content(slug, name, name,
            [
                Table("Uniques",
                    [
                        new DropGoal(vestigeKey, $"{vestige} vestige", GoalKind.Vestige,
                            [new(vestigeKey, $"{vestige} vestige"), new(GoldRingKey(vestigeKey), "Gold ring (vestige progress)")],
                            ringId, ring),
                        DropGoal.Single(Key(special), special),
                        DropGoal.Single("chromium-ingot", "Chromium ingot", 28276),
                        DropGoal.Single("virtus-mask", "Virtus mask", 26241),
                        DropGoal.Single("virtus-robe-top", "Virtus robe top", 26243),
                        DropGoal.Single("virtus-robe-bottom", "Virtus robe bottom", 26245)
                    ],
                    new(2023, 8, 3), 1.0 / oneIn, [3 / 8d, 1 / 8d, 3 / 8d, 1 / 24d, 1 / 24d, 1 / 24d]),
                Pet(Key(pet), pet, new(2023, 8, 3), petOneIn)
            ],
            Wiki + Uri.EscapeDataString(name.Replace(' ', '_')),
            "Uses the rates since 3 August 2023, a week after release. The dry streak assumes awakened kills came before your normal ones.",
            AwakenedMultiplier: 3);
    }

    public static string GoldRingKey(string vestigeKey) => $"{vestigeKey}-gold-ring";

    private static string Key(string name) => name.ToLowerInvariant().Replace("'", "").Replace(' ', '-');

    private static DropTable Table(
        string name, DropGoal[] goals, DateOnly since, double chance, double[] shares) =>
        new(name, goals, [new RatePeriod(since, chance, Shares(goals.Select(g => g.Key), shares))]);

    private static DropTable Pet(string key, string name, DateOnly since, int oneIn) =>
        new("Pet", [DropGoal.Single(key, name)],
            [new RatePeriod(since, 1.0 / oneIn, Shares([key], [1]))], CountsForLuck: false);

    private static RatePeriod PhosaniPeriod(DateOnly since, double armour, double mace, double staff)
    {
        var chance = 3 * armour + mace + staff;
        return new RatePeriod(since, chance, Shares(
            ["inquisitors-great-helm", "inquisitors-hauberk", "inquisitors-plateskirt", "inquisitors-mace", "nightmare-staff"],
            [armour / chance, armour / chance, armour / chance, mace / chance, staff / chance]));
    }

    private static RatePeriod OrbPeriod(DateOnly since, double chance) =>
        new(since, chance, Shares(["harmonised-orb", "eldritch-orb", "volatile-orb"], [1 / 3d, 1 / 3d, 1 / 3d]));

    private static Dictionary<string, double> Shares(IEnumerable<string> keys, double[] shares) =>
        keys.Zip(shares).ToDictionary(x => x.First, x => x.Second);
}
