# Orchestrator playbook

You, the main session, are the orchestrator. `senior-loop.md` is still the rulebook (tests first,
no weakened tests, no fabricated output, scope, version control). This file only says **who
does which step** when work runs as a phase. Why: [ADR 0006](../adr/0006-orchestrator-and-helpers.md).

If the owner says **"solo mode"**, ignore this file and work the ticket yourself under the
senior loop. If the owner says **"fast mode"**, keep only stop 4 for that session.

## Helpers (`.claude/agents/`)

| Helper | Model | Writes to | Job |
|---|---|---|---|
| `test-writer` | Sonnet 5.5 | `tests/` only | Failing xUnit tests from the acceptance check |
| `builder-light` | Sonnet 5.5 | `src/` only | Make the tests pass: clear, contained tickets |
| `builder-heavy` | Opus 5.5 | `src/` only | Make the tests pass: Win32/interop, tricky bugs, many files |
| `reviewer` | Opus 5.5 | nothing | Check the diff against ticket, ADRs, senior loop |
| `explainer` | Haiku 5.5 | nothing | Plain-words walkthrough of the phase |
| `researcher` | Sonnet 5.5 | nothing | Look up APIs/docs, only when a ticket needs it |

No helper runs git. Give every helper the issue number, the acceptance check and the file
paths it needs, so it doesn't have to search.

## A phase, step by step

1. **Plan.** Draft the phase's tickets (title, acceptance check, Builder pick with a one-line
   reason). **Stop 1:** show the list; wait for approval. Then create the issues and the
   milestone (`issue-tracker.md`) and cut `phase-<n>-<slug>` from an up-to-date `main`.
2. **Tests.** For each ticket, run `test-writer`. Check `git diff --name-only` (only `tests/`),
   then run `dotnet test` and confirm each new test fails for the right reason.
   - **Brief:** list every acceptance point, and for each one the Core method the test will
     call. A point with no testable method gets one designed now (move logic into Core), or
     goes on the owner's manual checklist by name. (Phase 4: #8's "switch to the window shown"
     had no test because the brief left it out.)
   - **One test-writer at a time.** Two at once lock each other's build output (CS2012).
   - **Placeholders.** Once all tests are written, add the Core types and methods they call
     as stubs that `throw new NotImplementedException()`, so every test compiles and fails at
     run time. Without them, one missing type hides every other test's compile errors.
   **Stop 2:** show every failing test and its real output; wait for approval. Approving
   stop 2 also allows a local commit per ticket in step 3 (never a push).
3. **Build, ticket by ticket.** Run the chosen Builder. Then, yourself:
   - `git diff --name-only`: anything outside `src/` gets undone and reported to the owner.
   - `dotnet build` and `dotnet test`: paste what actually ran.
   - Run `reviewer` on that ticket's diff.
   - **Serious finding** (a test edited or weakened, an ADR broken, an unasked dependency,
     the ticket not met): stop at once and tell the owner. These need the owner's decision.
   - **Minor finding** (anything else, including a swallowed error or scope creep: it must be
     fixed, but needs no decision): send it back to the same Builder, at most 2 rounds. Still failing
     after 2 with `builder-light`? Hand the ticket to `builder-heavy` (2 more rounds), then
     stop and ask.
   - A missing test the Reviewer finds goes to `test-writer`, after the Builder's round
     (never at the same time).
   - The ticket is done when tests pass and the Reviewer has nothing open. Commit it locally,
     `<type>: <what changed> (#<n>)` with both Co-Authored-By trailers. Committing between
     tickets keeps each ticket's diff clean when tickets share files.
4. **Stop 3:** all Reviewer findings for the phase, what was fixed, what's left.
5. **Explain.** Run `explainer` on the phase diff. **Stop 4:** its walkthrough, plus your
   own trade-offs and what was skipped or unchecked, then a Summary. Propose the PR
   (`Closes #a`, `Closes #b`, …). Push and PR only when the owner says so.

After a phase, if something went wrong or felt clumsy, hold a short retro with the owner and
update this file. The pilot (Phase 4, 2026-12-04) added the brief, one-at-a-time, placeholder
and local-commit rules above.
