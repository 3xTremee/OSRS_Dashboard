using Osrs.Core.Probability;

namespace Osrs.Core.Drops;

/// <summary>A batch of completions that share the same odds.</summary>
/// <param name="RaidChance">Chance of a unique in your name. Required for raids, ignored for bosses.</param>
public readonly record struct Kills(int Count, bool Legacy = false, bool Awakened = false, double RaidChance = 0);

/// <summary>
/// A drop the player logged. <paramref name="Order"/> is the order of logging. It breaks ties, and stands in for a
/// missing KC or date.
/// </summary>
public sealed record LoggedDrop(string ItemKey, int Quantity, int? Kc, int Order, DateOnly? On = null);

/// <param name="Completed">How many finished items the player has received.</param>
/// <param name="Progress">Hidden rolls or set pieces collected towards the next one.</param>
/// <param name="StepChance">Current chance per kill of the drop, or of one step for multi-step items.</param>
/// <param name="NoneYetChance">Share of players who would still have none after the same kills.</param>
public sealed record GoalStatus(
    DropGoal Goal, int Completed, int Progress, double StepChance, double Expected, double NoneYetChance)
{
    /// <summary>More kills needed to have the given likelihood of finishing the next one.</summary>
    public int? KillsFor(double likelihood) =>
        LuckCalculator.KillsFor(StepChance, Goal.Steps - Progress, likelihood);
}

/// <param name="DryStreak">Kills since the last unique, or null when the KC of the latest one is unknown.</param>
/// <param name="DryChance">Share of players who would go at least this long without one.</param>
public sealed record ContentLuck(
    int KillCount, int Actual, double Expected, double Percentile, int? DryStreak, double? DryChance, double CurrentChance);

public static class LuckCalculator
{
    public static GoalStatus Goal(
        DropTable table, DropGoal goal, Content content, IReadOnlyList<Kills> kills, IEnumerable<LoggedDrop> drops,
        double currentRaidChance = 0)
    {
        var (completed, progress) = Count(goal, drops);
        var distribution = HitDistribution.From(
            kills.Select(k => new TrialGroup(Chance(content, table, k, goal.Key), k.Count)));
        return new GoalStatus(
            goal, completed, progress,
            Chance(content, table, new Kills(1, RaidChance: currentRaidChance), goal.Key),
            distribution.Expected / goal.Steps,
            distribution.FewerThan(goal.Steps));
    }

    /// <param name="kills">Newest first, so that the dry streak uses the odds of the most recent kills.</param>
    public static ContentLuck Content(
        Content content, IReadOnlyList<Kills> kills, IReadOnlyCollection<LoggedDrop> drops, double currentRaidChance = 0)
    {
        var distribution = HitDistribution.From(LuckGroups(content, kills));
        var actual = Hits(content, drops);
        var killCount = kills.Sum(k => k.Count);
        var streak = DryStreak(content, killCount, drops);
        double? dryChance = streak is { } s
            ? HitDistribution.From(LuckGroups(content, TakeNewest(kills, s))).Exactly(0)
            : null;

        // Tables roll independently, so combine them into the chance of at least one unique.
        var current = new Kills(1, RaidChance: currentRaidChance);
        var currentChance = 1 - content.LuckTables.Aggregate(1.0, (none, t) => none * (1 - Chance(content, t, current)));

        return new ContentLuck(
            killCount, actual, distribution.Expected, distribution.LuckPercentile(actual), streak, dryChance, currentChance);
    }

    /// <summary>Every unique roll the kills gave, for combining luck across content.</summary>
    public static IEnumerable<TrialGroup> LuckGroups(Content content, IEnumerable<Kills> kills) =>
        from k in kills
        from table in content.LuckTables
        select new TrialGroup(Chance(content, table, k), k.Count);

