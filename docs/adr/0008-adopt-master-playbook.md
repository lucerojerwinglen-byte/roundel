# 0008 — Adopt the master playbook: two stops, folder guard, CI

- Status: active (amends 0006)
- Date: 2026-12-04

## Context

ADR 0006 set up the orchestrator and six helpers for this repo. Since then the owner's master
playbook (`C:/dev/secondbrain/playbook/`) became the shared version for all repos, and the owner
asked to adopt it here.

## Decision

1. `docs/agents/senior-loop.md`, `docs/agents/orchestrator.md`, the helpers in `.claude/agents/`
   and `.claude/hooks/folder-guard.mjs` are byte-for-byte copies of the master. Change them in
   the vault, then `/brain-init refresh` here.
2. **Two stops per phase** instead of four: Stop 1 (plan, tickets, builder/model picks, preview)
   and Stop 2 (walkthrough, retro, PR link). The `reviewer` checks the failing tests in between
   (test review mode). "Fast mode" is dropped.
3. **Helpers:** `builder-light` and `builder-heavy` are removed. `builder-frontend` (WPF/XAML) and
   `builder-backend` (Core logic and Win32 interop) replace them; the orchestrator passes
   `model: "sonnet"` or `"opus"` per ticket. `designer` makes Stop 1 previews in `docs/previews/`.
4. **Folder guard:** a PreToolUse hook in `.claude/settings.json` blocks a writing helper's
   Edit/Write outside its folders in `docs/agents/stack.md`. The backend builder also gets
   `src/WeaponWheel/`, because the hooks and window list live in the app project.
5. **Git:** on the phase branch, commits, push and opening the PR need no asking. Merge only
   when the owner says "merge".
6. **CI:** `.github/workflows/test.yml` runs `dotnet test` on `windows-latest`; it must be green
   before Stop 2.

## Consequences

- Fewer stops, so the reviewer's test review carries more weight.
- Windows CI minutes count double against the free 2,000 a month (about 6 per run).
- The guard can't see files written through Bash; the orchestrator's `git diff --name-only`
  check after each helper stays.
