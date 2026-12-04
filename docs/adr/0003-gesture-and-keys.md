# 0003 — Gesture: aim or Tab, release Alt to switch, quick tap

- Status: active (ticket #1 builds opening, aiming, stepping, switching, quick tap and Esc; #35 amends aiming and scroll)
- Date: 2026-12-03

## Decision

- **Open:** hold Alt and press Tab. After 100 ms (150 ms until #36), or a second Tab, the wheel opens in the centre of
  the monitor the mouse is on.
- **Quick tap:** release Alt within 100 ms and you jump to the last window, with no wheel.
- **Aim:** hover. The slice under the cursor is selected (amended in #35; before, aiming was the mouse
  direction from where the cursor was at open, with a 25 px dead zone). Only the ring of slices counts:
  over the centre hub or outside the circle the mouse is ignored, so a mouse resting elsewhere on screen
  never moves the selection. Aiming only applies when the mouse moves, so it never overrides Tab stepping.
- **Step:** Tab / Shift+Tab go clockwise / anticlockwise.
- **Start selection:** the previous app, the same as normal Alt+Tab, so hold-and-release without
  aiming still does what your hands expect. (The design preview opened with nothing selected; habit won.)
- **While holding Alt:** mouse scroll steps to the next / previous app (down = next, like Tab; #35); Q/E cycles windows within a slice; middle-click or W closes the
  centre window; right-click a slice pins or unpins it; Esc cancels.
- **Release Alt:** switch to the selected window.

## Consequences

- The keyboard hook swallows Tab (and Esc while open), and sends one unassigned key (0xE8) so the
  front app's menu bar doesn't open when Alt is released. The same fake key gives the app the right
  to bring another window to the front.
