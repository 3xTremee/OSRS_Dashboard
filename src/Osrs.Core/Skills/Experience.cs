namespace Osrs.Core.Skills;

public static class Experience
{
    public const int MaxLevel = 99;

    private static readonly long[] ByLevel = Build();

    public static long ForLevel(int level) => ByLevel[Math.Clamp(level, 1, MaxLevel)];

    public static long LeftToMax(long xp) => Math.Max(ForLevel(MaxLevel) - Math.Max(xp, 0), 0);

    /// <summary>Hours of training left to 99 at a steady rate.</summary>
    public static double HoursToMax(long xp, long xpPerHour)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(xpPerHour);
        return (double)LeftToMax(xp) / xpPerHour;
    }

    /// <summary>How far the XP is from its level to the next one, 0-1. Always 1 from level 99.</summary>
    public static double LevelProgress(long xp)
    {
        var level = LevelAt(xp);
        if (level == MaxLevel)
            return 1;
        return (double)(xp - ForLevel(level)) / (ForLevel(level + 1) - ForLevel(level));
    }

    public static int LevelAt(long xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= ForLevel(level + 1))
            level++;
        return level;
    }

    private static long[] Build()
    {
        var table = new long[MaxLevel + 1];
        double points = 0;
        for (var level = 1; level < MaxLevel; level++)
        {
            points += Math.Floor(level + 300 * Math.Pow(2, level / 7.0));
            table[level + 1] = (long)Math.Floor(points / 4);
        }
        return table;
    }
}
