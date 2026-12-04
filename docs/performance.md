# Performance and machine impact

Measured on the owner's laptop (Windows 11, Release build), 2026-12-04. Re-measure after big changes.

## How to measure

- **Speed:** set `ROUNDEL_TIMING=1`, start `Roundel.exe`, use it, quit from the tray. The log is
  `%TEMP%\roundel-timing.txt` (ticket #34, #42). Off by default; normal runs write nothing.
- **Machine cost:** run `tools/sample-roundel.ps1 -Seconds 240 -Out samples.csv` while Roundel runs.
  It records CPU, memory and graphics-card use about every 1.2 s (ticket #37).

## Speed (what the user feels)

| What | Median | Worst |
|---|---|---|
| Quick tap to previous app in front | 4 ms | 10 ms |
| Release Alt on the wheel to app in front | 7 ms | 16 ms |
| Hold Alt+Tab to wheel on screen | 173 ms | 221 ms |

Of the 173 ms, about 111 ms is the 100 ms hold on purpose (ADR 0003) plus the 15 ms timer.
The rest (median 51 ms, range 8-104 ms) is opening work. Garbage collection is not the cause
of slow opens (#42: 2 of 30 opens had a collection, each paused under 4 ms).

## Machine cost (#37)

| | Idle | Wheel open (average) | Wheel open (peak) |
|---|---|---|---|
| CPU, share of the whole machine | 0.01% | 2.0% | 4.2% |
| Graphics card use | 0% | 7% | 23% |
| Graphics memory | 37 MB | 59 MB | 95 MB |
| App memory (private) | 150 MB | 197 MB | 216 MB |

- Nothing runs while idle: no polling, no timers. The 15 ms timer only runs from the first Tab until Alt is released.
- Memory rises after the first opens, then levels off at about 215 MB. It is not a leak.
- The idle figure is higher than before the startup warm-up (#36, about 116 MB in Debug): the warm-up keeps WPF's
  drawing caches. That is the price of a fast first open.
- Not measured: battery drain, and behaviour with many monitors or very many windows.

## Download size (#47)

Self-contained publish (`dotnet publish src/WeaponWheel/WeaponWheel.csproj -p:PublishProfile=win-x64`,
Release, win-x64, folder, not trimmed), measured 2026-12-04:

| | Size | Files |
|---|---|---|
| `publish/` folder (what gets installed) | 160 MB (162 MB on disk) | 466 |
| of which: 13 framework language folders (`de/`, `ja/`, …) | 16 MB | |
| Installer `RoundelSetup-1.0.0.exe` (the download, lzma2) | 49 MB | 1 |

- Above ADR 0007's 70-150 MB guess. The biggest parts are WPF and WinForms themselves
  (PresentationFramework 16 MB, System.Windows.Forms 13 MB, the .NET core library 13 MB).
- Trimming would shrink it but is not supported for WPF.

English only (#51, `SatelliteResourceLanguages=en` in the publish profile), measured 2026-12-05:

| | Size | Files |
|---|---|---|
| `publish/` folder | 145 MB (146 MB on disk) | 245 |
| Installer `RoundelSetup-1.0.0.exe` | 47 MB | 1 |

- Dropping the 13 language folders saved 15-16 MB installed and about 2 MB of download
  (they compress well). Roundel's own text is English, so nothing visible changes.
