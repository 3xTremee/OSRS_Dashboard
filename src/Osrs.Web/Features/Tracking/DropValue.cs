using Osrs.Core.Drops;
using Osrs.Web.Data;

namespace Osrs.Web.Features.Tracking;

public static class DropValue
{
    /// <summary>
    /// What a logged drop is worth: the sale price when known, otherwise today's price. Untradeable parts of another item
    /// have no value of their own; a set piece counts as its share of the finished set.
    /// </summary>
    public static long? Of(Drop drop, Content content, IReadOnlyDictionary<int, long> prices)
    {
        if (drop.SalePrice is { } sold)
            return sold * drop.Quantity;
        if (content.GoalForItem(drop.ItemKey) is not { PriceNote: null } goal || Price(goal, prices) is not { } price)
            return null;
        return price * drop.Quantity / (goal.Kind == GoalKind.Set ? goal.Steps : 1);
    }

    public static long? Price(DropGoal goal, IReadOnlyDictionary<int, long> prices) =>
        goal.PriceItemId is { } id && prices.TryGetValue(id, out var price) ? price : null;

    public static long Total(ContentView view, IReadOnlyDictionary<int, long> prices) =>
        view.Drops.Sum(d => Of(d, view.Content, prices) ?? 0);

    /// <summary>What a purple is worth on average, by how common each one is.</summary>
    public static long AveragePurple(ContentView raid, IReadOnlyDictionary<int, long> prices)
    {
        var shares = raid.Content.Tables[0].Current.Shares;
        return (long)raid.Goals.Sum(g => shares[g.Goal.Key] * (Price(g.Goal, prices) ?? 0));
    }

    /// <summary>What a raid earns the player on average in purples. 0 when the odds or prices aren't known yet.</summary>
    public static long PerRaid(ContentView raid, IReadOnlyDictionary<int, long> prices) =>
        (long)(AveragePurple(raid, prices) * raid.Luck.CurrentChance);
}
