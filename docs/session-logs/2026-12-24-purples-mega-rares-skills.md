# Log purples instead of raids, and add mega rares and skills pages

- **Date:** 2026-12-24
- **Status:** done, uncommitted
- **Branch:** feature/v1, based on commit 1d3e624
- **Related:** [Build version 1](2026-12-24-osrs-companion-v1.md). Its raid log no longer exists.

## Summary
The Fractured Archive page logs purples, the player's own and teammates', instead of every raid. A purple above the synced
KC raises the KC, and there is a second luck result for all purples seen. New pages show mega rares (owned and received) and
all skills.

## Changes
### `src/Osrs.Core`
- `Drops/FracturedArchiveRates.cs`: `PersonalChance(date, teamSize)` lost its contribution and death parameters.
- `Drops/LuckCalculator.cs`: `LoggedDrop` has an optional date `On`. `DryStreak` uses it to see whether a unique without a KC
  is newer than the latest one with a KC.
- `Drops/Catalogue.cs`, `Model.cs`: `MegaRare` and `Catalogue.MegaRares`. Their prices are part of `PricedItemIds`.
- `Skills/Experience.cs`: `LevelAt` and `LevelProgress`.

### `src/Osrs.Web`
- `Data/`: `Raid` and `Drop.RaidId` removed. Added `Drop.TeamSize`, `TeamPurple`, `MegaRareCount` and
  `ContentProgress.EarlierTeamPurples`. Migration `PurpleLogAndMegaRares`.
- `Features/Tracking/Dashboard.cs`: `Purple`, `PurplesSeen` and `MegaRareView`. `ContentView` has `UsualTeamSize`, `Purples`,
  `Seen` and `UnsortedRaids`. `RaidBatches` replaces the old raid kills.
- `Features/Tracking/TrackingService.cs`: `AddPurpleAsync`, `SetPurpleDetailsAsync`, `DeletePurpleAsync`,
  `SetPurplesSeenAsync`, `ChangeMegaRareAsync`.
- `Features/RaidLog/`: `LogPurpleCard`, `PurplesSeenCard` and `PurpleListCard` replace `LogRaidCard`, `RaidListCard` and, on
  this page, `DropsCard`. `PastRaidsCard` is now titled "Raids per team size".
- `Features/MegaRares/`, `Features/Skills/`: the new pages, with `SkillOrder` for sorting.
- `Components/Shared/SalePrice.razor`: taken out of `DropsCard`, which still serves the boss pages.
- Home (mega rares tile, "Log a purple"), menu, `LuckCard`, `ContentCard`, `app.css`, `_Imports.razor`: smaller changes.

### Other
- Tests: raid log tests replaced by purple tests, plus `SkillOrderTests`. `README.md`: setup step 5.

## Key code
The KC is the hiscores or the highest logged purple, unless that is too far ahead (`ContentView.KnownRaidKc`):

```csharp
purples.Select(p => p.Kc ?? 0).Where(kc => hiscoreKc == 0 || kc <= hiscoreKc + MaxKcAhead)
    .Append(hiscoreKc).Max();
```

## Decisions
- The KC is calculated on each load, not stored, so the next sync takes over by itself.
- A KC more than 100 above the last sync is refused as a likely typo.
- The totals per team size are treated as the oldest raids. Later raids count as the usual team size, except a raid whose
  purple has a team size.
- `EarlierTeamPurples` holds only teammates' purples from before the log: entered total minus logged purples. It is null until
  a total is entered, because luck would look far too bad without it.
- A raid gives at most one purple, so a KC can't be used twice. Pets are not purples and may share a KC.
- Received Obligators come from the purple log. The other three mega rares are plain counters.
- Kodai insignia and elder maul are not counted as mega rares: the Wiki says they are only sometimes included.
- The generated migration renamed `RaidId` to `TeamSize`, which would have turned raid ids into team sizes. It was rewritten by
  hand and also moves purples from the raid log. Raids without a purple are not kept.
- Don't bind a `<select>` to a bool: Blazor's value doesn't match "true"/"false" and the field goes blank. Use an enum.

## Checks
- `dotnet build`: no warnings. `dotnet test`: 154 passed.
- Migration up, down and up again on a copy of a filled database: all drops identical, raid totals kept, purples from logged
  raids carried over.
- In the browser on that copy: total, +1 and undo, teammate's purple raising 376 to 411, duplicate KC, typo guard, pet, editing
  KC and dry streak, sale price, delete, mega rare counters, a real sync with prices for all four mega rares, skills and
  sorting, Home, and a 375 px wide screen without sideways scrolling.
- Not done: running on Windows.

## Review
- Skill sorting didn't work and left the field blank: fixed.
- The first click on Save (or Enter) for the seen total was ignored: fixed.

## Open points
- Jagex hasn't published how deaths lower the team's chance, so the expected number of purples seen is a best case.
- Raids after the totals per team size count as the usual size until the player updates the table.
- Not included: luck for the other raids, mega rare sales, XP gained over time.
