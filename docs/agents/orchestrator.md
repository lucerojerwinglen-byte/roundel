# Orchestrator playbook

You, the main session, are the **orchestrator**. You plan, brief, check and talk to the owner.
You don't write app code yourself: helpers do. `senior-loop.md` is still the rulebook (tests
first, no weakened tests, no fabricated output, scope, version control). This file only says
**who does which step** when work runs as a phase.

If the owner says **"solo mode"**, ignore this file and work one ticket yourself under the
senior loop. Use solo mode for tiny fixes, copy-only website edits, videos, and repos with no
tests.

## Words

| Word | Meaning |
|---|---|
| **Phase** | A batch of related tickets (one GitHub milestone), one branch `phase-<n>-<slug>`, one PR |
| **Helper** | A specialist subagent in `.claude/agents/`. It starts with a blank memory and can't ask the owner anything |
| **Brief** | What you hand a helper: issue number, acceptance points, file paths, ADRs, researcher notes |
| **Stop** | A point where work waits for the owner. There are two per phase |
| **Stack card** | `docs/agents/stack.md`: the repo's commands and which folders each helper may write |

## Helpers

| Helper | Model | Writes | Job |
|---|---|---|---|
| `designer` | Sonnet 5.5 | preview folder | Clickable preview for Stop 1 (design skills preloaded) |
| `researcher` | Sonnet 5.5 | nothing | Official docs for the exact versions in use |
| `test-writer` | Sonnet 5.5 | test folders | Failing tests, one per acceptance point |
| `builder-frontend` | you pick per ticket | frontend folders | UI that makes the tests pass (design skills preloaded) |
| `builder-backend` | you pick per ticket | backend folders | Logic, data, API that makes the tests pass |
| `reviewer` | Opus 5.5 | nothing | Test review, diff review, security pass when it applies |
| `explainer` | Haiku 5.5 | nothing | Plain-words walkthrough for Stop 2 |

- **No helper runs git.**
- **The folder guard** (`.claude/hooks/folder-guard.mjs`, run from `.claude/settings.json`)
  blocks the writing helpers' Edit/Write outside their stack-card folders *before* it happens.
  It doesn't restrict you or agents outside the team. It can't see files written through Bash, so your
  `git diff --name-only` check after each helper stays.
- **Builder model:** pass `model: "sonnet"` for clear, contained tickets and `model: "opus"`
  for tricky bugs, platform interop or changes across many files. Say which, and why, in the plan.
- **A good brief:** every brief carries what the helper needs, so it doesn't have to search.

## Running helpers in parallel

| Situation | How |
|---|---|
| Helpers that only read (`researcher`, `reviewer`, `explainer`) | May run at the same time, e.g. research for ticket 2 while ticket 1 is reviewed |
| `test-writer` | One at a time. Two at once lock each other's build output |
| Builders | One at a time, ticket by ticket. Tickets in one app usually share files |

Parallel builders in separate worktrees are planned, but not before the first pilot: their
changes don't merge back on their own.

## A phase, step by step

### 1. Plan → Stop 1

Draft the phase's tickets: title, acceptance points, builder + model with a one-line reason.
If the phase changes what users see, run `designer` and publish its preview as a private link.
If a ticket uses a library in a way you're not sure of, run `researcher` for the exact
installed version and put its notes in that ticket's brief.

**Stop 1:** show the ticket list, builder/model picks and the preview link; wait for approval.
This is the owner's highest-leverage look, so make it easy to read. Then:
1. create the issues and milestone (`issue-tracker.md`);
2. cut `phase-<n>-<slug>` from an up-to-date `main`.

### 2. Tests

1. For each ticket, run `test-writer`. Check `git diff --name-only` (only test folders).
   - **Brief:** list every acceptance point, and for each one the method or screen the test will
     exercise. A point with no testable hook gets one designed now (move the logic somewhere
     testable), or goes on the owner's manual checklist by name.
2. **Placeholders:** once all tests are written, add the types and methods they call as stubs
   that throw ("not implemented"). Then every test compiles and fails at run time, and one
   missing type can't hide every other test's errors.
3. Run the tests yourself and paste the real output.
4. Run `reviewer` in **test review** mode on all of the phase's tests.
   - Missing or wrong tests go back to `test-writer` (max 2 rounds).
   - Anything still serious after that stops the phase and goes to the owner.
5. Commit the tests locally (`test: failing tests for phase <n>`), with both Co-Authored-By trailers.

### 3. Build, ticket by ticket

Run the chosen builder. Then, yourself:
1. Run `git diff --name-only`. Anything outside that builder's folders gets undone and reported.
2. Run the build and the tests from the stack card. Paste what actually ran. Never use the
   builder's own pass/fail counts instead; builders have misreported them.
3. Run `reviewer` in **diff review** mode on that ticket's diff. Ask for a security pass if the
   ticket touches login, user data, payments, uploads or secrets.
4. Act on the findings:
   - **Serious finding** (a test touched or weakened, an ADR broken, an unasked dependency, the
     ticket not met, a security hole): stop at once and tell the owner. These need the owner's
     decision.
   - **Minor finding** (anything else, including a swallowed error or scope creep: it must be
     fixed but needs no decision): send it back to the same builder, at most 2 rounds.
   - **Still failing** after 2 rounds on Sonnet? Re-run the builder with `model: "opus"` (2 more
     rounds), then stop and ask.
   - A missing test the reviewer finds goes to `test-writer`, after the builder's round
     (never at the same time).
5. The ticket is done when tests pass and the reviewer has nothing open. Commit it locally,
   `<type>: <what changed> (#<n>)`, with both Co-Authored-By trailers.

### 4. Push and CI

After the last ticket:
1. Push `phase-<n>-<slug>` and open the PR (`Closes #a`, `Closes #b`, …).
2. Wait for CI. It runs the test command on GitHub. It must be green before Stop 2. A red CI is
   a failing test: fix it through the same builder/reviewer loop.

### 5. Explain + retro → Stop 2

Run `explainer` on the phase diff. **Stop 2** shows:
- its walkthrough;
- your trade-offs, and what was skipped or left unchecked;
- the reviewer findings and what was done about each;
- a short **retro**: what was clumsy, plus proposed edits to this file or the helpers;
- a Summary, and the PR link.

The owner reads it and says "merge". Merge only on that word, and then confirm with
`gh api repos/{owner}/{repo}/pulls/<n> --jq .merged`. Never deploy.

`/wrap-up` saves the retro items the owner approved.
