# Build version 1 of the OSRS companion site

- **Date:** 2026-12-24
- **Status:** done, uncommitted
- **Branch:** feature/v1, based on commit 1d3e624

## Summary
The repo held only a `.gitignore` and `CLAUDE.md`. It now has a local Blazor Server site on PostgreSQL that syncs one
player's hiscores and item prices, logs raids and uniques, and shows how lucky the account is. It covers The Fractured
Archive, Phosani's Nightmare, the four Desert Treasure II bosses and Araxxor. It has not been run on Windows yet, which is
where it will be used.

## Changes
### `src/Osrs.Core` (no database or web code)
- `Probability/HitDistribution.cs`: exact distribution of successes over attempts with different chances, and
  `LuckPercentile`, where ties count half. `Probability/Odds.cs`: single-chance helpers.
- `Drops/Model.cs`: `Content` has `DropTable`s (independent rolls), which have `DropGoal`s and dated `RatePeriod`s.
- `Drops/Catalogue.cs`: all bosses, items, rates and Grand Exchange ids.
- `Drops/FracturedArchiveRates.cs`: team rates per period and `PersonalChance` (contribution, 10% penalty per own death).
- `Drops/LuckCalculator.cs`: goal status, content luck, dry streak, kills needed.
- `Sync/SyncPolicy.cs`: cooldown, daily refresh and back-off. `Skills/Experience.cs`: XP table.

### `src/Osrs.Web`
- `Data/`: `CompanionDb`, entities and the migrations `Initial` and `RaidKcAndAwakenedUndo`. `Program.cs` applies
  migrations at startup and explains a missing config or unreachable database.
- `SameOriginOnly.cs`: middleware, first in `Program.cs`, that answers 403 when the `Origin` header isn't the app's own.
- `Features/Sync/`: `ExternalApi` (shared HTTP rules), `HiscoresClient`, `PricesClient`, `SyncService` (the only caller),
  `SyncWorker` (checks every 15 minutes whether a daily sync is due), `SyncPanel`.
- `Features/Tracking/`: `TrackingService` (all reads and writes, validation through `InvalidEntryException`),
  `Dashboard`/`ContentView` (everything computed per page load), `TrackedPage` (page base), shared cards.
- `Features/RaidLog`, `Bosses`, `Luck`, `Home`, `Setup`: the pages.
- `Components/Shared/`: `DryCurve`, `LuckMeter`, `StatTile`, `Fmt` (number formats, `ParseGp`). `wwwroot/app.css`: dark theme.

### Other
- `tests/Osrs.Tests`: 137 tests. `README.md`: Windows setup, copying the project, backup and restore. `compose.yaml`: optional database on port 5433.
- `CLAUDE.md`: project layout and rules. `.gitignore`, `Directory.Build.props`, `Osrs.slnx`, `dotnet-tools.json`.

## Key code
A vestige takes three hidden rolls, so it counts as three (`LuckCalculator.Hits`):

```csharp
var (completed, progress) = Count(goal, drops);
return completed * goal.Steps + progress;
```

A raid only counts as newer than the hiscores when its KC follows them closely (`ContentView.NewerThan`):

```csharp
[.. raids.Where(r => r.Kc > hiscoreKc).OrderBy(r => r.Kc).Where((r, i) => r.Kc <= hiscoreKc + i + 1).Reverse()]
```

## Decisions
- Drop rates live in code, not the database, so they are tested and versioned. New rate = new period, never an edit.
- Luck is hidden until the player confirms that all past uniques are logged (`HistoryComplete`) and, for the raid, until a
  team size is known (`CanJudge`). Otherwise missing entries look like extreme bad luck.
- Account luck counts every unique roll equally, so bosses with common drops weigh more. The page says so.
- Raids missing from the log are assumed to match the usual team setup. Past raids use the average chance of their period.
- The dry streak is unknown when a unique logged after the newest known one has no KC.
- Sync rules: no login, cookies, redirects or automatic retries; cooldown of 2 minutes (hiscores) and 5 minutes (prices),
  stored before each call; `Retry-After` is respected; login or refusal means 24 hours away.
- Prerendering is off, so pages load data once and forms keep typed text.
- Listening on localhost isn't enough: any website open in the browser can start a WebSocket to it, hence `SameOriginOnly`.
  There is no login, so anyone using the PC can open the site.
- Restoring goes into a new, empty database. `pg_restore --clean` leaves tables from newer migrations behind, and then the
  next start fails.
- EF Core is pinned to 10.x because 11.x needs .NET 11.

## Checks
- `dotnet build`: no warnings. `dotnet test`: 137 passed.
- Both migrations applied to an empty PostgreSQL 17 database. Data survived app restarts.
- In the browser, with real hiscores and prices: raid and drop logging, limits, duplicates, sale price, +1 KC and undo,
  cooldown message, a forced save failure during sync, Luck, Home, Setup, unknown boss, and a 375 px wide screen.
- WebSocket from another website or local port: 403. From the app's own page: connected. Network address: refused.
- README database setup, backup and restore on a throwaway database, with a role that isn't a superuser, on PostgreSQL 17.
  Restoring over a newer schema was included.
- `dotnet list package --vulnerable`: none reported.
- Not done: running on Windows, including the PowerShell form of the backup commands.

## Review
A self-run code review and a separate reviewer without this context. Fixed, among others:
- Raid luck judged with zero odds before a team size was known.
- A failed save during sync skipped the back-off.
- Duplicate and mistyped raid KCs; KC stuck while older raids were unlogged; wrong suggestions after deleting a raid.
- Undo of awakened kills, history above the KC, contribution kept when changing team size.
- No sale price for purples from logged raids. Rolls labelled as uniques. No separate pets section.
- README: setup SQL that fails when run as one batch, and a restore that broke after an update.

Left as it is: the order of awakened and normal kills isn't stored, so the dry streak assumes awakened kills came first. The
rate note on those pages says so.

## Open points
- Jagex hasn't published how deaths change the team's unique chance. Only the personal penalty is applied.
- Phosani's orb rates are the Wiki's estimate, and the date they changed is assumed to be 29 May 2024, like the other rates.
- Desert Treasure II kills from the first week (before 3 August 2023) use today's rates.
- Planned next: Road to Max, then a timeline and the older raids.
