# Fill and scale with wide screens

- **Date:** 2026-12-25
- **Status:** done
- **Branch:** feature/v1, based on commit e444894
- **Related:** [Trophy room and pictures](2026-12-24-trophy-room-and-pictures.md)

## Summary
On a 2560 px wide screen, about a third of the window was empty, because the page stopped growing at 1440 px. The page now
always fills the window, and text, icons and cards grow with it on wide screens.

## Changes
- `src/Osrs.Web/wwwroot/app.css`: removed the maximum width of `main`. The root font size follows the window width, and the
  fixed sizes in px are now in rem, so everything grows by the same amount.

## Key code
```css
/* 15px up to a 1728px wide window, about 19px at 2560px, never more than 21px */
font-size: clamp(15px, 15px + (100vw - 1728px) / 222, 21px);
```

## Decisions
- Write new sizes in rem (px / 15), or they stay small on wide screens. Only lines and borders use px. The chart is an SVG
  that scales by itself, so its text sizes stay in px.
- Up to 1728 px the sizes are the same as before, so the MacBook and phones look as they did.
- Scaling instead of only widening: the app is read from a second monitor, and wide cards with small text look empty.

## Checks
- `dotnet build`: no warnings. `dotnet test`: 169 passed.
- All nine pages at 375, 1440, 1920, 2560 and 3440 px wide, on a copy of the database: they fill the window, nothing scrolls
  sideways and no text is cut off. On phones, wide tables scroll inside their own card as before.
- Not done: seen on the Windows PC itself.

## Review
- The code review found no important issues.
