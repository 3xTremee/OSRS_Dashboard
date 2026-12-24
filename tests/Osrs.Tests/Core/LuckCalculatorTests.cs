using Osrs.Core.Drops;

namespace Osrs.Tests.Core;

public class LuckCalculatorTests
{
    private static readonly Content Duke = Catalogue.Find("duke-sucellus")!;
    private static readonly Content Phosani = Catalogue.Find("phosanis-nightmare")!;
    private static readonly Content Araxxor = Catalogue.Find("araxxor")!;
    private static readonly Content Raid = Catalogue.FracturedArchive;

    private static LoggedDrop Drop(string key, int? kc = null, int quantity = 1, int order = 0) => new(key, quantity, kc, order);

    private static GoalStatus Status(Content content, string goalKey, IReadOnlyList<Kills> kills, params LoggedDrop[] drops)
    {
        var table = content.Tables.Single(t => t.Goals.Any(g => g.Key == goalKey));
        return LuckCalculator.Goal(table, table.Goals.Single(g => g.Key == goalKey), content, kills, drops);
    }

    [Fact]
    public void Duke_95_kills_without_a_unique()
    {
        var luck = LuckCalculator.Content(Duke, [new(95)], []);
        Assert.Equal(95, luck.DryStreak);
        Assert.Equal(0.3459, luck.DryChance!.Value, 3);
        Assert.Equal(0.3459 / 2, luck.Percentile, 3);
        Assert.Equal(95 / 90d, luck.Expected, 10);
    }

    [Theory]
    [InlineData(2, 0.224777)]
    [InlineData(3, 0.258869)]
    [InlineData(5, 0.345118)]
    public void Fractured_archive_50_dry(int teamSize, double expected)
    {
        var chance = FracturedArchiveRates.PersonalChance(new(2026, 12, 24), teamSize);
        var luck = LuckCalculator.Content(Raid, [new(376, RaidChance: chance)], [Drop("rondache", 326)], chance);
        Assert.Equal(50, luck.DryStreak);
        Assert.Equal(expected, luck.DryChance!.Value, 0.000001);
        Assert.Equal(chance, luck.CurrentChance, 10);
    }

    [Fact]
    public void Raid_pet_does_not_depend_on_the_unique_chance() =>
        Assert.Equal(376 / 750d, Status(Raid, "orion", [new(376, RaidChance: 0.03)]).Expected, 10);

    [Fact]
    public void Independent_tables_both_count()
    {
        var luck = LuckCalculator.Content(Phosani, [new(162)], [Drop("inquisitors-hauberk"), Drop("eldritch-orb")]);
        Assert.Equal(2, luck.Actual);
        Assert.Equal(162 / 140d + 162 * 3 / 1600d, luck.Expected, 10);
        Assert.Equal(1 / 111d, luck.CurrentChance, 3);
    }

    [Fact]
    public void Dry_streak_is_unknown_when_no_unique_has_a_kc()
    {
        var luck = LuckCalculator.Content(Phosani, [new(162)], [Drop("eldritch-orb")]);
        Assert.Null(luck.DryStreak);
        Assert.Null(luck.DryChance);
    }

    [Fact]
    public void Dry_streak_is_unknown_when_a_later_unique_has_no_kc()
    {
        LoggedDrop[] latestUnknown = [Drop("eldritch-orb", 100, order: 1), Drop("volatile-orb", order: 2)];
        LoggedDrop[] latestKnown = [Drop("volatile-orb", order: 1), Drop("eldritch-orb", 100, order: 2)];
        Assert.Null(LuckCalculator.Content(Phosani, [new(162)], latestUnknown).DryStreak);
        Assert.Equal(62, LuckCalculator.Content(Phosani, [new(162)], latestKnown).DryStreak);
    }

    [Theory]
    [InlineData("2026-11-18", 50)]   // Older than the one with a KC, although logged later.
    [InlineData("2026-12-20", null)] // Newer, so the streak is unknown.
    [InlineData(null, null)]
    public void Dry_streak_uses_dates_when_a_kc_is_missing(string? otherDate, int? expected)
    {
        LoggedDrop[] drops =
        [
            new("rondache", 1, 326, 1, new DateOnly(2026, 12, 8)),
            new("rondache", 1, null, 2, otherDate is null ? null : DateOnly.Parse(otherDate))
        ];
        Assert.Equal(expected, LuckCalculator.Content(Raid, [new(376, RaidChance: 0.03)], drops).DryStreak);
    }

