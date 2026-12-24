namespace Osrs.Core.Probability;

public static class Odds
{
    /// <summary>Chance of no success in <paramref name="attempts"/> attempts.</summary>
    public static double StillDry(double chance, int attempts) =>
        attempts <= 0 ? 1 : chance >= 1 ? 0 : Math.Exp(attempts * double.LogP1(-chance));

    /// <summary>Attempts needed for the given likelihood of at least one success, or null when impossible.</summary>
    public static int? AttemptsFor(double chance, double likelihood)
    {
        if (chance <= 0 || likelihood is <= 0 or >= 1)
            return null;
        return chance >= 1 ? 1 : (int)Math.Ceiling(double.LogP1(-likelihood) / double.LogP1(-chance));
    }
}
