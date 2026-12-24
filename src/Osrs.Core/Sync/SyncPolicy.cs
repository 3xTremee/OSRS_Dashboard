namespace Osrs.Core.Sync;

/// <param name="BlockedUntil">Set when the service refused us or asked us to slow down.</param>
public sealed record SyncHistory(
    DateTimeOffset? LastAttempt, DateTimeOffset? LastSuccess, DateTimeOffset? BlockedUntil, int Failures);

/// <summary>Decides when an external service may be called, so the site stays a polite guest.</summary>
public sealed record SyncPolicy(TimeSpan Refresh, TimeSpan Cooldown)
{
    private static readonly TimeSpan FirstRetry = TimeSpan.FromHours(1);
    private static readonly TimeSpan LongestRetry = TimeSpan.FromHours(24);

    /// <summary>How long to stay away when a service refuses access without naming a time.</summary>
    public static readonly TimeSpan DefaultBlock = TimeSpan.FromHours(1);

    /// <summary>Earliest moment a click on "Sync now" may call the service.</summary>
    public DateTimeOffset ManualAllowedAt(SyncHistory history)
    {
        var afterCooldown = history.LastAttempt + Cooldown ?? DateTimeOffset.MinValue;
        return history.BlockedUntil is { } blocked && blocked > afterCooldown ? blocked : afterCooldown;
    }

    public bool ManualAllowed(SyncHistory history, DateTimeOffset now) => now >= ManualAllowedAt(history);

    /// <summary>Automatic syncs run when data is stale and back off after repeated failures: 1h, 2h, 4h... up to a day.</summary>
    public bool AutomaticDue(SyncHistory history, DateTimeOffset now)
    {
        if (!ManualAllowed(history, now))
            return false;
        if (history.LastSuccess is { } success && now - success < Refresh)
            return false;
        if (history.Failures == 0 || history.LastAttempt is not { } attempt)
            return true;

        var wait = FirstRetry * Math.Pow(2, Math.Min(history.Failures - 1, 10));
        return now - attempt >= (wait < LongestRetry ? wait : LongestRetry);
    }
}