    /// <summary>
    /// Successful unique rolls. A finished vestige counts as three because it always took three, whether or not the
    /// gold rings were logged (they did not exist before June 2025).
    /// </summary>
    public static int Hits(Content content, IReadOnlyCollection<LoggedDrop> drops) =>
        content.LuckTables.SelectMany(t => t.Goals).Sum(goal =>
        {
            var (completed, progress) = Count(goal, drops);
            return completed * goal.Steps + progress;
        });

    public static int? KillsFor(double stepChance, int stepsLeft, double likelihood)
    {
        if (stepsLeft <= 1)
            return Odds.AttemptsFor(stepChance, likelihood);
        if (stepChance <= 0 || likelihood is <= 0 or >= 1)
            return null;

        int low = 0, high = stepsLeft;
        while (Reached(high) < likelihood)
        {
            low = high;
            high *= 2;
        }
        while (high - low > 1)
        {
            var middle = low + (high - low) / 2;
            if (Reached(middle) < likelihood) low = middle; else high = middle;
        }
        return high;

        double Reached(int kills) => HitDistribution.From([new TrialGroup(stepChance, kills)]).AtLeast(stepsLeft);
    }

    private static (int Completed, int Progress) Count(DropGoal goal, IEnumerable<LoggedDrop> drops)
    {
        var relevant = drops.Where(d => goal.LogItems.Any(i => i.Key == d.ItemKey)).ToList();
        switch (goal.Kind)
        {
            case GoalKind.Set:
                var pieces = relevant.Sum(d => d.Quantity);
                return (pieces / goal.Steps, pieces % goal.Steps);

            case GoalKind.Vestige:
                var completed = relevant.Where(d => d.ItemKey == goal.Key).Sum(d => d.Quantity);
                // KC gives the order. If any is missing, the order they were logged in is the best we have.
                var useKc = relevant.All(d => d.Kc is not null);
                var ringsSinceLast = relevant
                    .OrderByDescending(d => useKc ? d.Kc : 0).ThenByDescending(d => d.Order)
                    .TakeWhile(d => d.ItemKey != goal.Key)
                    .Sum(d => d.Quantity);
                return (completed, Math.Min(ringsSinceLast, goal.Steps - 1));

            default:
                return (relevant.Sum(d => d.Quantity), 0);
        }
    }

    private static int? DryStreak(Content content, int killCount, IEnumerable<LoggedDrop> drops)
    {
        var luckItems = content.LuckTables.SelectMany(t => t.Goals).SelectMany(g => g.LogItems).Select(i => i.Key).ToHashSet();
        var uniques = drops.Where(d => luckItems.Contains(d.ItemKey)).ToList();
        if (uniques.Count == 0)
            return killCount;

        var latest = uniques.Where(d => d.Kc is not null).MaxBy(d => (d.Kc, d.Order));
        // A unique without a KC may be the newest one, and then the streak would be a guess.
        if (latest is null || uniques.Any(d => d.Kc is null && IsNewer(d, latest)))
            return null;
        return Math.Max(killCount - latest.Kc!.Value, 0);

        static bool IsNewer(LoggedDrop drop, LoggedDrop than) =>
            drop.On is { } a && than.On is { } b && a != b ? a > b : drop.Order > than.Order;
    }

    private static IEnumerable<Kills> TakeNewest(IEnumerable<Kills> kills, int count)
    {
        foreach (var batch in kills)
        {
            if (count <= 0)
                yield break;
            yield return batch with { Count = Math.Min(batch.Count, count) };
            count -= batch.Count;
        }
    }

    private static double Chance(Content content, DropTable table, Kills kills, string? goalKey = null)
    {
        var period = kills.Legacy ? table.Legacy : table.Current;
        var chance = period.Chance;
        if (table.CountsForLuck)
        {
            if (content.IsRaid) chance *= kills.RaidChance;
            if (kills.Awakened) chance *= content.AwakenedMultiplier;
        }
        return goalKey is null ? chance : chance * period.Shares[goalKey];
    }
}
