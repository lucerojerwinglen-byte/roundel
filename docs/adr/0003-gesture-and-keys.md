# 0003 — Gesture: aim or Tab, release Alt to switch, quick tap

- Status: active (ticket #1 builds opening, aiming, stepping, switching, quick tap and Esc)
- Date: 2026-12-03

## Decision

- **Open:** hold Alt and press Tab. After 150 ms, or a second Tab, the wheel opens in the centre of
  the monitor the mouse is on.
- **Quick tap:** release Alt within 150 ms and you jump to the last window, with no wheel.
- **Aim:** mouse direction, measured from where the cursor was when the wheel opened (like a game
  stick, so position doesn't matter). 25 px dead zone. Aiming only applies when the mouse moves,
  so it never overrides Tab stepping.
- **Step:** Tab / Shift+Tab go clockwise / anticlockwise.
- **Start selection:** the previous app, the same as normal Alt+Tab, so hold-and-release without
  aiming still does what your hands expect. (The design preview opened with nothing selected; habit won.)
- **While holding Alt:** scroll or Q/E cycles windows within a slice; middle-click or W closes the
  centre window; right-click a slice pins or unpins it; Esc cancels.
- **Release Alt:** switch to the selected window.

## Consequences

- The keyboard hook swallows Tab (and Esc while open), and sends one unassigned key (0xE8) so the
  front app's menu bar doesn't open when Alt is released. The same fake key gives the app the right
  to bring another window to the front.
