# CLAUDE.md

Weapon Wheel: a Windows utility that replaces the Alt+Tab switcher with a radial, game-style
"weapon wheel" (C# + WPF on .NET 8).

## Working agreement

All work in this repo follows `docs/agents/senior-loop.md`. Read it before planning or
implementing anything. Work runs in **phases**: the main session orchestrates the helper
subagents in `.claude/agents/` as set out in `docs/agents/orchestrator.md`. Commands and folders
are in `docs/agents/stack.md` (ADRs 0006, 0008).

## Project brain (read these first, then only what the task needs)

- `CONTEXT.md` — what the project is + its glossary.
- `docs/adr/README.md` — index of every decision; open only the relevant ADRs.
- `docs/agents/domain.md` — how to use and update the two above.
- `docs/agents/issue-tracker.md` — GitHub Issues via `gh`; a phase is a milestone.

## Commands

`dotnet` may not be on Git Bash's PATH; use `"/c/Program Files/dotnet/dotnet.exe"` there.

- Build: `dotnet build`
- Test: `dotnet test` (xUnit, pure logic in `src/WeaponWheel.Core`)
- Run: `src/WeaponWheel/bin/Debug/net8.0-windows/Roundel.exe` (sits in the background; catches Alt+Tab)
- Stop: tray icon → Quit, or `Stop-Process -Name Roundel` (PowerShell).
- Lint: TODO: none set up.

## Gotchas

- Windows **Smart App Control** blocks every locally built DLL/exe (`0x800711C7`). It must be Off
  on the dev PC. It can be switched back On without a reset.
- Rebuilding while `Roundel.exe` runs fails (file locked): stop it first.
