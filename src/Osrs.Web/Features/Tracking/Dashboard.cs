using Osrs.Core.Drops;
using Osrs.Core.Probability;
using Osrs.Web.Data;

namespace Osrs.Web.Features.Tracking;

/// <summary>Everything the pages need, computed once from the database.</summary>
public sealed record Dashboard(
    Settings Settings,
    HiscoreSnapshot? Hiscores,
    IReadOnlyList<ContentView> Contents,
    IReadOnlyDictionary<int, long> Prices,
    IReadOnlyList<SyncState> Sync,
    IReadOnlyList<MegaRareView> MegaRares)
{
    public ContentView? Find(string? slug) => Contents.FirstOrDefault(c => c.Content.Slug == slug);

    /// <summary>Content whose luck can be judged because its history is complete.</summary>
    public IReadOnlyList<ContentView> Judged => [.. Contents.Where(c => c.CanJudge)];

    public AccountLuck? AccountLuck()
    {
        if (Judged.Count == 0)
            return null;
        var distribution = HitDistribution.From(Judged.SelectMany(c => LuckCalculator.LuckGroups(c.Content, c.Kills)));
        var actual = Judged.Sum(c => c.Luck.Actual);
        return new AccountLuck(actual, distribution.Expected, distribution.LuckPercentile(actual));
    }
}

public sealed record AccountLuck(int Actual, double Expected, double Percentile);

/// <param name="ReceivedInLog">Received ones that come from the purple log, so they can't be changed by hand.</param>
public sealed record MegaRareView(MegaRare Item, int Owned, int Received, bool ReceivedInLog, int Kc, long? Price)
{
    /// <summary>How many raids pay for one, or null when either value isn't known.</summary>
    public int? RaidsFor(long perRaid) => Price is { } price && perRaid > 0 ? (int)Math.Ceiling((double)price / perRaid) : null;

    public static IReadOnlyList<MegaRareView> Build(
        IReadOnlyCollection<MegaRareCount> counts, IEnumerable<ContentView> contents, HiscoreSnapshot? hiscores,
        IReadOnlyDictionary<int, long> prices)
    {
        var raid = contents.First(c => c.Content.IsRaid);
        return [.. Catalogue.MegaRares.Select(item =>
        {
            var count = counts.FirstOrDefault(c => c.ItemKey == item.Key);
            var logged = raid.Content.GoalForItem(item.Key) is not null;
            return new MegaRareView(
                item, count?.Owned ?? 0,
                logged ? raid.Drops.Where(d => d.ItemKey == item.Key).Sum(d => d.Quantity) : count?.Received ?? 0,
                logged,
                logged ? raid.Kc : hiscores?.Activities.Where(a => item.HiscoreNames.Contains(a.Name)).Sum(a => a.Score) ?? 0,
                prices.TryGetValue(item.PriceItemId, out var price) ? price : null);
        })];
    }
}

/// <summary>A purple or pet from the raid, in the player's name or a teammate's.</summary>
/// <param name="Drop">The player's own drop, or null for a teammate's purple.</param>
public sealed record Purple(int Id, Drop? Drop, string? ItemKey, bool IsPet, int? Kc, int? TeamSize, DateOnly? Date)
{
    public bool IsMine => Drop is not null;
}

/// <summary>Purples from every raid the player took part in, whoever got them.</summary>
/// <param name="Logged">How many of them are in the log.</param>
/// <param name="Expected">Average for the same raids without deaths.</param>
/// <param name="FairShare">Share the player would get with equal points, 0-1.</param>
public sealed record PurplesSeen(int Total, int Mine, int Logged, double Expected, double Percentile, double FairShare)
{
    /// <summary>The purples from before the log are a number typed from memory.</summary>
    public bool IsEstimate => Total > Logged;
}

