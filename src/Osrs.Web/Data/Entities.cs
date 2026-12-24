using System.ComponentModel.DataAnnotations;

namespace Osrs.Web.Data;

public class Settings
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;
    [MaxLength(12)] public string? PlayerName { get; set; }
    [MaxLength(50)] public string? CurrentGrind { get; set; }
}

/// <summary>One successful hiscores sync.</summary>
public class HiscoreSnapshot
{
    public int Id { get; set; }
    [MaxLength(12)] public required string PlayerName { get; set; }
    public DateTimeOffset TakenAt { get; set; }
    public List<SkillEntry> Skills { get; set; } = [];
    public List<ActivityEntry> Activities { get; set; } = [];
}

public class SkillEntry
{
    public int Id { get; set; }
    public int SnapshotId { get; set; }
    [MaxLength(50)] public required string Name { get; set; }
    public int Level { get; set; }
    public long Xp { get; set; }
    public int? Rank { get; set; }
}

/// <summary>Boss KC, raid completions and other hiscore activities.</summary>
public class ActivityEntry
{
    public int Id { get; set; }
    public int SnapshotId { get; set; }
    [MaxLength(80)] public required string Name { get; set; }
    public int Score { get; set; }
    public int? Rank { get; set; }
}

public class ItemPrice
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public DateTimeOffset TakenAt { get; set; }
    public long? High { get; set; }
    public long? Low { get; set; }
}

/// <summary>When each external service was last called, kept in the database so a restart cannot skip a cooldown.</summary>
public class SyncState
{
    [Key, MaxLength(20)] public required string Source { get; set; }
    public DateTimeOffset? LastAttempt { get; set; }
    public DateTimeOffset? LastSuccess { get; set; }
    public DateTimeOffset? BlockedUntil { get; set; }
    public int Failures { get; set; }
    [MaxLength(300)] public string? LastError { get; set; }
}

/// <summary>What the hiscores cannot tell us about one boss or raid.</summary>
public class ContentProgress
{
    [Key, MaxLength(50)] public required string Slug { get; set; }
    /// <summary>Kills added by hand since the last hiscores sync.</summary>
    public int PendingKc { get; set; }
    /// <summary>How many of the pending kills were awakened.</summary>
    public int PendingAwakenedKc { get; set; }
    /// <summary>Kills made before the latest drop rate change.</summary>
    public int LegacyKc { get; set; }
    public int AwakenedKc { get; set; }
    /// <summary>The player has logged every past unique, so luck can be judged.</summary>
    public bool HistoryComplete { get; set; }
    /// <summary>Teammates' purples seen before logging them here. Null until the player has entered a total.</summary>
    public int? EarlierTeamPurples { get; set; }
    [MaxLength(4000)] public string? Notes { get; set; }
}

public class Drop
{
    public int Id { get; set; }
    [MaxLength(50)] public required string ContentSlug { get; set; }
    [MaxLength(60)] public required string ItemKey { get; set; }
    public int Quantity { get; set; } = 1;
    public int? Kc { get; set; }
    public DateOnly? ReceivedOn { get; set; }
    /// <summary>What the player sold it for, per item.</summary>
    public long? SalePrice { get; set; }
    /// <summary>Only for raids.</summary>
    public int? TeamSize { get; set; }
}

/// <summary>A purple in a teammate's name. Everything except its existence is optional, for a quick +1.</summary>
public class TeamPurple
{
    public int Id { get; set; }
    [MaxLength(60)] public string? ItemKey { get; set; }
    public int? Kc { get; set; }
    public int? TeamSize { get; set; }
    public DateOnly? SeenOn { get; set; }
}

/// <summary>What the player has of one mega rare. Owned can differ from received: they are bought and sold.</summary>
public class MegaRareCount
{
    [Key, MaxLength(60)] public required string ItemKey { get; set; }
    public int Owned { get; set; }
    public int Received { get; set; }
}

/// <summary>Raid completions per team size, entered as totals.</summary>
public class PastRaids
{
    public int Id { get; set; }
    /// <summary>First day of the drop rate period.</summary>
    public DateOnly PeriodStart { get; set; }
    public int TeamSize { get; set; }
    public int Count { get; set; }
}
