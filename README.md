# Roundel

A radial Alt+Tab for Windows. Hold Alt+Tab and your open apps appear as a wheel: Tab, scroll or hover to pick,
release Alt to switch. A quick tap still jumps to your last window.

## Install

1. Download `RoundelSetup-1.0.0.exe` from [Releases](../../releases).
2. Open it. Windows says "Windows protected your PC" because the installer isn't code-signed:
   click **More info**, then **Run anyway**.
3. Click through. No admin rights needed. "Start Roundel when Windows starts" is ticked; untick it if you prefer.

Works on Windows 10 and 11 (64-bit). No .NET install needed.

## Use

- Hold **Alt+Tab**, pick an app (Tab, scroll or hover), release **Alt** to switch.
- While the wheel is open: **Q / E** step through that app's windows, **W** or middle-click closes the window shown,
  right-click pins or unpins an app, **Esc** cancels.
- The tray icon has **Pause** and **Quit**.

## Uninstall

Settings → Apps → Roundel → Uninstall. It closes Roundel first and removes the startup shortcut.
Your pins stay in `%AppData%\WeaponWheel`; delete that folder to remove them too.

## Safety

Roundel watches the keyboard (as every Alt+Tab replacement must) but records nothing, has no network code,
and writes only your pinned-app list. Details and the honest caveats are in [docs/security.md](docs/security.md).

- Windows SmartScreen will say "unknown publisher" on the first run: the installer is not code-signed.
- Some antivirus tools distrust anything that reads keys and may flag it.

Speed and resource numbers: [docs/performance.md](docs/performance.md).

## License

MIT, see [LICENSE](LICENSE).
