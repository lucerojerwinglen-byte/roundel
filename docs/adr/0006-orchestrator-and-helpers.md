# 0006 — Orchestrator workflow: main session leads six helper subagents, work runs in phases

- Status: active, amended 2026-12-04 (pilot retro; see the end); amended by 0008 (two stops, new builders)
- Date: 2026-12-03

## Context

The owner wants to try a multi-agent workflow on this repo, for three reasons in this order:
learning how it works, catching more mistakes, and going faster. Ticket-by-ticket work meant
about 3 stops per ticket, which is slow for groups of small related tickets.

Facts checked in the Claude Code docs (code.claude.com/docs/en/sub-agents, 2026-12-03):
subagents *can* spawn subagents (up to 3 levels); a subagent runs to the end and reports back,
so it can't pause mid-run to ask the owner; `model` accepts full IDs such as `claude-opus-5-5`;
there is no built-in "write only in this folder" setting, and a subagent can also write files
through Bash.

## Decision

1. **Priorities:** learning > quality > speed. The owner can say "fast mode" for a session.
2. **The main session is the orchestrator** and follows `docs/agents/orchestrator.md`. It's not a
   nested agent, because only the main session can stop and wait for the owner.
3. **Six helpers** in `.claude/agents/`, pinned to 5.5 models:

   | Helper | Model | Can do |
   |---|---|---|
   | test-writer | claude-sonnet-5-5 | write tests in `tests/` only |
   | builder-light | claude-sonnet-5-5 | write code in `src/` only (clear, contained tickets) |
   | builder-heavy | claude-opus-5-5 | write code in `src/` only (Win32, tricky bugs, wide changes) |
   | reviewer | claude-opus-5-5 | read only |
   | explainer | claude-haiku-5-5 | read only |
   | researcher | claude-sonnet-5-5 | read only + web; used only when needed |

   The orchestrator picks the Builder per ticket and shows the pick in the ticket list. If
   builder-light still fails after 2 fix rounds, the ticket moves to builder-heavy.
4. **Work runs in phases.** A phase is a GitHub milestone holding a batch of tickets (GitHub
   Issues), done one after another on one branch, one commit per ticket, one PR per phase.
   Each ticket still gets its own failing test, its own review and its own commit.
5. **Four stops per phase:** (1) ticket list + Builder picks, (2) all failing tests,
   (3) all Reviewer findings, (4) final walkthrough. Fast mode keeps only stop 4.
   Git commit, push and merge happen only when the owner says so.
6. **Reviewer findings are tiered.** Serious (a test weakened or edited by the Builder, an ADR
   broken, the ticket not met) stops and goes to the owner at once. Minor goes back to the
   Builder automatically, at most 2 rounds.
7. **The orchestrator trusts no report.** After every helper it runs `git diff --name-only`
   (undoing and reporting any file outside the helper's folder) and runs `dotnet test` itself.
   Hand-offs happen in the chat, not as issue comments.
8. **Layered on the senior loop.** `senior-loop.md` stays the rules; `orchestrator.md` only says
   who does which step. Saying "solo mode" runs a ticket the old way.

## Consequences

- About 3 stops per phase instead of 3 per ticket. A wrong test approved at stop 2 can affect
  every ticket in the phase, so stop 2 deserves a careful look.
- Uses more tokens than one agent, which is why the cheaper models do most of the work.
- Folder limits are checked after the fact, not blocked beforehand. If a helper breaks one, add
  a PreToolUse hook then.
- Pinned model IDs don't upgrade themselves. Update the helper files when a new model ships.
- Rejected: an orchestrator subagent (can't pause for stops); a separate playbook replacing the
  senior loop (one-file rollback is lost); running a phase's tickets in parallel (most tickets
  touch the wheel window and would clash).

## Amendment (2026-12-04, Phase 4 retro)

- **Commits:** approving stop 2 also allows one local commit per ticket after its review.
  Push, PR and merge still wait for the owner. Tickets in a phase often share files, so
  committing between them keeps each ticket's diff readable.
- **Serious means "needs the owner's decision":** a test weakened, an ADR broken, an unasked
  dependency, the ticket not met. A swallowed error or scope creep is fixed by the Builder
  without stopping and listed at stop 3.