public sealed record ContentView(
    Content Content,
    int Kc,
    int HiscoreKc,
    ContentProgress Progress,
    IReadOnlyList<Drop> Drops,
    IReadOnlyList<Kills> Kills,
    ContentLuck Luck,
    IReadOnlyList<GoalStatus> Goals,
    IReadOnlyList<GoalStatus> Pets,
    IReadOnlyList<PastRaids> PastRaids,
    int? UsualTeamSize,
    IReadOnlyList<Purple> Purples,
    PurplesSeen? Seen)
{
    /// <summary>How far a purple's KC can be above the hiscores before it is more likely a typo.</summary>
    public const int MaxKcAhead = 100;

    /// <summary>Completions without a team size. They count as the usual one.</summary>
    public int UnsortedRaids => Content.IsRaid ? Kc - PastRaids.Sum(p => p.Count) : 0;

    /// <summary>How many more raids have a team size than the hiscores and the purple log can explain.</summary>
    public int ExcessRaids =>
        HiscoreKc == 0 ? 0 : Math.Max(PastRaids.Sum(p => p.Count) - KnownRaidKc(HiscoreKc, Purples), 0);

    /// <summary>Luck means something: every past drop is logged and, for raids, the odds are known.</summary>
    public bool CanJudge => Progress.HistoryComplete && Kc > 0 && (!Content.IsRaid || UsualTeamSize is not null);

    public static ContentView Build(
        Content content, HiscoreSnapshot? hiscores, ContentProgress? progress, IEnumerable<Drop> drops,
        IReadOnlyList<TeamPurple> teamPurples, IReadOnlyList<PastRaids> pastRaids, DateOnly today)
    {
        progress ??= new ContentProgress { Slug = content.Slug };
        var hiscoreKc = hiscores?.Activities.FirstOrDefault(a => a.Name == content.HiscoreName)?.Score ?? 0;
        List<Drop> own = [.. drops.Where(d => d.ContentSlug == content.Slug)
            .OrderByDescending(d => d.Kc ?? -1).ThenByDescending(d => d.Id)];
        List<PastRaids> past = content.IsRaid
            ? [.. pastRaids.OrderByDescending(p => p.PeriodStart).ThenBy(p => p.TeamSize)] : [];
        var purples = content.IsRaid ? AllPurples(content, own, teamPurples) : [];
        var usualSize = content.IsRaid ? UsualSize(past, purples) : null;
        var currentChance = usualSize is { } size ? FracturedArchiveRates.PersonalChance(today, size) : 0;

        var raids = content.IsRaid ? RaidBatches(KnownRaidKc(hiscoreKc, purples), past, purples, usualSize, today) : [];
        var kills = content.IsRaid
            ? [.. raids.Select(r => new Kills(r.Count, RaidChance: r.Personal))]
            : BossKills(hiscoreKc + progress.PendingKc, progress);
        var logged = own.Select(d => new LoggedDrop(d.ItemKey, d.Quantity, d.Kc, d.Id, d.ReceivedOn)).ToList();

        var goals = content.Tables
            .SelectMany(t => t.Goals.Select(g => (
                Counts: t.CountsForLuck, Status: LuckCalculator.Goal(t, g, content, kills, logged, currentChance))))
            .ToLookup(x => x.Counts, x => x.Status);

        return new ContentView(
            content, kills.Sum(k => k.Count), hiscoreKc, progress, own, kills,
            LuckCalculator.Content(content, kills, logged, currentChance),
            [.. goals[true]], [.. goals[false]], past, usualSize, purples, CountSeen(progress, purples, raids));
    }

    private static List<Kills> BossKills(int kc, ContentProgress progress)
    {
        var legacy = Math.Min(progress.LegacyKc, kc);
        var awakened = Math.Min(progress.AwakenedKc, kc - legacy);
        return [new(kc - legacy - awakened), new(awakened, Awakened: true), new(legacy, Legacy: true)];
    }

    /// <summary>Newest first. A purple without a date is treated as the oldest.</summary>
    private static List<Purple> AllPurples(Content content, IEnumerable<Drop> own, IEnumerable<TeamPurple> teammates)
    {
        var pets = content.Tables.Where(t => !t.CountsForLuck).SelectMany(t => t.Goals).Select(g => g.Key).ToHashSet();
        return [.. own.Select(d => new Purple(d.Id, d, d.ItemKey, pets.Contains(d.ItemKey), d.Kc, d.TeamSize, d.ReceivedOn))
            .Concat(teammates.Select(p => new Purple(p.Id, null, p.ItemKey, false, p.Kc, p.TeamSize, p.SeenOn)))
            .OrderByDescending(p => p.Date ?? DateOnly.MinValue).ThenByDescending(p => p.Kc ?? 0).ThenByDescending(p => p.Id)];
    }

    /// <summary>The hiscores, or a purple logged since the last sync. A KC far above the hiscores is ignored.</summary>
    private static int KnownRaidKc(int hiscoreKc, IEnumerable<Purple> purples) => purples
        .Select(p => p.Kc ?? 0).Where(kc => hiscoreKc == 0 || kc <= hiscoreKc + MaxKcAhead)
        .Append(hiscoreKc).Max();

    /// <summary>The team size of most raids since the latest rate change, or else of the newest purple.</summary>
    private static int? UsualSize(IReadOnlyList<PastRaids> past, IReadOnlyList<Purple> purples) =>
        past.Where(p => p.Count > 0).OrderByDescending(p => p.PeriodStart).ThenByDescending(p => p.Count)
            .Select(p => (int?)p.TeamSize).FirstOrDefault()
        ?? purples.Select(p => p.TeamSize).FirstOrDefault(s => s is not null);

    /// <summary>Raids that share the same odds.</summary>
    /// <param name="Personal">Chance of a purple in the player's name.</param>
    /// <param name="Team">Chance that anyone gets one.</param>
    private readonly record struct RaidBatch(int Count, double Personal, double Team);

    /// <summary>
    /// Newest first, so that dry streaks use the odds of the latest raids. The totals per team size are the oldest raids.
    /// The ones after that count as the usual team size, except where a purple tells us the size.
    /// </summary>
    private static List<RaidBatch> RaidBatches(
        int kc, IReadOnlyList<PastRaids> past, IReadOnlyList<Purple> purples, int? usualSize, DateOnly today)
    {
        var pastCount = past.Sum(p => p.Count);
        List<RaidBatch> batches = [];
        var next = kc;
        foreach (var purple in purples.Where(p => p.TeamSize is not null && p.Kc > pastCount && p.Kc <= kc)
            .DistinctBy(p => p.Kc).OrderByDescending(p => p.Kc))
        {
            batches.Add(Batch(next - purple.Kc!.Value, today, usualSize));
            batches.Add(Batch(1, purple.Date ?? today, purple.TeamSize));
            next = purple.Kc.Value - 1;
        }
        batches.Add(Batch(Math.Max(next - pastCount, 0), today, usualSize));

        // The order of past raids within a period is unknown, so each period uses its average chance.
        batches.AddRange(past.GroupBy(p => p.PeriodStart).OrderByDescending(g => g.Key)
            .Where(g => g.Sum(p => p.Count) > 0)
            .Select(g => new RaidBatch(
                g.Sum(p => p.Count),
                g.Sum(p => p.Count * FracturedArchiveRates.PersonalChance(p.PeriodStart, p.TeamSize)) / g.Sum(p => p.Count),
                g.Sum(p => p.Count * FracturedArchiveRates.TeamChance(p.PeriodStart, p.TeamSize)) / g.Sum(p => p.Count))));
        return batches;

        static RaidBatch Batch(int count, DateOnly date, int? size) => size is { } s
            ? new(count, FracturedArchiveRates.PersonalChance(date, s), FracturedArchiveRates.TeamChance(date, s))
            : new(count, 0, 0);
    }

    private static PurplesSeen? CountSeen(
        ContentProgress progress, IReadOnlyList<Purple> purples, IReadOnlyList<RaidBatch> raids)
    {
        if (progress.EarlierTeamPurples is not { } earlier)
            return null;
        var mine = purples.Where(p => p.IsMine && !p.IsPet).Sum(p => p.Drop!.Quantity);
        var logged = mine + purples.Count(p => !p.IsMine);
        var distribution = HitDistribution.From(raids.Select(r => new TrialGroup(r.Team, r.Count)));
        return new PurplesSeen(
            logged + earlier, mine, logged, distribution.Expected, distribution.LuckPercentile(logged + earlier),
            distribution.Expected > 0 ? raids.Sum(r => r.Count * r.Personal) / distribution.Expected : 0);
    }
}
