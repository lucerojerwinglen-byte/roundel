# 0002 — 8 fixed slices, one per app, pinned + recent order

- Status: active (ticket #1 builds the one-per-app grouping in recent order; pinning and the More slice come later)
- Date: 2026-12-03

## Context

Example: 3 Chrome windows, 2 VS Code, 1 Excel and 1 Teams make 7 windows across 4 apps. On a busy
day 12+ apps are open. A slice per window gets thin and hard to aim at, and if positions keep
shifting, muscle memory never forms (the whole point of a game-style wheel).

## Decision

- **One slice per app.** The app's windows are cycled inside the slice (scroll, or Q/E), and the
  centre shows `‹ 1 / 3 ›`.
- **Always 8 slices of 45°.** The 8th is "More" (its badge shows the app count) when more than 8 apps are open; its apps
  are cycled the same way.
- **Pinned + recent.** Pinned apps keep fixed slices. Other apps fill the empty slices in
  most-recently-used order.

## Consequences

- Fixed geometry: muscle memory never breaks.
- Needs a pin store (a simple config file in v1).
