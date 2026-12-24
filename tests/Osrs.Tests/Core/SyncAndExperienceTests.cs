using Osrs.Core.Skills;
using Osrs.Core.Sync;

namespace Osrs.Tests.Core;

public class SyncAndExperienceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
    private static readonly SyncPolicy Policy = new(TimeSpan.FromHours(24), TimeSpan.FromMinutes(2));

    [Fact]
    public void First_run_syncs_at_once() =>
        Assert.True(Policy.AutomaticDue(new(null, null, null, 0), Now));

    [Fact]
    public void Manual_sync_waits_for_the_cooldown()
    {
        SyncHistory history = new(Now, Now, null, 0);
        Assert.False(Policy.ManualAllowed(history, Now.AddSeconds(119)));
        Assert.True(Policy.ManualAllowed(history, Now.AddMinutes(2)));
    }

    [Fact]
    public void A_block_stops_manual_and_automatic_syncs()
    {
        SyncHistory history = new(Now, null, Now.AddHours(3), 1);
        Assert.False(Policy.ManualAllowed(history, Now.AddHours(2)));
        Assert.False(Policy.AutomaticDue(history, Now.AddHours(2)));
        Assert.True(Policy.AutomaticDue(history, Now.AddHours(3)));
    }

    [Theory]
    [InlineData(23, false)]
    [InlineData(24, true)]
    public void Automatic_sync_is_daily(int hours, bool due) =>
        Assert.Equal(due, Policy.AutomaticDue(new(Now, Now, null, 0), Now.AddHours(hours)));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 4)]
    [InlineData(50, 24)]
    public void Failures_back_off(int failures, int hours)
    {
        SyncHistory history = new(Now, null, null, failures);
        Assert.False(Policy.AutomaticDue(history, Now.AddHours(hours).AddMinutes(-1)));
        Assert.True(Policy.AutomaticDue(history, Now.AddHours(hours)));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 83)]
    [InlineData(92, 6_517_253)]
    [InlineData(99, 13_034_431)]
    public void Experience_table(int level, long xp) => Assert.Equal(xp, Experience.ForLevel(level));

    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(83, 2, 0)]
    [InlineData(82, 1, 82 / 83d)]
    [InlineData(13_034_430, 98, 1)]
    [InlineData(13_034_431, 99, 1)]
    [InlineData(200_000_000, 99, 1)]
    public void Level_and_progress(long xp, int level, double progress)
    {
        Assert.Equal(level, Experience.LevelAt(xp));
        Assert.Equal(progress, Experience.LevelProgress(xp), 5);
    }

    [Fact]
    public void Nothing_left_past_99() => Assert.Equal(0, Experience.LeftToMax(32_847_030));

    [Theory]
    [InlineData(0, 13_034_431, 1)]
    [InlineData(4_934_431, 60_000, 135)]
    [InlineData(13_034_431, 60_000, 0)]
    [InlineData(200_000_000, 60_000, 0)]
    public void Hours_to_99(long xp, long xpPerHour, double hours) =>
        Assert.Equal(hours, Experience.HoursToMax(xp, xpPerHour), 5);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Hours_to_99_needs_a_rate(long xpPerHour) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Experience.HoursToMax(0, xpPerHour));
}
