# Roundel

A radial Alt+Tab for Windows. Hold Alt+Tab and your open apps appear as a wheel: Tab, scroll or hover to pick,
release Alt to switch. A quick tap still jumps to your last window.

*This README is short for now; install steps arrive with the first release.*

## Safety

Roundel watches the keyboard (as every Alt+Tab replacement must) but records nothing, has no network code,
and writes only your pinned-app list. Details and the honest caveats are in [docs/security.md](docs/security.md).

- Windows SmartScreen will say "unknown publisher" on the first run: the installer is not code-signed.
- Some antivirus tools distrust anything that reads keys and may flag it.

Speed and resource numbers: [docs/performance.md](docs/performance.md).
