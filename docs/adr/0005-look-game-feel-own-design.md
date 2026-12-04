# 0005 — Look: game-wheel feel, our own design (disc + steel blue; was dark glass + teal)

- Status: active, amended 2026-12-04 five times (icon colours; disc look + steel blue; blur method; crisp disc + pop-out; dim only — see the end)
- Date: 2026-12-03

## Context

The owner wants the feel of the GTA weapon wheel. Copying a specific game's art, icons, fonts or
branding would make it a clone and cause problems once the repo goes public.

## Decision

- Match the **interaction** (hold, flick, release; lit slice; count badge; centre label with
  `‹ n / m ›`; dim + blur behind; snappy open) using general radial-menu patterns.
- Own visuals, chosen from the clickable preview (private canvas
  https://claude.ai/artifact/Y1qGuXTwxc68ao4vNq6Jre, "Dark glass" artboard): dark translucent slices,
  a darker centre disc, the selected slice solid **teal #0D9488** with white text, and real app icons from Windows.
- No Rockstar or GTA art, fonts, colours or names.

## Consequences

- Slices hold app icons, so the content is naturally ours.

## Amendment (2026-12-04, ticket #7)

Real app icons keep their own colours on every slice, including the selected teal one. The
"white icon" came from the preview's line-drawn placeholder icons; a white silhouette of a real
app icon is harder to recognise, and the owner chose recognisable over a perfect match.

## Amendment (2026-12-04, Phase 5 ticket #18)

The owner chose a new look from the private preview
https://claude.ai/artifact/VTs6LjpSTJ11bouWHRnA81 (the "disc look", from his own reference
screenshots of a radial switcher):

- One solid dark disc with thin dividers and a dark rim, replacing separate glass wedges.
- Accent changes from teal #0D9488 to **steel blue**: the selected slice is a steel-blue fill
  (#233247 inside to #5E80AD at the rim); a glowing **current-app arc** (#4F8DF0) on the
  outer edge marks the app in front when the wheel opened.
- Each slice shows its slot number under the icon (`3 / 7`); an empty slot shows only a faint number.
- Centre: app name in a bold condensed face, window title, the live thumbnail (kept), `‹ n / m ›`.
- Stronger dim + blur behind (#16) (blur removed in #23).
- No APPS / PINNED tabs: pins stay in the one wheel (ADR 0002) and Q/E keep cycling windows (ADR 0003).
- Blur (removed in #23, see the last amendment) (owner choice 2026-12-04, #16): a separate full-screen backdrop window blurs the desktop with the
  undocumented `SetWindowCompositionAttribute` acrylic accent. Windows has no supported blur-behind for a
  never-active window. A WPF dim layer (0.5, 160 ms ease-out) fades on top of it. If the call fails, or
  "Transparency effects" is off, it falls back to dim only. Trade-off: a Windows update could silently drop
  the blur; the dim keeps working.

## Amendment (2026-12-04, Phase 5 ticket #22)

The owner compared three refinements of the disc in the private preview
https://claude.ai/artifact/BUzn6yk6VRHJ9Xau4d8fzb and chose a mix: option A's finish (disc lit from the top, fine rim
highlight, steel ring round the hub, shorter and fainter dividers, 46 px icons) plus option B's pop-out (the aimed
slice slides 10 px out with a steel glow, a bright edge and a 54 px icon, eased over 160 ms). B's dimming of the
other icons was left out so they stay easy to recognise. The wheel window grows from 560 to 600 DIP so the pop-out
and glow aren't clipped; the wheel itself keeps its size.

## Amendment (2026-12-04, Phase 5 ticket #23)

The owner compared dim + blur, dim only and blur only in the private preview
https://claude.ai/artifact/BUzn6yk6VRHJ9Xau4d8fzb and chose dim only, because it feels more seamless and smooth as an
Alt+Tab replacement. The acrylic blur and its undocumented API (`SetWindowCompositionAttribute`) are removed, which also
removes the risk that a Windows update silently drops the blur. The 0.5 dim and its 160 ms fade are unchanged.
