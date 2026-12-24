using Osrs.Core.Drops;
using Osrs.Web.Data;
using Osrs.Web.Features.Tracking;

namespace Osrs.Tests.Web;

public class ContentViewTests
{
    private static readonly DateOnly Today = new(2026, 12, 24);
    private static readonly DateOnly LatestPeriod = new(2026, 11, 18);
    private static readonly DateOnly FirstPeriod = new(2026, 10, 20);
    private static readonly Content RaidContent = Catalogue.FracturedArchive;

    private static HiscoreSnapshot Hiscores(string name, int score) =>
        new() { PlayerName = "x", Activities = [new() { Name = name, Score = score }] };

    private static ContentView Raids(
        int hiscoreKc, List<PastRaids> past, Drop[]? drops = null, TeamPurple[]? teammates = null, int? earlier = null) =>
        ContentView.Build(RaidContent, Hiscores(RaidContent.HiscoreName, hiscoreKc),
            new ContentProgress { Slug = RaidContent.Slug, EarlierTeamPurples = earlier }, drops ?? [], teammates ?? [], past, Today);

    private static List<PastRaids> Trios(int count) => [new() { PeriodStart = LatestPeriod, TeamSize = 3, Count = count }];

    private static Drop Mine(int? kc, int? size = null, string item = "rondache", DateOnly? on = null) =>
        new() { ContentSlug = RaidContent.Slug, ItemKey = item, Kc = kc, TeamSize = size, ReceivedOn = on };

    [Fact]
    public void Boss_kc_splits_into_current_awakened_and_older_kills()
    {
        var duke = Catalogue.Find("duke-sucellus")!;
        var view = ContentView.Build(duke, Hiscores(duke.HiscoreName, 95),
            new ContentProgress { Slug = duke.Slug, PendingKc = 2, AwakenedKc = 10 }, [], [], [], Today);
        Assert.Equal(97, view.Kc);
        Assert.Equal(87 / 90d + 10 * 3 / 90d, view.Luck.Expected, 10);
    }

    [Fact]
    public void Older_and_awakened_kills_never_exceed_the_kc()
    {
        var duke = Catalogue.Find("duke-sucellus")!;
        var view = ContentView.Build(duke, Hiscores(duke.HiscoreName, 5),
            new ContentProgress { Slug = duke.Slug, LegacyKc = 4, AwakenedKc = 50 }, [], [], [], Today);
        Assert.Equal(5, view.Kc);
    }

    [Fact]
    public void Past_raids_use_the_rates_of_their_own_period()
    {
        var view = Raids(376,
        [
            new() { PeriodStart = LatestPeriod, TeamSize = 3, Count = 200 },
            new() { PeriodStart = LatestPeriod, TeamSize = 5, Count = 76 },
            new() { PeriodStart = FirstPeriod, TeamSize = 2, Count = 100 }
        ]);
        Assert.Equal(376, view.Kc);
        Assert.Equal(0, view.UnsortedRaids);
        Assert.Equal(200 / 37.5 + 76 / 47.5 + 100 / 28d, view.Luck.Expected, 10);
        Assert.Equal(3, view.UsualTeamSize);
    }

    [Fact]
    public void A_purple_after_the_last_sync_raises_the_kc()
    {
        var view = Raids(370, Trios(370), [Mine(411, 5)]);
        Assert.Equal((411, 41, 0), (view.Kc, view.UnsortedRaids, view.Luck.DryStreak));
        // 40 raids at the usual size and the one we know was a 5-man.
        Assert.Equal(410 / 37.5 + 1 / 47.5, view.Luck.Expected, 10);
        Assert.Equal(0, view.ExcessRaids);
    }

    [Fact]
    public void A_teammates_purple_raises_the_kc_but_does_not_end_the_dry_streak()
    {
        var view = Raids(370, Trios(370), [Mine(326)], [new() { Kc = 411, TeamSize = 3 }]);
        Assert.Equal((411, 85), (view.Kc, view.Luck.DryStreak));
        Assert.Equal(1, view.Luck.Actual);
    }

    [Theory]
    [InlineData(405, 411)] // The hiscores are still behind.
    [InlineData(411, 411)]
    [InlineData(415, 415)]
    public void The_next_sync_takes_over_once_it_shows_more(int hiscoreKc, int expected) =>
        Assert.Equal(expected, Raids(hiscoreKc, Trios(370), [Mine(411, 3)]).Kc);

    [Fact]
    public void A_kc_far_above_the_hiscores_is_ignored() => Assert.Equal(370, Raids(370, Trios(370), [Mine(3700, 3)]).Kc);

    [Fact]
    public void Too_many_raids_per_team_size_are_reported()
    {
        Assert.Equal(5, Raids(15, Trios(20)).ExcessRaids);
        Assert.Equal(0, Raids(15, Trios(20), [Mine(20, 3)]).ExcessRaids);
    }

