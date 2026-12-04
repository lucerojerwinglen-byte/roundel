# Stack card

The short facts every helper in `.claude/agents/` reads before working, and the list of
folders the folder guard (`.claude/hooks/folder-guard.mjs`) lets each helper write in.

Format rules for the folder lines:
- one line each;
- folders separated by commas, each relative to the repo root with a trailing `/`;
- `none` if that kind of helper has no place here.

Change a folder line and you change what the guard allows.

- Stack: C# + WPF on .NET 8 (Windows only). Pure logic in `WeaponWheel.Core` (net8.0, tested); Win32 hooks, windows and XAML in the `WeaponWheel` app (net8.0-windows, untested by xUnit). xUnit tests.
- Design: Roundel's own look (ADR 0005): game-wheel feel, crisp disc, neutrals plus one steel-blue accent, pop-out aim, dim backdrop only. Icon = sliced disc + one accent (ADR 0007). Previews: light mode, guided steps.
- Build: `dotnet build` (in Git Bash: `"/c/Program Files/dotnet/dotnet.exe" build`)
- Test: `dotnet test` (in Git Bash: `"/c/Program Files/dotnet/dotnet.exe" test`)
- Before building: stop `Roundel.exe` if it runs (`Stop-Process -Name Roundel`), or the build fails on a locked file.
- Test folders: tests/
- Frontend folders: src/WeaponWheel/
- Backend folders: src/WeaponWheel.Core/, src/WeaponWheel/, installer/
- Preview folder: docs/previews/
- CI runner: windows-latest

**Design** is this project's own look: its brand, its `DESIGN.md`, reference sites, and what
it must feel like. The designer and frontend builder follow it first. Only where it's silent do
they use the owner's default: clean and modern.

Why the backend builder also gets `src/WeaponWheel/`: the keyboard/mouse hooks and window list
(Win32 interop) live in the app project, not in Core.
