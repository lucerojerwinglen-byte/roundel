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
The 8th slice, holding the apps that don't fit in the other 7. (Planned, not built yet.)

**Gesture**:
The Alt / Tab / Esc key sequence and what it means (quick tap, open wheel, step, switch, cancel). Code: `AltTabGesture`.

**Quick tap**:
Alt+Tab pressed and released within 150 ms: switches to the last window without showing the wheel.

**Aim**:
Picking a slice by mouse direction, measured from the **aim origin** (where the cursor was when
the wheel opened). Movement inside the **dead zone** (25 px) keeps the current slice. Code: `SliceAim`.

**Centre preview**:
The middle of the wheel: a live thumbnail of the selected window, its title, and `‹ 1 / 3 ›`. (Planned; ticket #1 shows only the title.)

**Pinned app**:
An app the user has fixed to a slice so it never moves. Unpinned apps fill the empty slices by most-recent use. (Planned.)
