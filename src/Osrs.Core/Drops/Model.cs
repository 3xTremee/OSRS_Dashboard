namespace Osrs.Core.Drops;

public enum GoalKind
{
    /// <summary>One drop completes it.</summary>
    Single,
    /// <summary>Takes three hidden rolls. Gold rings mark the first two; the third drops the item itself.</summary>
    Vestige,
    /// <summary>Different pieces that never duplicate until the set is complete.</summary>
    Set
}

/// <summary>Something the player can log.</summary>
public sealed record LogItem(string Key, string Name);

/// <summary>
/// An item to collect. <paramref name="PriceItemId"/> is the Grand Exchange id used for its value. For untradeable
/// parts it is the finished item, and <paramref name="PriceNote"/> says so.
/// </summary>
public sealed record DropGoal(
    string Key,
    string Name,
    GoalKind Kind,
    IReadOnlyList<LogItem> LogItems,
    int? PriceItemId = null,
    string? PriceNote = null)
{
    public int Steps => Kind == GoalKind.Single ? 1 : 3;

    public static DropGoal Single(string key, string name, int? priceId = null, string? priceNote = null) =>
        new(key, name, GoalKind.Single, [new LogItem(key, name)], priceId, priceNote);
}

/// <param name="PriceItemId">Grand Exchange id. Charged weapons are only traded uncharged.</param>
/// <param name="HiscoreNames">Every hiscores entry of the raid, such as its harder mode.</param>
public sealed record MegaRare(string Key, string Name, int PriceItemId, string Raid, IReadOnlyList<string> HiscoreNames);

/// <summary>Drop rate of a table from a given date, with each goal's share of the table.</summary>
public sealed record RatePeriod(DateOnly Since, double Chance, IReadOnlyDictionary<string, double> Shares);

/// <summary>One roll per kill. A boss can have several independent tables.</summary>
public sealed record DropTable(
    string Name, IReadOnlyList<DropGoal> Goals, IReadOnlyList<RatePeriod> Periods, bool CountsForLuck = true)
{
    public RatePeriod Current => Periods[^1];

    /// <summary>Rate before the most recent change, used for kills the player marks as older.</summary>
    public RatePeriod Legacy => Periods.Count > 1 ? Periods[^2] : Periods[^1];
}

public sealed record Content(
    string Slug,
    string Name,
    string HiscoreName,
    IReadOnlyList<DropTable> Tables,
    string WikiUrl,
    string? RateNote = null,
    bool IsRaid = false,
    int AwakenedMultiplier = 1,
    IReadOnlyList<int>? KcMilestones = null)
{
    public bool HasAwakened => AwakenedMultiplier > 1;

    /// <summary>Date of the latest rate change when older kills used different rates.</summary>
    public DateOnly? RateChangedOn =>
        IsRaid ? null : Tables.Where(t => t.Periods.Count > 1).Select(t => (DateOnly?)t.Current.Since).Max();

    public IEnumerable<DropTable> LuckTables => Tables.Where(t => t.CountsForLuck);

    public IEnumerable<LogItem> LogItems => Tables.SelectMany(t => t.Goals).SelectMany(g => g.LogItems);

    public DropGoal? GoalForItem(string itemKey) =>
        Tables.SelectMany(t => t.Goals).FirstOrDefault(g => g.LogItems.Any(i => i.Key == itemKey));
}
