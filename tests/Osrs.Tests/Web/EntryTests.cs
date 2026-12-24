using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Osrs.Web.Components.Shared;
using Osrs.Web.Data;
using Osrs.Web.Features.Tracking;

namespace Osrs.Tests.Web;

public class EntryTests
{
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(DateTime.Now.AddDays(-1));

    /// <summary>A strict mock without setups: any attempt to open the database fails the test.</summary>
    private readonly TrackingService _tracking =
        new(new Mock<IDbContextFactory<CompanionDb>>(MockBehavior.Strict).Object, TimeProvider.System,
            NullLogger<TrackingService>.Instance);

    /// <summary>Program.cs sets the same format at startup.</summary>
    public EntryTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");

    private Task RejectsAsync(Func<Task> change) => Assert.ThrowsAsync<InvalidEntryException>(change);

    [Theory]
    [InlineData("")]
    [InlineData("a name far too long")]
    [InlineData("bad&name")]
    public Task Rejects_bad_player_names(string name) => RejectsAsync(() => _tracking.SetPlayerAsync(name));

    [Theory]
    [InlineData("araxxor", "rondache", 1, 5, null)]
    [InlineData("araxxor", "araxyte-fang", 0, 5, null)]
    [InlineData("araxxor", "araxyte-fang", 1, 11, null)]
    [InlineData("araxxor", "araxyte-fang", 1, -1, null)]
    [InlineData("araxxor", "araxyte-fang", 1, 5, -1L)]
    [InlineData("unknown", "araxyte-fang", 1, 5, null)]
    public Task Rejects_bad_drops(string slug, string item, int quantity, int? kc, long? sold) =>
        RejectsAsync(() => _tracking.AddDropAsync(new NewDrop(slug, item, quantity, kc, null, sold), currentKc: 10));

    public static TheoryData<NewPurple> BadPurples => new()
    {
        new NewPurple(true, null, 5, 3, Yesterday),
        new NewPurple(true, "araxyte-fang", 5, 3, Yesterday),
        new NewPurple(false, "orion", 5, 3, Yesterday),
        new NewPurple(false, null, 5, 1, Yesterday),
        new NewPurple(true, "rondache", 0, 3, Yesterday),
        new NewPurple(true, "rondache", 471, 3, Yesterday),
        new NewPurple(true, "rondache", 5, 9, Yesterday),
        new NewPurple(true, "rondache", 5, 3, Yesterday.AddDays(5)),
        new NewPurple(true, "rondache", 5, 3, new DateOnly(2026, 10, 19))
    };

    [Theory, MemberData(nameof(BadPurples))]
    public Task Rejects_bad_purples(NewPurple purple) => RejectsAsync(() => _tracking.AddPurpleAsync(purple, hiscoreKc: 370));

    [Theory]
    [InlineData(471, 3)]
    [InlineData(5, 9)]
    [InlineData(5, 1)]
    public Task Rejects_bad_purple_details(int kc, int size) =>
        RejectsAsync(() => _tracking.SetPurpleDetailsAsync(new Purple(1, null, null, false, null, null, null), kc, size, hiscoreKc: 370));

    [Theory]
    [InlineData(4)]
    [InlineData(377)]
    public Task Rejects_impossible_totals(int total) =>
        RejectsAsync(() => _tracking.SetPurplesSeenAsync(total, logged: 5, kc: 376));

    [Fact]
    public Task Rejects_unknown_mega_rares() => RejectsAsync(() => _tracking.ChangeMegaRareAsync("abyssal-whip", owned: 1));

    [Fact]
    public Task Rejects_history_above_the_kc() =>
        RejectsAsync(() => _tracking.SetHistoryAsync("duke-sucellus", 0, awakenedKc: 96, complete: true, currentKc: 95));

    [Theory]
    [InlineData("72m", 72_000_000L)]
    [InlineData("1,200m", 1_200_000_000L)]
    [InlineData("1,200.5k", 1_200_500L)]
    [InlineData("1,250b", 1_250_000_000L)]
    [InlineData("1.25b", 1_250_000_000L)]
    [InlineData("1,25B", 1_250_000_000L)]
    [InlineData(" 350 k", 350_000L)]
    [InlineData("1,000,000", 1_000_000L)]
    [InlineData("1.000.000", 1_000_000L)]
    [InlineData("lots", null)]
    [InlineData("-5m", null)]
    [InlineData("m", null)]
    public void Reads_prices_like_a_player(string text, long? expected) => Assert.Equal(expected, Fmt.ParseGp(text));

    [Theory]
    [InlineData(0.99999, ">99.9%")]
    [InlineData(0.00001, "<0.1%")]
    [InlineData(0.054, "5.4%")]
    [InlineData(0.346, "35%")]
    public void Percentages_never_round_to_certainty(double share, string expected) => Assert.Equal(expected, Fmt.Percent(share));
}
