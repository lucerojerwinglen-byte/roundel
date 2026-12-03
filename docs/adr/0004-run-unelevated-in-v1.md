# 0004 — Run as a normal (non-admin) app in v1

- Status: active
- Date: 2026-12-03

## Context

A normal app's keyboard hook can't see keys while an app running as administrator has focus
(Task Manager, some installers). In that case Windows' own Alt+Tab appears. Running elevated fixes
that, but adds setup (Task Scheduler at login), and a bug in an admin app that reads every keystroke
is riskier.

## Decision

Run unelevated. Over admin windows, the user gets the normal switcher. That's rare day to day.

## Consequences

- Simple and safe. A "run elevated at login" setting can be added later if it gets annoying.
- The Ctrl+Alt+Del and UAC screens are out of reach for every app anyway.
