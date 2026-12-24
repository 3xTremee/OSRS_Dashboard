using Osrs.Core.Drops;

namespace Osrs.Tests.Core;

public class CatalogueTests
{
    private static readonly DateOnly Now = new(2026, 12, 24);

    [Fact]
    public void Every_table_period_shares_out_its_whole_chance()
    {
        foreach (var table in Catalogue.All.SelectMany(c => c.Tables))
            foreach (var period in table.Periods)
            {
                Assert.Equal(1, period.Shares.Values.Sum(), 10);
                Assert.Equal(table.Goals.Select(g => g.Key).Order(), period.Shares.Keys.Order());
            }
    }

    [Fact]
    public void Keys_are_unique_within_each_content()
    {
        Assert.Equal(Catalogue.All.Count, Catalogue.All.Select(c => c.Slug).Distinct().Count());
        foreach (var content in Catalogue.All)
        {
            var keys = content.LogItems.Select(i => i.Key).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
        }
    }

    [Theory]
    [InlineData("phosanis-nightmare", "inquisitors-hauberk", 1 / 700d)]
    [InlineData("phosanis-nightmare", "inquisitors-mace", 31 / 35000d)]
    [InlineData("phosanis-nightmare", "nightmare-staff", 69 / 35000d)]
    [InlineData("phosanis-nightmare", "eldritch-orb", 1 / 1600d)]
    [InlineData("duke-sucellus", "eye-of-the-duke", 1 / 720d)]
    [InlineData("duke-sucellus", "virtus-mask", 1 / 2160d)]
    [InlineData("the-leviathan", "leviathans-lure", 1 / 768d)]
    [InlineData("the-whisperer", "sirens-staff", 1 / 512d)]
    [InlineData("vardorvis", "executioners-axe-head", 1 / 1088d)]
    [InlineData("araxxor", "araxyte-fang", 1 / 600d)]
    [InlineData("araxxor", "noxious-halberd", 1 / 200d)]
    public void Item_rates_match_the_wiki(string slug, string goal, double expected)
    {
        var table = Catalogue.Find(slug)!.Tables.Single(t => t.Goals.Any(g => g.Key == goal));
        Assert.Equal(expected, table.Current.Chance * table.Current.Shares[goal], 10);
    }

    [Fact]
    public void Phosanis_rates_before_may_2024()
    {
        var phosani = Catalogue.Find("phosanis-nightmare")!;
        Assert.Equal(1 / 200d, phosani.Tables[0].Legacy.Chance, 10);
        Assert.Equal(1 / 140d, phosani.Tables[0].Current.Chance, 10);
        Assert.Equal(new DateOnly(2024, 5, 29), phosani.RateChangedOn);
        Assert.Null(Catalogue.Find("araxxor")!.RateChangedOn);
    }

    [Theory]
    [InlineData("2026-10-20", 2, 14)]
    [InlineData("2026-11-10", 8, 11.29)]
    [InlineData("2026-11-11", 2, 16)]
    [InlineData("2026-11-11", 3, 12.5)]
    [InlineData("2026-11-17", 1, 16)]
    [InlineData("2026-11-18", 2, 17)]
    [InlineData("2026-12-24", 5, 9.5)]
    public void Team_rate_follows_the_date(string date, int size, double oneIn) =>
        Assert.Equal(oneIn, 1 / FracturedArchiveRates.TeamChance(DateOnly.Parse(date), size), 2);

    [Fact]
    public void Personal_rate_is_an_equal_share_of_the_team_rate()
    {
        Assert.Equal(1 / 34d, FracturedArchiveRates.PersonalChance(Now, 2), 10);
        Assert.Equal(1 / 37.5, FracturedArchiveRates.PersonalChance(Now, 3), 10);
    }

    [Fact]
    public void Mega_rares_have_a_price_and_the_obligator_is_the_one_we_log()
    {
        Assert.All(Catalogue.MegaRares, m => Assert.Contains(m.PriceItemId, Catalogue.PricedItemIds));
        var obligator = Catalogue.FracturedArchive.GoalForItem(Catalogue.ObligatorKey)!;
        Assert.Equal(obligator.PriceItemId, Catalogue.MegaRares.Single(m => m.Key == Catalogue.ObligatorKey).PriceItemId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Team_size_must_be_valid(int size) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => FracturedArchiveRates.TeamChance(Now, size));
}
