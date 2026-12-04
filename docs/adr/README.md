# ADR index

Read this first, then open only the ADRs that touch the area you're working in. One line
per ADR: number, gist, status. Statuses: **active**; **amended by NNNN** (still holds,
read both); **RETIRED by NNNN** (the feature it decided is gone); **SUPERSEDED by NNNN**
(replaced — read the newer one instead). When you add an ADR, add its line here.

- [0001](0001-csharp-wpf-dotnet8.md) — C# + WPF on .NET 8; native DWM live previews; logic in Core — active
- [0002](0002-eight-fixed-slices-one-per-app.md) — 8 fixed slices, one per app, pinned + recent, More slice — active
- [0003](0003-gesture-and-keys.md) — Hover or Tab, release Alt to switch, 100 ms quick tap, key map — active
- [0004](0004-run-unelevated-in-v1.md) — Run unelevated; normal switcher appears over admin windows — active
- [0005](0005-look-game-feel-own-design.md) — Game-wheel feel, own look: disc + steel blue (was dark glass + teal), crisp disc with pop-out aim, dim only — active, amended 2026-12-04
- [0006](0006-orchestrator-and-helpers.md) — Main session orchestrates helper subagents; work in phases — amended by 0008
- [0007](0007-product-name-roundel-and-distribution.md) — Product name Roundel; public free download as a self-contained Inno Setup installer, unsigned; icon = sliced disc + one accent — active
- [0008](0008-adopt-master-playbook.md) — Adopt master playbook: two stops, frontend\/backend builders, folder guard, CI — active
- [0009](0009-per-user-installer-and-folder-publish.md) — Per-user installer (no admin), startup by shortcut, English-only folder publish, pins kept on uninstall — active
