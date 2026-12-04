# Is Roundel safe?

Checked 2026-12-04 by reading all the source (ticket #38). A test (`SafetyScanTests`) fails if the code ever
gains network, registry, clipboard, screen-capture or process-starting calls, or a NuGet package.

## What it does not do

- **No internet.** It contains no network code at all. It never sends anything anywhere.
- **No keystroke recording.** Windows hands every key press to Roundel (that is how any Alt+Tab replacement works).
  It looks only for Alt, Tab, Shift, Q, E, W and Esc, and only acts on them in the Alt+Tab gesture. Nothing is stored
  or logged. Keys it injects itself are ignored.
- **No screen capture.** The live previews in the middle are drawn by Windows' own window compositor. Roundel never
  copies the pixels into memory or a file.
- **No clipboard, no registry, no starting other programs, no admin rights.** It runs as a normal app (ADR 0004).
- **No third-party code.** It uses only .NET and Windows. (The tests use test packages; the app does not.)

## What it does do

- **Reads** the titles, icons and file paths of your open windows, to draw them. Held in memory only.
- **Watches the mouse wheel and right/middle clicks only while the wheel is open.**
- **Asks a window to close** when you press W or middle-click, exactly like clicking its X (the app can still ask "Save changes?").
- **Sends one harmless key (0xE8)** so the app in front doesn't open its menu when Alt is released.

## What it writes to disk

| File | When | Contains |
|---|---|---|
| `%AppData%\WeaponWheel\pins.json` | when you pin or unpin | the file paths of apps you pinned |
| `%AppData%\WeaponWheel\pins.json.broken` | only if pins.json is damaged | the damaged copy, kept for you |
| `%TEMP%\roundel-timing.txt` | only if you set `ROUNDEL_TIMING=1` | times in milliseconds and memory sizes, no titles |

Quit Roundel and delete these files to remove every trace.

## Honest caveats

- **Antivirus may complain.** Any program that watches the keyboard can look like a keylogger to a scanner. Roundel is
  not one, but a scanner can't know that. If one flags it, that is the reason.
- **The installer will be unsigned**, so Windows SmartScreen shows "unknown publisher" the first time. Code-signing
  certificates cost money (ADR 0007). Choose "More info", then "Run anyway", only if you got it from the official download page.
- **The bundled .NET is ours to update.** The self-contained download carries its own copy of .NET, which Windows Update
  does not patch. When Microsoft fixes a .NET security problem, Roundel needs a new release.
- **Not independently audited.** This is the author's own review plus the guard test, not a third-party audit.
- **Over admin windows** (Task Manager, some installers) Windows' normal Alt+Tab appears instead (ADR 0004).
