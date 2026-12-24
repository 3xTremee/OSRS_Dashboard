using Osrs.Web.Components.Shared;
using Osrs.Web.Features.Tracking;

namespace Osrs.Web.Features.Luck;

/// <summary>Turns luck numbers into words: honest stats with a wink, never a roast.</summary>
public static class LuckText
{
    public static string Verdict(double percentile) => percentile switch
    {
        >= 0.95 => "Absolutely spooned",
        >= 0.75 => "Running hot",
        >= 0.6 => "A little lucky",
        > 0.4 => "Right on rate",
        > 0.25 => "A little behind",
        > 0.05 => "Dry",
        _ => "Desert dry"
    };

    public static string LuckierThan(double percentile) => $"Luckier than {Fmt.Percent(percentile)} of players";

    public static string DryQuip(double dryChance) => dryChance switch
    {
        > 0.75 => "Barely warmed up.",
        > 0.5 => "Nothing unusual yet.",
        > 0.25 => "Past the halfway mark. Any chest now.",
        > 0.1 => "Officially dry, but in decent company.",
        > 0.02 => "This is a story you'll tell later.",
        _ => "Statistically impressive. Not in the fun way."
    };

    /// <summary>One line about the account that changes daily.</summary>
    public static string? FunFact(Dashboard dashboard, DateOnly today)
    {
        List<string> facts = [];
        foreach (var c in dashboard.Judged)
        {
            var name = c.Content.Name;
            if (c.Luck.Expected >= 1)
                facts.Add($"You've done enough {name} for {c.Luck.Expected:0.0} unique rolls. You have {c.Luck.Actual}.");
            if (c.Luck is { DryStreak: > 0, DryChance: { } dry })
                facts.Add($"{Fmt.Percent(dry)} of players would also be {c.Luck.DryStreak:N0} dry at {name}.");
        }

        foreach (var c in dashboard.Contents)
            foreach (var pet in c.Pets.Where(p => p.Completed == 0 && c.Kc >= 100))
                facts.Add($"{Fmt.Percent(1 - pet.NoneYetChance)} of players would have {pet.Goal.Name} by your {c.Kc:N0} {c.Content.Name} KC.");

        return facts.Count == 0 ? null : facts[today.DayNumber % facts.Count];
    }
}
