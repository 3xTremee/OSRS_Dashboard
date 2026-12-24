using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Osrs.Core.Drops;
using Osrs.Web.Data;
using Osrs.Web.Features.Sync;

namespace Osrs.Web.Features.Tracking;

/// <summary>A problem with what the player entered. The message is shown as it is.</summary>
public sealed class InvalidEntryException(string message) : Exception(message);

public sealed record NewDrop(string ContentSlug, string ItemKey, int Quantity, int? Kc, DateOnly? ReceivedOn, long? SalePrice);

/// <param name="ItemKey">Required for the player's own purple.</param>
public sealed record NewPurple(bool IsMine, string? ItemKey, int? Kc, int? TeamSize, DateOnly? Date);

/// <summary>Reads and changes what the player tracks.</summary>
public sealed partial class TrackingService(
    IDbContextFactory<CompanionDb> databases, TimeProvider clock, ILogger<TrackingService> log)
{
    public DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public async Task<Dashboard> LoadAsync()
    {
        await using var db = await databases.CreateDbContextAsync();
        var settings = await db.Settings.AsNoTracking().SingleOrDefaultAsync() ?? new Settings();
        var hiscores = await db.HiscoreSnapshots.AsNoTracking().AsSplitQuery()
            .Include(s => s.Skills.OrderBy(x => x.Id)).Include(s => s.Activities)
            .Where(s => s.PlayerName == settings.PlayerName)
            .OrderByDescending(s => s.TakenAt).ThenByDescending(s => s.Id).FirstOrDefaultAsync();
        var progress = await db.Progress.AsNoTracking().ToDictionaryAsync(p => p.Slug);
        var drops = await db.Drops.AsNoTracking().ToListAsync();
        var teamPurples = await db.TeamPurples.AsNoTracking().ToListAsync();
        var past = await db.PastRaids.AsNoTracking().ToListAsync();
        var prices = await db.ItemPrices.AsNoTracking()
            .GroupBy(p => p.ItemId).Select(g => g.OrderByDescending(p => p.TakenAt).First()).ToListAsync();

        var priceByItem = prices.Select(p => (p.ItemId, Price: MidPrice(p))).Where(p => p.Price is not null)
            .ToDictionary(p => p.ItemId, p => p.Price!.Value);
        List<ContentView> contents = [.. Catalogue.All.Select(c =>
            ContentView.Build(c, hiscores, progress.GetValueOrDefault(c.Slug), drops, teamPurples, past, Today))];

        return new Dashboard(
            settings, hiscores, contents, priceByItem, await db.SyncStates.AsNoTracking().ToListAsync(),
            MegaRareView.Build(await db.MegaRares.AsNoTracking().ToListAsync(), contents, hiscores, priceByItem));
    }

    public async Task SetPlayerAsync(string name)
    {
        name = name.Trim();
        if (!PlayerName().IsMatch(name))
            throw new InvalidEntryException("A player name has 1-12 letters, numbers, spaces, hyphens or underscores.");

        await using var db = await databases.CreateDbContextAsync();
        var settings = await db.Settings.SingleOrDefaultAsync();
        if (settings is null)
            db.Settings.Add(settings = new Settings());
        if (settings.PlayerName == name)
            return;
        settings.PlayerName = name;

        // The last success was for another player, so let the next automatic check sync. The cooldown still applies.
        if (await db.SyncStates.FindAsync(SyncService.Hiscores) is { } sync)
            (sync.LastSuccess, sync.Failures, sync.LastError) = (null, 0, null);
        await db.SaveChangesAsync();
        log.LogInformation("Player name changed");
    }

    public Task SetCurrentGrindAsync(string slug)
    {
        Require(slug);
        return ChangeSettingsAsync($"current grind is {slug}", s => s.CurrentGrind = slug);
    }

    public Task AddKillAsync(string slug, bool awakened = false) =>
        ChangeProgressAsync(slug, awakened ? "+1 awakened KC" : "+1 KC", p =>
    {
        p.PendingKc++;
        if (!awakened)
            return;
        p.AwakenedKc++;
        p.PendingAwakenedKc++;
    });

    /// <summary>Takes back a kill added by hand. Does nothing when the hiscores already include it.</summary>
    public Task RemoveKillAsync(string slug, bool awakened = false) =>
        ChangeProgressAsync(slug, awakened ? "awakened KC undone" : "KC undone", p =>
    {
        if (awakened ? p.PendingAwakenedKc == 0 : p.PendingKc <= p.PendingAwakenedKc)
            return;
        p.PendingKc--;
        if (!awakened)
            return;
        p.PendingAwakenedKc--;
        p.AwakenedKc = Math.Max(p.AwakenedKc - 1, 0);
    });

    public Task SetHistoryAsync(string slug, int legacyKc, int awakenedKc, bool complete, int currentKc)
    {
        if (legacyKc < 0 || awakenedKc < 0)
            throw new InvalidEntryException("KC can't be negative.");
        if ((long)legacyKc + awakenedKc > currentKc)
            throw new InvalidEntryException($"That's more than your current {currentKc:N0} KC.");
        var what = $"history set to {legacyKc} older KC, {awakenedKc} awakened KC, {(complete ? "complete" : "not complete")}";
        return ChangeProgressAsync(slug, what, p =>
        {
            p.LegacyKc = legacyKc;
            p.AwakenedKc = awakenedKc;
            p.HistoryComplete = complete;
        });
    }

    public Task SetNotesAsync(string slug, string? notes)
    {
        if (notes?.Length > 4000)
            throw new InvalidEntryException("Notes can be up to 4,000 characters.");
        return ChangeProgressAsync(slug, "notes changed", p => p.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes);
    }

    /// <param name="currentKc">The highest KC the drop can have.</param>
    public async Task AddDropAsync(NewDrop drop, int currentKc)
    {
        var content = Require(drop.ContentSlug);
        RequireItem(content, drop.ItemKey);
        if (drop.Quantity is < 1 or > 999)
            throw new InvalidEntryException("Quantity must be between 1 and 999.");
        if (drop.Kc is < 0)
            throw new InvalidEntryException("KC can't be negative.");
        if (drop.Kc > currentKc)
            throw new InvalidEntryException($"That KC is higher than your current {currentKc:N0}. Sync or add the kills first.");
        if (drop.SalePrice is < 0)
            throw new InvalidEntryException("A sale price can't be negative.");
        if (drop.ReceivedOn > Today)
            throw new InvalidEntryException("The date is in the future.");

        await using var db = await databases.CreateDbContextAsync();
        db.Drops.Add(new Drop
        {
            ContentSlug = drop.ContentSlug, ItemKey = drop.ItemKey, Quantity = drop.Quantity,
            Kc = drop.Kc, ReceivedOn = drop.ReceivedOn, SalePrice = drop.SalePrice
        });
        await db.SaveChangesAsync();
        log.LogInformation("{Content}: logged {Quantity} x {Item} at KC {Kc}", drop.ContentSlug, drop.Quantity, drop.ItemKey, drop.Kc);
    }

    public async Task DeleteDropAsync(int id)
    {
        await using var db = await databases.CreateDbContextAsync();
        var deleted = await db.Drops.Where(d => d.Id == id).ExecuteDeleteAsync();
        log.LogInformation("Deleted drop {Id} ({Rows} rows)", id, deleted);
    }

    /// <summary>Records what a drop sold for, or goes back to today's price when null.</summary>
    public async Task SetSalePriceAsync(int id, long? price)
    {
        if (price is < 0)
            throw new InvalidEntryException("A sale price can't be negative.");
        await using var db = await databases.CreateDbContextAsync();
        await db.Drops.Where(d => d.Id == id).ExecuteUpdateAsync(s => s.SetProperty(d => d.SalePrice, price));
        log.LogInformation("Sale price of drop {Id} set to {Price}", id, price);
    }

    /// <summary>Logs a purple (or the player's pet) from The Fractured Archive.</summary>
    /// <param name="hiscoreKc">Completions at the last sync. A purple after that raises the KC.</param>
    public async Task AddPurpleAsync(NewPurple purple, int hiscoreKc)
    {
        var raid = Catalogue.FracturedArchive;
        if (purple.IsMine && purple.ItemKey is null)
            throw new InvalidEntryException("Pick which purple you got.");
        if (purple.ItemKey is not null)
            RequireItem(raid, purple.ItemKey);
        var isPet = purple.ItemKey is not null && !IsUnique(raid, purple.ItemKey);
        if (isPet && !purple.IsMine)
            throw new InvalidEntryException("Only your own pet can be logged.");
        if (purple is { IsMine: false, TeamSize: 1 })
            throw new InvalidEntryException("A solo raid has no teammate to steal your purple.");
        if (purple.Date > Today)
            throw new InvalidEntryException("The date is in the future.");
        if (purple.Date < FracturedArchiveRates.Periods[0].Since)
            throw new InvalidEntryException("The Fractured Archive wasn't released yet on that date.");
        CheckRaid(purple.Kc, purple.TeamSize, hiscoreKc);

        await using var db = await databases.CreateDbContextAsync();
        if (!isPet)
            await RequireFreeKcAsync(db, purple.Kc);
        if (purple.IsMine)
            db.Drops.Add(new Drop
            {
                ContentSlug = raid.Slug, ItemKey = purple.ItemKey!, Kc = purple.Kc, TeamSize = purple.TeamSize,
                ReceivedOn = purple.Date
            });
        else
            db.TeamPurples.Add(new TeamPurple
                { ItemKey = purple.ItemKey, Kc = purple.Kc, TeamSize = purple.TeamSize, SeenOn = purple.Date });
        await db.SaveChangesAsync();
        log.LogInformation("Logged {Whose} purple {Item} at KC {Kc}, team of {TeamSize}",
            Whose(purple.IsMine), purple.ItemKey ?? "unknown", purple.Kc, purple.TeamSize);
    }

    /// <summary>Changes the KC and team size of a logged purple.</summary>
    public async Task SetPurpleDetailsAsync(Purple purple, int? kc, int? teamSize, int hiscoreKc)
    {
        if (!purple.IsMine && teamSize == 1)
            throw new InvalidEntryException("A solo raid has no teammate to steal your purple.");
        CheckRaid(kc, teamSize, hiscoreKc);
        await using var db = await databases.CreateDbContextAsync();
        if (!purple.IsPet)
            await RequireFreeKcAsync(db, kc, except: purple);
        if (purple.IsMine)
            await db.Drops.Where(d => d.Id == purple.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Kc, kc).SetProperty(d => d.TeamSize, teamSize));
        else
            await db.TeamPurples.Where(p => p.Id == purple.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Kc, kc).SetProperty(p => p.TeamSize, teamSize));
        log.LogInformation("Changed {Whose} purple {Id} to KC {Kc}, team of {TeamSize}", Whose(purple.IsMine), purple.Id, kc, teamSize);
    }

    public async Task DeletePurpleAsync(Purple purple)
    {
        await using var db = await databases.CreateDbContextAsync();
        var deleted = purple.IsMine
            ? await db.Drops.Where(d => d.Id == purple.Id).ExecuteDeleteAsync()
            : await db.TeamPurples.Where(p => p.Id == purple.Id).ExecuteDeleteAsync();
        log.LogInformation("Deleted {Whose} purple {Id} ({Rows} rows)", Whose(purple.IsMine), purple.Id, deleted);
    }

    /// <summary>Sets how many purples the player has seen in total, their own included.</summary>
    /// <param name="logged">How many of them are in the log.</param>
    public Task SetPurplesSeenAsync(int total, int logged, int kc)
    {
        if (total < logged)
            throw new InvalidEntryException($"You've already logged {logged:N0} purples, so the total can't be lower.");
        if (total > kc)
            throw new InvalidEntryException($"A raid gives at most one purple, and you have {kc:N0} completions.");
        return ChangeProgressAsync(Catalogue.FracturedArchiveSlug, $"purples seen set to {total}", p => p.EarlierTeamPurples = total - logged);
    }

    /// <summary>Adds to or subtracts from the number of a mega rare the player owns or has received.</summary>
    public async Task ChangeMegaRareAsync(string itemKey, int owned = 0, int received = 0)
    {
        if (Catalogue.MegaRares.All(m => m.Key != itemKey))
            throw new InvalidEntryException("That isn't a mega rare.");
        await using var db = await databases.CreateDbContextAsync();
        var count = await db.MegaRares.FindAsync(itemKey);
        if (count is null)
            db.MegaRares.Add(count = new MegaRareCount { ItemKey = itemKey });
        count.Owned = Math.Clamp(count.Owned + owned, 0, 999);
        count.Received = Math.Clamp(count.Received + received, 0, 999);
        await db.SaveChangesAsync();
        log.LogInformation("{Item}: {Owned} owned, {Received} received", itemKey, count.Owned, count.Received);
    }

    private static void CheckRaid(int? kc, int? teamSize, int hiscoreKc)
    {
        if (kc is < 1 or > 100_000)
            throw new InvalidEntryException("KC must be between 1 and 100,000.");
        if (hiscoreKc > 0 && kc > hiscoreKc + ContentView.MaxKcAhead)
            throw new InvalidEntryException(
                $"That's more than {ContentView.MaxKcAhead} above your last synced KC ({hiscoreKc:N0}). Sync first, or check the number.");
        if (teamSize is < 1 or > FracturedArchiveRates.MaxTeamSize)
            throw new InvalidEntryException($"Team size must be 1-{FracturedArchiveRates.MaxTeamSize}.");
    }

    /// <summary>A raid gives at most one purple, so the same KC twice is a mistake.</summary>
    private static async Task RequireFreeKcAsync(CompanionDb db, int? kc, Purple? except = null)
    {
        if (kc is null)
            return;
        var ownId = except is { IsMine: true } ? except.Id : 0;
        var teamId = except is { IsMine: false } ? except.Id : 0;
        var own = await db.Drops.Where(d => d.ContentSlug == Catalogue.FracturedArchiveSlug && d.Kc == kc && d.Id != ownId)
            .Select(d => d.ItemKey).ToListAsync();
        if (own.Any(key => IsUnique(Catalogue.FracturedArchive, key))
            || await db.TeamPurples.AnyAsync(p => p.Kc == kc && p.Id != teamId))
            throw new InvalidEntryException($"You've already logged a purple at {kc:N0} KC.");
    }

    /// <summary>Replaces the raid totals per team size.</summary>
    public async Task SetPastRaidsAsync(IReadOnlyCollection<PastRaids> totals)
    {
        if (totals.Any(t => t.Count is < 0 or > 100_000))
            throw new InvalidEntryException("Raid counts must be between 0 and 100,000.");

        await using var db = await databases.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.PastRaids.ExecuteDeleteAsync();
        db.PastRaids.AddRange(totals.Where(t => t.Count > 0).Select(t =>
            new PastRaids { PeriodStart = t.PeriodStart, TeamSize = t.TeamSize, Count = t.Count }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        log.LogInformation("Raids per team size saved, {Total} in total", totals.Sum(t => t.Count));
    }

    private async Task ChangeSettingsAsync(string what, Action<Settings> change)
    {
        await using var db = await databases.CreateDbContextAsync();
        var settings = await db.Settings.SingleOrDefaultAsync();
        if (settings is null)
            db.Settings.Add(settings = new Settings());
        change(settings);
        if (await db.SaveChangesAsync() > 0)
            log.LogInformation("Settings: {Change}", what);
    }

    private async Task ChangeProgressAsync(string slug, string what, Action<ContentProgress> change)
    {
        Require(slug);
        await using var db = await databases.CreateDbContextAsync();
        var progress = await db.Progress.FindAsync(slug);
        if (progress is null)
            db.Progress.Add(progress = new ContentProgress { Slug = slug });
        change(progress);
        if (await db.SaveChangesAsync() > 0)
            log.LogInformation("{Content}: {Change}", slug, what);
    }

    private static string Whose(bool isMine) => isMine ? "own" : "teammate's";

    private static Content Require(string slug) =>
        Catalogue.Find(slug) ?? throw new InvalidEntryException("That boss isn't tracked.");

    private static void RequireItem(Content content, string itemKey)
    {
        if (content.GoalForItem(itemKey) is null)
            throw new InvalidEntryException($"{content.Name} doesn't drop that item.");
    }

    private static bool IsUnique(Content content, string itemKey) =>
        content.LuckTables.SelectMany(t => t.Goals).Any(g => g.LogItems.Any(i => i.Key == itemKey));

    private static long? MidPrice(ItemPrice price) => (price.High, price.Low) switch
    {
        ({ } high, { } low) => (high + low) / 2,
        ({ } high, null) => high,
        (null, { } low) => low,
        _ => null
    };

    [GeneratedRegex("^[A-Za-z0-9 _-]{1,12}$")]
    private static partial Regex PlayerName();
}
