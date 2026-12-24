using Osrs.Core.Probability;

namespace Osrs.Tests.Core;

public class HitDistributionTests
{
    [Fact]
    public void Two_coin_flips()
    {
        var d = HitDistribution.From([new(0.5, 2)]);
        Assert.Equal(0.25, d.Exactly(0), 12);
        Assert.Equal(0.5, d.Exactly(1), 12);
        Assert.Equal(0.25, d.Exactly(2), 12);
        Assert.Equal(1, d.Expected, 12);
        Assert.Equal(0.5, d.LuckPercentile(1), 12);
    }

    [Fact]
    public void Mixed_chances_are_combined_exactly()
    {
        // One attempt at 1/2 and one at 1/4: none = 3/8, both = 1/8.
        var d = HitDistribution.From([new(0.5, 1), new(0.25, 1)]);
        Assert.Equal(0.375, d.Exactly(0), 12);
        Assert.Equal(0.5, d.Exactly(1), 12);
        Assert.Equal(0.125, d.Exactly(2), 12);
    }

    [Fact]
    public void Splitting_the_same_attempts_changes_nothing()
    {
        var whole = HitDistribution.From([new(1 / 150d, 2787)]);
        var split = HitDistribution.From([new(1 / 150d, 1000), new(1 / 150d, 1787)]);
        for (var k = 0; k < 40; k++)
            Assert.Equal(whole.Exactly(k), split.Exactly(k), 12);
    }

    [Fact]
    public void Thousands_of_attempts_still_add_up_to_one()
    {
        var d = HitDistribution.From([new(0.4, 5000), new(1 / 34d, 3000)]);
        Assert.Equal(1, d.AtMost(8000), 9);
        Assert.Equal(2000 + 3000 / 34d, d.Expected, 9);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Impossible_and_certain_drops(double chance, double none) =>
        Assert.Equal(none, HitDistribution.From([new(chance, 5)]).Exactly(0));

    [Fact]
    public void No_attempts_is_neutral_luck() =>
        Assert.Equal(0.5, HitDistribution.From([]).LuckPercentile(0));

    [Theory]
    [InlineData(-0.1, 1)]
    [InlineData(1.1, 1)]
    [InlineData(0.5, -1)]
    public void Rejects_invalid_input(double chance, int count) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => HitDistribution.From([new(chance, count)]));

    [Fact]
    public void Kills_for_even_odds_on_a_1_in_512()
    {
        Assert.Equal(355, Odds.AttemptsFor(1 / 512d, 0.5));
        Assert.Equal(0.1415, Odds.StillDry(1 / 512d, 1000), 3);
    }
}
