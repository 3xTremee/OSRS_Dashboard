using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Osrs.Core.Drops;
using Osrs.Core.Sync;
using Osrs.Web.Data;

namespace Osrs.Web.Features.Sync;

public sealed record SyncResult(string Source, bool Success, string Message);

/// <summary>The only place that calls external services. Calls run one at a time and only when the policy allows them.</summary>
public sealed class SyncService(
    IDbContextFactory<CompanionDb> databases,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<SyncService> log)
{
    public const string Hiscores = "Hiscores";
    public const string Prices = "Prices";

    public static readonly SyncPolicy HiscoresPolicy = new(TimeSpan.FromHours(24), TimeSpan.FromMinutes(2));
    public static readonly SyncPolicy PricesPolicy = new(TimeSpan.FromHours(24), TimeSpan.FromMinutes(5));

    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <summary>Raised after every sync attempt, so open pages show new data or what went wrong.</summary>
    public event Action? Changed;

    public async Task<IReadOnlyList<SyncResult>> SyncAsync(bool manual, CancellationToken cancel = default)
    {
        await _oneAtATime.WaitAsync(cancel);
        try
        {
            List<SyncResult> results = [];
            await RunAsync(Hiscores, HiscoresPolicy, manual, SaveHiscoresAsync, results, cancel);
            await RunAsync(Prices, PricesPolicy, manual, SavePricesAsync, results, cancel);
            if (results.Count > 0)
                Changed?.Invoke();
            return results;
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private async Task RunAsync(
        string source, SyncPolicy policy, bool manual,
        Func<CompanionDb, IServiceProvider, DateTimeOffset, CancellationToken, Task> sync,
        List<SyncResult> results, CancellationToken cancel)
    {
        await using var db = await databases.CreateDbContextAsync(cancel);
        if (source == Hiscores && await db.Settings.AllAsync(s => s.PlayerName == null, cancel))
            return;

        var now = clock.GetUtcNow();
        var state = await db.SyncStates.FindAsync([source], cancel);
        if (state is null)
            db.SyncStates.Add(state = new SyncState { Source = source });

        var history = new SyncHistory(state.LastAttempt, state.LastSuccess, state.BlockedUntil, state.Failures);
        if (manual && !policy.ManualAllowed(history, now))
        {
            var wait = policy.ManualAllowedAt(history) - now;
            log.LogInformation("{Source} sync skipped, next one possible in {Wait}", source, Describe(wait));
            results.Add(new(source, false, $"{source}: next sync possible in {Describe(wait)}."));
            return;
        }
        if (!manual && !policy.AutomaticDue(history, now))
            return;

        // Saved before the call, so that a crash or restart cannot skip the cooldown.
        state.LastAttempt = now;
        await db.SaveChangesAsync(cancel);

        log.LogInformation("{Source} sync started ({Trigger})", source, manual ? "Sync now" : "automatic");
        var timer = Stopwatch.StartNew();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await sync(db, scope.ServiceProvider, now, cancel);
            state.LastSuccess = now;
            state.BlockedUntil = null;
            state.Failures = 0;
            state.LastError = null;
            await db.SaveChangesAsync(cancel);
            log.LogInformation("{Source} sync done in {Elapsed} ms", source, timer.ElapsedMilliseconds);
            results.Add(new(source, true, $"{source} updated."));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Anything that goes wrong counts as a failure, or a problem while saving would skip the back-off.
            var api = e as ExternalApiException;
            if (api is null)
                log.LogError(e, "{Source} sync failed after {Elapsed} ms", source, timer.ElapsedMilliseconds);
            else
                // Our own exception says where it happened already. The cause, if any, is what helps.
                log.LogWarning(api.InnerException, "{Source} sync failed after {Elapsed} ms: {Problem} Answer: {Detail}",
                    source, timer.ElapsedMilliseconds, api.Message, api.Detail ?? "none");
            var message = api?.Message ?? $"{source} couldn't be saved. The details are in the app's window.";

            // A fresh context, because this one may still hold the data that couldn't be saved.
            await using var clean = await databases.CreateDbContextAsync(cancel);
            var failed = await clean.SyncStates.SingleAsync(s => s.Source == source, cancel);
            failed.Failures++;
            failed.LastError = message;
            failed.BlockedUntil = api?.BlockFor is { } wait ? now + wait : null;
            await clean.SaveChangesAsync(cancel);
            results.Add(new(source, false, message));
        }
    }

    private static async Task SaveHiscoresAsync(
        CompanionDb db, IServiceProvider services, DateTimeOffset now, CancellationToken cancel)
    {
        var player = (await db.Settings.SingleAsync(cancel)).PlayerName!;
        var result = await services.GetRequiredService<IHiscoresClient>().GetAsync(player, cancel);

        var previous = await db.HiscoreSnapshots.AsNoTracking().Include(s => s.Activities)
            .Where(s => s.PlayerName == player).OrderByDescending(s => s.TakenAt).FirstOrDefaultAsync(cancel);

        db.HiscoreSnapshots.Add(new HiscoreSnapshot
        {
            PlayerName = player,
            TakenAt = now,
            Skills = [.. result.Skills.Select(s => new SkillEntry
                { Name = s.Name, Level = s.Level, Xp = Math.Max(s.Xp, 0), Rank = s.Rank > 0 ? s.Rank : null })],
            Activities = [.. result.Activities.Select(a => new ActivityEntry
                { Name = a.Name, Score = Math.Max(a.Score, 0), Rank = a.Rank > 0 ? a.Rank : null })]
        });

        // Kills added by hand are now (partly) included in the official count, so don't count them twice.
        foreach (var progress in await db.Progress.Where(p => p.PendingKc > 0).ToListAsync(cancel))
        {
            var name = Catalogue.Find(progress.Slug)?.HiscoreName;
            var before = previous?.Activities.FirstOrDefault(a => a.Name == name)?.Score ?? 0;
            var after = Math.Max(result.Activities.FirstOrDefault(a => a.Name == name)?.Score ?? 0, 0);
            progress.PendingKc = StillPending(progress.PendingKc, before, after);
            progress.PendingAwakenedKc = Math.Min(progress.PendingAwakenedKc, progress.PendingKc);
        }
    }

    /// <summary>Hand-added kills that the official count does not include yet.</summary>
    public static int StillPending(int pending, int before, int after) =>
        Math.Max(pending - Math.Max(after - before, 0), 0);

    private static async Task SavePricesAsync(
        CompanionDb db, IServiceProvider services, DateTimeOffset now, CancellationToken cancel)
    {
        var prices = await services.GetRequiredService<IPricesClient>().GetAsync(Catalogue.PricedItemIds, cancel);
        db.ItemPrices.AddRange(prices.Select(p =>
            new ItemPrice { ItemId = p.Key, TakenAt = now, High = p.Value.High, Low = p.Value.Low }));
    }

    private static string Describe(TimeSpan wait) =>
        wait.TotalMinutes < 1 ? $"{Math.Ceiling(wait.TotalSeconds)} seconds"
        : wait.TotalHours < 1 ? $"{Math.Ceiling(wait.TotalMinutes)} min"
        : $"{Math.Ceiling(wait.TotalHours)} hours";
}

/// <summary>Syncs at startup when data is stale, then checks regularly whether a daily sync is due.</summary>
public sealed class SyncWorker(SyncService sync, ILogger<SyncWorker> log) : BackgroundService
{
    private static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        using var timer = new PeriodicTimer(CheckEvery);
        do
        {
            try
            {
                await sync.SyncAsync(manual: false, stopping);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogError(e, "Automatic sync failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stopping));
    }
}
