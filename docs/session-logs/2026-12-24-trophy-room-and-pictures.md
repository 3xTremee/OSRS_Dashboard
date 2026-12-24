# Turn mega rares into a trophy room and replace all dropdowns

- **Date:** 2026-12-24
- **Status:** done, uncommitted
- **Branch:** feature/v1, based on commit 1d3e624
- **Related:** [Purples, mega rares and skills](2026-12-24-purples-mega-rares-skills.md), [Time to 99](2026-12-24-time-to-99.md)

## Summary
The mega rares page felt like a tracking form, and the player doesn't like dropdowns. The page is now an overview: four large
pieces, lit up when owned and dark when missing. All seven dropdowns are now icons to tap or rows of buttons. The icons are
original drawings, stored as code.

## Changes
### Shared, in `src/Osrs.Web/Components/Shared/`
- `IconArt.cs`: 74 icons, looked up by drop key, boss slug or hiscores skill name. An unknown key gives a question mark.
- `Icon.razor`: draws one icon. It is hidden from screen readers, because the name always stands next to it.
- `Choice.cs`, `ChoiceGroup.razor`: the picker. Options with icons become pictures, others a row of buttons.

### Pages, in `src/Osrs.Web/Features/`
- `MegaRares/MegaRaresPage.razor`: rewritten. The +/- buttons only show after "Edit collection". Saved counts are unchanged.
- `RaidLog/LogPurpleCard.razor`: whose purple, item and team size use `ChoiceGroup`. "Not sure" is only offered for a teammate.
- `Tracking/DropsCard.razor`: item icons. Nothing is chosen from the start, so logging without a choice shows a message.
- `Skills/TimeTo99Card.razor`, `Skills/SkillsPage.razor`: skill icons, and buttons for the sort order. `SkillOrder.Names` is new.
- `Home/HomePage.razor`: the current grind is picked from boss icons.
- `Tracking/DropValue.cs`: `AveragePurple` and new `PerRaid`, moved out of `RaidLog/RaidPage.razor`, which now calls them.
- `Tracking/Dashboard.cs`: `MegaRareView.RaidsFor(perRaid)`, the raids that pay for one piece.

### Other
- `src/Osrs.Web/wwwroot/app.css`: styles for icons, choices and the trophy room. Unused dropdown styles are gone.
- `tests/Osrs.Tests/Web/IconArtTests.cs`: fails when a boss, drop, mega rare or skill has no icon.

## Key code
```razor
@* TimeTo99Card.razor: use this instead of a <select> *@
<ChoiceGroup T="string" Label="Skill" Class="full" Options="Options" @bind-Value="_skill" />
```

## Decisions
- No game art. Jagex's Fan Content Policy (section 6.1.3) doesn't allow it in companion apps, and the OSRS Wiki's permission
  doesn't pass on to this site. The icons are not traced from the game. No pictures were downloaded.
- Use `ChoiceGroup` for new choices instead of a dropdown. It has radio buttons underneath, so arrow keys work.
- Raids per piece uses the average purple value per raid at the player's usual team size. It is hidden when that isn't known.

## Checks
- `dotnet build`: no warnings. `dotnet test`: 167 passed.
- In the browser on a copy of the database: 0, 1 and 4 pieces owned, with and without prices, editing counts, logging the
  player's own and a teammate's purple, logging a boss drop, messages when nothing is chosen, arrow keys on Home, the skill
  picker and sorting. The changed pages don't scroll sideways at 375 px.
- The prices for three mega rares were test values in the copy, not a real sync.
- Not done: running on Windows.

## Review
- The code review found no important issues.

## Open points
- A new drop, boss or skill needs an icon in `IconArt.cs`. The test names the missing key.
