# OSRS Companion

**How lucky are you really?** OSRS Companion is a website for your own Old School RuneScape account. It fetches your boss
kills, levels and item prices, you log your rare drops, and it works out how lucky you've been compared with the odds.

![The Luck page: account luck, luck per boss, best and most overdue drops](docs/images/luck.png)

## What it does

- **Measures luck properly.** It works out the odds from all your kills, including drop rates that changed over time and
  raids with different team sizes.
- **Shows how dry you are.** A chart shows how many players would still be without a drop after as many kills as you.
- **Values your drops** with current item prices, or what you actually sold them for.
- **Tracks your goals:** the rarest raid weapons, and the XP and hours left to level 99.

| Home | One boss |
|---|---|
| ![Home page with the current grind and an overview of every boss](docs/images/home.png) | ![Boss page with luck, dry streak chart and drop log](docs/images/boss.png) |

![The mega rares page, with one of four weapons collected](docs/images/mega-rares.png)

Built with C#, .NET 10, Blazor and PostgreSQL. It runs on your own PC and only reads public data. It never touches the
game client and needs no RuneScape login.

## How I used AI

I built this with [Claude Code](https://claude.com/claude-code), using a fixed loop for changes:

1. The AI explores the options and writes a plan.
2. I approve the plan before any code is written.
3. The AI builds and tests it, then reviews its own work.
4. For big changes, such as version 1, a separate AI reviewer that hasn't seen the conversation checks the result.
5. The change is logged with its decisions, checks and open points, so the next session can look them up.

The logs are in [docs/session-logs](docs/session-logs).

## Run it yourself

See [Setup and backup](docs/setup.md).

## External services

| Service | Used for | Sent |
|---|---|---|
| Official hiscores (`secure.runescape.com`) | Levels, XP, KC | Player name |
| OSRS Wiki prices (`prices.runescape.wiki`) | Item prices | Nothing about you |

Both are public and used without a login or key. Each gets one request a day, plus **Sync now**, which has a cooldown.
If a service refuses or asks us to slow down, the app stays away until it is allowed again.

## Development

- Build: `dotnet build`. Test: `dotnet test`.
- `src/Osrs.Core`: probability maths, drop rates and sync rules. No database or web code.
- `src/Osrs.Web`: pages and database. Each feature has its own folder under `Features`.
- **A drop rate changed:** add a `RatePeriod` in `Catalogue.cs`, or a `RaidRatePeriod` in `FracturedArchiveRates.cs`.
- **New boss:** add it to `Catalogue.Bosses`. Its page appears by itself.
- **Database change:** edit `Data/Entities.cs`, then run `dotnet tool restore` and
  `dotnet ef migrations add <Name> --project src/Osrs.Web -o Data/Migrations`.
