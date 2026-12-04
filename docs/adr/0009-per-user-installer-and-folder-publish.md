# 0009 — Per-user installer, startup by shortcut, English-only folder publish

- Status: active (fills in ADR 0007's "how")
- Date: 2026-12-05

## Context

ADR 0007 chose a free, unsigned, self-contained Inno Setup installer. Phase 7 (#47-#49, #51) had to
pick how it installs, how "start with Windows" works and what the download contains. The owner
approved the plan and a clickable preview at Stop 1 (`docs/previews/phase-7-installer.html`), and
ran an install check before merge.

## Decision

1. **Folder publish, not single-file, not trimmed.** Profile `win-x64.pubxml`, self-contained
   Release. WPF single-file still unpacks native DLLs to `%TEMP%`, and trimming is not supported
   for WPF. English only (`SatelliteResourceLanguages=en`): 145 MB, 245 files.
2. **Per-user install, no admin prompt.** `PrivilegesRequired=lowest`, installs under
   `%LocalAppData%\Programs\Roundel`, no folder page. This matches ADR 0004 (Roundel runs unelevated).
3. **Startup = a shortcut in the user's Startup folder**, from a ticked task "Start Roundel when
   Windows starts". Roundel itself never writes the registry (the safety guard test bans it).
   Unticking on a reinstall deletes the shortcut.
4. **A running Roundel never blocks the installer.** Reinstall force-closes it
   (`CloseApplications=force`); uninstall runs `taskkill`. A fixed `AppId` makes a new version
   upgrade in place.
5. **Uninstall keeps the pins** (`%AppData%\WeaponWheel\pins.json`); the README says so.
6. **CI builds the installer on every PR** and keeps it for 3 days as the `RoundelSetup` artifact.

## Consequences

- Installer is 47 MB. People who aren't collaborators can only download it from a GitHub Release
  on a public repo, and no Release exists yet.
- An all-users (admin) install is not offered. Adding one later means a second AppId-compatible
  script or `PrivilegesRequiredOverridesAllowed`.
- The free Inno Setup licence is for non-commercial use, which fits a free app.