    [Fact]
    public void Seen_purples_use_the_chance_of_the_whole_team()
    {
        var view = Raids(376, Trios(376),
            [Mine(100), Mine(null, item: "orion")], [new() { Kc = 200 }, new()], earlier: 17);
        var seen = view.Seen!;
        // Own 1 + 2 logged for teammates + 17 from before. The pet isn't a purple.
        Assert.Equal((20, 1, 3, true), (seen.Total, seen.Mine, seen.Logged, seen.IsEstimate));
        Assert.Equal(376 / 12.5, seen.Expected, 10);
        Assert.Equal(1 / 3d, seen.FairShare, 10);
        Assert.InRange(seen.Percentile, 0.01, 0.05);
        Assert.Equal(1, view.Luck.Actual);
    }

    [Fact]
    public void Seen_luck_waits_for_the_first_total()
    {
        Assert.Null(Raids(376, Trios(376), teammates: [new() { Kc = 200 }]).Seen);
        Assert.False(Raids(376, Trios(376), earlier: 0).Seen!.IsEstimate);
    }

    [Fact]
    public void Team_size_of_a_purple_is_used_when_nothing_else_is_known()
    {
        var view = Raids(10, [], [Mine(5, 2)]);
        Assert.Equal(2, view.UsualTeamSize);
        Assert.Equal(10 / 34d, view.Luck.Expected, 10);
    }

    [Fact]
    public void Mega_rares_count_logged_obligators_and_all_modes_of_a_raid()
    {
        HiscoreSnapshot hiscores = new() { PlayerName = "x", Activities =
        [
            new() { Name = "Tombs of Amascut", Score = 22 }, new() { Name = "Tombs of Amascut: Expert Mode", Score = 6 },
            new() { Name = "The Fractured Archive", Score = 376 }
        ] };
        var raid = ContentView.Build(RaidContent, hiscores, null, [Mine(12, item: "obligator"), Mine(20)], [], [], Today);
        var rares = MegaRareView.Build(
            [new() { ItemKey = "tumekens-shadow", Owned = 2, Received = 1 }, new() { ItemKey = "obligator", Owned = 0, Received = 9 }],
            [raid], hiscores, new Dictionary<int, long> { [27277] = 5 });

        var shadow = rares.Single(r => r.Item.Key == "tumekens-shadow");
        Assert.Equal((2, 1, 28, 5L), (shadow.Owned, shadow.Received, shadow.Kc, shadow.Price));
        var obligator = rares.Single(r => r.Item.Key == "obligator");
        Assert.Equal((0, 1, true, 376), (obligator.Owned, obligator.Received, obligator.ReceivedInLog, obligator.Kc));
    }

    [Fact]
    public void Raid_luck_waits_for_a_team_size()
    {
        ContentView Build(List<PastRaids> past) => ContentView.Build(RaidContent, Hiscores(RaidContent.HiscoreName, 500),
            new ContentProgress { Slug = RaidContent.Slug, HistoryComplete = true }, [], [], past, Today);
        Assert.False(Build([]).CanJudge);
        Assert.True(Build([new() { PeriodStart = LatestPeriod, TeamSize = 3, Count = 500 }]).CanJudge);
    }

    [Fact]
    public void Dry_streak_counts_from_the_latest_purple()
    {
        var view = Raids(376, Trios(376),
            [Mine(326), Mine(100, item: "horn-of-bran"), new() { ContentSlug = "araxxor", ItemKey = "araxyte-fang", Kc = 370 }]);
        Assert.Equal(50, view.Luck.DryStreak);
        Assert.Equal(2, view.Luck.Actual);
    }

    [Fact]
    public void Drop_values()
    {
        var araxxor = Catalogue.Find("araxxor")!;
        var phosani = Catalogue.Find("phosanis-nightmare")!;
        Dictionary<int, long> prices = new() { [29796] = 30_000_000, [29801] = 44_000_000, [24517] = 90_000_000 };
        Drop Of(string key, int quantity = 1, long? sold = null) =>
            new() { ContentSlug = "x", ItemKey = key, Quantity = quantity, SalePrice = sold };

        Assert.Equal(20_000_000, DropValue.Of(Of("noxious-blade", 2), araxxor, prices));
        Assert.Null(DropValue.Of(Of("araxyte-fang"), araxxor, prices));
        Assert.Equal(90_000_000, DropValue.Of(Of("eldritch-orb"), phosani, prices));
        Assert.Equal(72_000_000, DropValue.Of(Of("eldritch-orb", sold: 72_000_000), phosani, prices));
        Assert.Null(DropValue.Of(Of("nightmare-staff"), phosani, prices));
    }
}
