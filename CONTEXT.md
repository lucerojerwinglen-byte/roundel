# Weapon Wheel

A Windows background utility that replaces the Alt+Tab window switcher with a radial
"weapon wheel", similar in feel to the wheels in action games. Hold Alt+Tab and a ring of
8 slices appears, one per open app. Aim with a mouse flick or step with Tab, then release
Alt to switch. A quick tap still jumps straight to the last window. Personal tool first;
the repo is kept ready to go public later.
TODO: no README yet.

## Language

**Wheel**:
The radial overlay shown while Alt is held: 8 fixed slices around a centre disc.
_Avoid_: menu, switcher UI, overlay (for the whole thing)

**Slice**:
One of the wheel's 8 fixed 45° sections. Slice 0 is at the top, then clockwise. One slice = one app.
_Avoid_: slot, segment, sector

**App group**:
All open windows of one app, shown as one slice with a window-count badge. Code: `AppGroup`.
_Avoid_: category

**More slice**:
With 9 or more apps open, the 8th slice holds every app after the 7 most recent. It shows "⋯"
and a badge with its app count. Code: `SliceLayout`.

**Badge**:
The small number on a slice: its window count (hidden for 1), or on the More slice its app count. Code: `SliceBadge`.

**Cycle**:
Stepping through the windows of the selected slice with Q/E while the wheel
is open (the scroll wheel steps between apps instead, #35); wraps at the ends. Code: `WheelSelection`, `AltTabGesture.Cycle`.

**Gesture**:
The Alt / Tab / Esc key sequence and what it means (quick tap, open wheel, step, switch, cancel). Code: `AltTabGesture`.

**Quick tap**:
Alt+Tab pressed and released within 150 ms: switches to the last window without showing the wheel.

**Aim**:
Picking a slice by mouse direction, measured from the **aim origin** (where the cursor was when
the wheel opened). Movement inside the **dead zone** (25 px) keeps the current slice. Code: `SliceAim`.
The aimed slice **pops out**: it slides 10 px outwards with a glow and a bigger icon. Code: `WheelGeometry.PopOffset`, `SliceLook`.

**Dim**:
The half-dark layer over the desktop behind the wheel; fades in and out over 160 ms. No blur (removed in #23).
Code: `BackdropFade`, `BackdropWindow`.

**Centre preview**:
The middle of the wheel: the shown window's app name, a **live thumbnail** (a DWM thumbnail in a
small separate window over the box, `LiveThumbnail`), its title, and `‹ 1 / 3 ›` when the slice
has more than one window. When the aimed slice is a pinned app that isn't running, the centre shows its name
and "Not running" (no thumbnail); with nothing aimed it says "Aim at an app". Code: `CentrePreview` (fit + position text), `CentreText`.

**Pinned app**:
An app the user has fixed to a slice (right-click while the wheel is open) so it never moves. Unpinned apps
fill the empty slices by most-recent use. A pinned app that isn't running keeps its slice as a faded icon.
Slice 7 (the More slice) can't be pinned. A pinned slice shows a pin in its icon's corner; pinning or unpinning flashes "PINNED TO SLOT n" / "UNPINNED"
in the centre. Saved in `%AppData%\WeaponWheel\pins.json`. Code: `PinBoard`, `PinStore`, `PinMark`.

**Failure notice**:
A tray balloon that tells the user about a failure that used to go only to the trace log: the pin file couldn't be saved,
or a window refused the close request (usually an admin window, ADR 0004). Shown once per kind per session.
A broken pin file at start-up is still log-only (the tray doesn't exist yet). Code: `FailureNotices`.
