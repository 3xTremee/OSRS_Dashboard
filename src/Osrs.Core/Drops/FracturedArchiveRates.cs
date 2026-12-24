namespace Osrs.Core.Drops;

public sealed record RaidRatePeriod(DateOnly Since, string Label, IReadOnlyList<double> OneInByTeamSize);

/// <summary>
/// Unique rates for The Fractured Archive. Sources: the Jagex update posts of 3, 11 and 18 November 2026,
/// as archived on the OSRS Wiki.
/// </summary>
public static class FracturedArchiveRates
{
    public const int MaxTeamSize = 8;

    public static IReadOnlyList<RaidRatePeriod> Periods { get; } =
    [
        // 1 in 14, with 4% added per player beyond two.
        new(new DateOnly(2026, 10, 20), "20 Oct to 10 Nov 2026",
            [.. Enumerable.Range(1, MaxTeamSize).Select(size => 14 / (1 + 0.04 * Math.Max(size - 2, 0)))]),
        new(new DateOnly(2026, 11, 11), "11 to 17 Nov 2026", [16, 16, 12.5, 10.5, 9.5, 8.5, 8, 7.5]),
        new(new DateOnly(2026, 11, 18), "Since 18 Nov 2026", [17, 17, 12.5, 10.5, 9.5, 8.5, 8, 7.5])
    ];

    public static RaidRatePeriod PeriodFor(DateOnly date) =>
        Periods.LastOrDefault(p => p.Since <= date) ?? Periods[0];

    /// <summary>Chance that anyone in the team gets a unique, with no deaths.</summary>
    public static double TeamChance(DateOnly date, int teamSize)
    {
        if (teamSize is < 1 or > MaxTeamSize)
            throw new ArgumentOutOfRangeException(nameof(teamSize), $"Team size must be 1-{MaxTeamSize}.");
        return 1 / PeriodFor(date).OneInByTeamSize[teamSize - 1];
    }

    /// <summary>
    /// Chance of a unique in your own name with an equal share of the points and no deaths. Deaths lower the real chance,
    /// but Jagex hasn't published by how much for the team.
    /// </summary>
    public static double PersonalChance(DateOnly date, int teamSize) => TeamChance(date, teamSize) / teamSize;
}
