namespace Osrs.Core.Probability;

/// <summary>A number of independent attempts that all share the same chance of success.</summary>
public readonly record struct TrialGroup(double Chance, int Count);

/// <summary>
/// Exact distribution of the total number of successes over attempts with different chances.
/// Needed because drop rates differ between team sizes, dates and awakened kills.
/// </summary>
public sealed class HitDistribution
{
    private const double Negligible = 1e-18;
    private readonly double[] _pmf;

    private HitDistribution(double[] pmf, double expected)
    {
        _pmf = pmf;
        Expected = expected;
    }

    public double Expected { get; }

    public static HitDistribution From(IEnumerable<TrialGroup> groups)
    {
        double[] pmf = [1.0];
        var expected = 0.0;

        foreach (var group in Validate(groups).GroupBy(g => g.Chance))
        {
            var count = group.Sum(g => g.Count);
            if (count == 0 || group.Key == 0)
                continue;

            expected += count * group.Key;
            pmf = Convolve(pmf, Binomial(count, group.Key));
        }

        return new HitDistribution(pmf, expected);
    }

    public double Exactly(int hits) => hits >= 0 && hits < _pmf.Length ? _pmf[hits] : 0;

    /// <summary>Chance of getting fewer than <paramref name="hits"/>.</summary>
    public double FewerThan(int hits) => Math.Clamp(_pmf.Take(Math.Max(hits, 0)).Sum(), 0, 1);

    public double AtMost(int hits) => FewerThan(hits + 1);

    public double AtLeast(int hits) => 1 - FewerThan(hits);

    /// <summary>
    /// Share of players you are luckier than (0-1). Ties count half, so a typical result lands near 0.5
    /// even when most players have the same small number of drops.
    /// </summary>
    public double LuckPercentile(int hits) => Math.Clamp(FewerThan(hits) + Exactly(hits) / 2, 0, 1);

    private static IEnumerable<TrialGroup> Validate(IEnumerable<TrialGroup> groups)
    {
        foreach (var group in groups)
        {
            if (group.Count < 0)
                throw new ArgumentOutOfRangeException(nameof(groups), "Attempts cannot be negative.");
            if (double.IsNaN(group.Chance) || group.Chance is < 0 or > 1)
                throw new ArgumentOutOfRangeException(nameof(groups), "Chance must be between 0 and 1.");
            yield return group;
        }
    }

    private static double[] Binomial(int n, double p)
    {
        var pmf = new double[n + 1];
        if (p >= 1)
        {
            pmf[n] = 1;
            return pmf;
        }

        // Work in logs so that thousands of attempts do not underflow.
        var logP = Math.Log(p);
        var logQ = double.LogP1(-p);
        var logChoose = 0.0;
        for (var k = 0; k <= n; k++)
        {
            pmf[k] = Math.Exp(logChoose + k * logP + (n - k) * logQ);
            logChoose += Math.Log(n - k) - Math.Log(k + 1);
        }

        return TrimTail(pmf);
    }

    private static double[] Convolve(double[] a, double[] b)
    {
        var result = new double[a.Length + b.Length - 1];
        for (var i = 0; i < a.Length; i++)
            for (var j = 0; j < b.Length; j++)
                result[i + j] += a[i] * b[j];
        return TrimTail(result);
    }

    private static double[] TrimTail(double[] pmf)
    {
        var last = pmf.Length - 1;
        while (last > 0 && pmf[last] < Negligible)
            last--;
        return pmf[..(last + 1)];
    }
}
