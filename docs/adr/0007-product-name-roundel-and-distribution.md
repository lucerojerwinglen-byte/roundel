# 0007 — Product name "Roundel"; public free download as a self-contained installer

- Status: active
- Date: 2026-12-04

## Context

"Weapon Wheel" is the working title (a game term, so it may clash with existing names). The owner
wants a public, free download, with a proper name, an installer and an app icon. Free options only.

Name check on GitHub (C# repos, 2026-12-04): Roundel (nothing relevant), Radii (one 2-star repo),
Spoke (a 53-star Unity library, also a startup name), Ringo (a few tiny repos, reads as a person's
name). Quadrant was dropped (several C# projects use it).

## Decision

1. **Product name: Roundel** (a round emblem or disc). The repo and code keep the `WeaponWheel`
   names for now; renaming them is a separate ticket.
2. **Audience:** public, free download from GitHub Releases.
3. **Packaging:** self-contained .NET 8 publish (works with no .NET installed; the download is large,
   estimated 70-150 MB, not yet measured), wrapped in a free **Inno Setup** `Setup.exe`: start-menu
   entry, optional "start with Windows" checkbox, uninstaller.
4. **Unsigned.** Code-signing certificates cost money, so v1 ships unsigned. Windows SmartScreen shows
   "unknown publisher"; the README tells users: More info, then Run anyway.
5. **Later, not now:** a winget listing (needs the installer first).
6. **App icon (approved 2026-12-04 from a clickable preview):** the **Pop-out** shape in **steel blue**:
   dark tile (#1F2937), eight light slices around an open centre, one slice (top-right) lit in steel blue
   (#3B6EA5) and stepped forward, like aiming in the wheel. Drawn by `tools/make-icon.py` into
   `src/WeaponWheel/Assets/roundel.ico` (16-256 px); the exe and the tray use it (#30). Known limit: at 16 px
   the blue slice is only a few pixels and the dark tile blends into a dark tray.

## Consequences

- Pro: a normal-looking install and uninstall; works on any Windows 10/11 PC.
- Con: big download; SmartScreen warning until a certificate is bought.
- Needs tickets: icon (tray + exe + installer), rename the user-visible name, self-contained publish,
  Inno Setup script, release notes/README.
