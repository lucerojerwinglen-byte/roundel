# 0005 — Look: game-wheel feel, our own design (dark glass + teal)

- Status: active, amended 2026-12-04 (icon colours; see the end)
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
