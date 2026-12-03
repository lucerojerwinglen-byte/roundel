# 0001 — Build with C# + WPF on .NET 8

- Status: active
- Date: 2026-12-03

## Context

The wheel's centre shows a **live** preview of the selected window. Windows draws these previews
with DWM thumbnails, which are composited onto a real native window. Web views (Electron, Tauri)
can't host them, so they'd need screenshot polling, which is laggier and blurrier. The app also
runs all day in the background and must pop up instantly.

| | Popup | Idle memory | Live preview |
|---|---|---|---|
| C# + WPF | ~instant | ~40 MB | native DWM thumbnail |
| Electron | 100–300 ms first show | ~150 MB+ | screenshot polling |
| Tauri (Rust + web) | fast | ~30–60 MB | screenshot polling |

## Decision

C# + WPF on .NET 8 (free SDK). Pure logic (gesture, aiming) lives in `WeaponWheel.Core`, with no
Windows calls, and is tested with xUnit. Windows API calls are kept in the app project (`Native.cs`).

## Consequences

- A new language for the owner, close to TypeScript.
- Windows-only, which is fine for an Alt+Tab replacement.
- Smart App Control must be Off on the dev PC (it blocks unsigned local builds).