    [Fact]
    public void Gold_ring_without_a_kc_follows_the_order_it_was_logged_in()
    {
        var ring = Catalogue.GoldRingKey("magus-vestige");
        Assert.Equal(1, Status(Duke, "magus-vestige", [new(400)], Drop("magus-vestige", 150, order: 1), Drop(ring, order: 2)).Progress);
        Assert.Equal(0, Status(Duke, "magus-vestige", [new(400)], Drop(ring, order: 1), Drop("magus-vestige", 150, order: 2)).Progress);
    }

    [Fact]
    public void Pets_do_not_end_a_dry_streak_or_count_as_luck()
    {
        var luck = LuckCalculator.Content(Duke, [new(95)], [Drop("baron", 90)]);
        Assert.Equal(0, luck.Actual);
        Assert.Equal(95, luck.DryStreak);
    }

    [Fact]
    public void Dry_streak_uses_the_newest_kills_first()
    {
        // 10 current kills after 100 kills at the old, lower rate; the last unique was at KC 95.
        var luck = LuckCalculator.Content(Phosani, [new(10), new(100, Legacy: true)], [Drop("nightmare-staff", 95)]);
        var expected = Math.Pow((1 - 1 / 140d) * (1 - 3 / 1600d), 10) * Math.Pow((1 - 1 / 200d) * (1 - 1 / 1000d), 5);
        Assert.Equal(expected, luck.DryChance!.Value, 10);
    }

    [Fact]
    public void Awakened_kills_triple_uniques_but_not_pets()
    {
        Assert.Equal(3 / 90d, LuckCalculator.Content(Duke, [new(1, Awakened: true)], []).Expected, 10);
        Assert.Equal(1 / 2500d, Status(Duke, "baron", [new(1, Awakened: true)]).Expected, 10);
    }

    [Fact]
    public void Vestige_needs_three_hidden_rolls()
    {
        var status = Status(Duke, "magus-vestige", [new(720)]);
        Assert.Equal(1 / 240d, status.StepChance, 10);
        Assert.Equal(1, status.Expected, 10);
        // Fewer than three hits when three are expected: about 42%, not the 37% of a plain 1/720.
        Assert.Equal(0.423, status.NoneYetChance, 3);
    }

    [Fact]
    public void Gold_rings_only_count_towards_the_next_vestige()
    {
        var ring = Catalogue.GoldRingKey("magus-vestige");
        var status = Status(Duke, "magus-vestige", [new(400)],
            Drop(ring, 50), Drop(ring, 100), Drop("magus-vestige", 150), Drop(ring, 300));
        Assert.Equal((1, 1), (status.Completed, status.Progress));

        // The vestige alone proves three hits, so logging the earlier rings must not change the total.
        Assert.Equal(4, LuckCalculator.Hits(Duke, [Drop("magus-vestige", 150), Drop(ring, 300)]));
        Assert.Equal(4, LuckCalculator.Hits(Duke, [Drop(ring, 50), Drop(ring, 100), Drop("magus-vestige", 150), Drop(ring, 300)]));
    }

    [Fact]
    public void Halberd_is_a_set_of_three_pieces()
    {
        var status = Status(Araxxor, "noxious-halberd", [new(2787)],
            Drop("noxious-pommel", quantity: 2), Drop("noxious-point", quantity: 2), Drop("noxious-blade"));
        Assert.Equal((1, 2), (status.Completed, status.Progress));
        Assert.Equal(2787 / 600d, status.Expected, 10);
        Assert.Equal(139, status.KillsFor(0.5));
    }

    [Fact]
    public void Kills_for_several_steps_is_the_smallest_that_reaches_the_target()
    {
        var kills = LuckCalculator.KillsFor(1 / 240d, 3, 0.5)!.Value;
        double Reached(int n) => Osrs.Core.Probability.HitDistribution.From([new(1 / 240d, n)]).AtLeast(3);
        Assert.True(Reached(kills) >= 0.5);
        Assert.True(Reached(kills - 1) < 0.5);
        Assert.Null(LuckCalculator.KillsFor(0, 3, 0.5));
    }
}
