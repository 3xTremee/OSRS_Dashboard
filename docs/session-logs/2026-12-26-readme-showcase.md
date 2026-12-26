# Turn the README into a showcase and move the setup guide

- **Date:** 2026-12-26
- **Status:** done
- **Branch:** feature/v1, based on commit 989dada
- **Related:** [Version 1](2026-12-24-osrs-companion-v1.md)

## Summary
The README is meant to be sent to people who want to see the product, not the code. It now opens with an intro, four
screenshots, a feature list and how AI was used. The setup, backup and Docker guide moved unchanged to `docs/setup.md`.

## Changes
- `README.md`: new opening, "How I used AI" and "Run it yourself", which links to the guide. "External services" and
  "Development" are unchanged.
- `docs/setup.md`: "Set up on Windows", "Back up your data" and "Database with Docker instead", word for word from the README.
- `docs/images/`: `luck.png`, `home.png`, `boss.png` (Phosani's Nightmare) and `mega-rares.png`.
- `src/Osrs.Web/Program.cs`: the two startup error messages point to `docs/setup.md`. Only the text changed.
- `CLAUDE.md`, `compose.yaml`: the same reference updated.

## Decisions
- Screenshots and a README instead of a hosted demo: the app is Blazor Server with PostgreSQL, built for one person on one PC.
- The screenshots show real data with the player name replaced by "Demo Player". They came from a temporary copy of the dev
  database, since deleted. "Synced just now" was set by hand on that copy, so the app wouldn't call the external services.
- Screenshots are 1440 px wide at 1.5x scale. The mega rares picture is cut at 600 px, because the page is empty below that.

## Checks
- `dotnet build`: no warnings. `dotnet test`: 169 passed.
- The moved text matches the README in commit 989dada. All `docs/` links in the README point to existing files.
- Nothing outside the older session logs mentions the README for setup any more.
- Not done: seeing the README rendered on GitHub.

## Review
- A low-effort code review found no issues. It ran in the same session, not with a separate reviewer.

## Open points
- The screenshots have to be retaken by hand when the pages change.
