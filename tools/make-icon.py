"""Draws the Roundel app icon (ADR 0007, approved 2026-12-04: Pop-out, steel blue)
and writes src/WeaponWheel/Assets/roundel.ico plus a 512 px roundel.png.

Run:  python tools/make-icon.py      (needs Pillow: pip install pillow; dev-only, not shipped)
Same artwork as the approved preview: dark tile, eight slices around an open centre,
one slice (top-right) lit and stepped forward.
"""
import math
from pathlib import Path
from PIL import Image, ImageDraw

TILE, SLICE, LIT = "#1F2937", "#E5E9F0", "#3B6EA5"
MASTER = 2048  # draw big, then shrink: smooth edges at every size
SIZES = [16, 24, 32, 48, 64, 128, 256]
OUT = Path(__file__).resolve().parent.parent / "src" / "WeaponWheel" / "Assets"


def arc_polygon(r_in, r_out, a0, a1, ox, oy, k):
    """A ring slice as a polygon, in 100x100 units scaled by k."""
    pts = []
    steps = 40
    for i in range(steps + 1):
        a = math.radians(a0 + (a1 - a0) * i / steps)
        pts.append((50 + ox + r_out * math.cos(a), 50 + oy + r_out * math.sin(a)))
    for i in range(steps, -1, -1):
        a = math.radians(a0 + (a1 - a0) * i / steps)
        pts.append((50 + ox + r_in * math.cos(a), 50 + oy + r_in * math.sin(a)))
    return [(x * k, y * k) for x, y in pts]


def draw_master():
    k = MASTER / 100
    img = Image.new("RGBA", (MASTER, MASTER), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, MASTER - 1, MASTER - 1], radius=22 * k, fill=TILE)
    gap = 4
    for i in range(8):
        c = -90 + 45 * i
        a0, a1 = c - 22.5 + gap / 2, c + 22.5 - gap / 2
        if i == 1:  # the lit slice steps forward
            ox, oy = 4.5 * math.cos(math.radians(c)), 4.5 * math.sin(math.radians(c))
            d.polygon(arc_polygon(15, 42, a0, a1, ox, oy, k), fill=LIT)
        else:
            d.polygon(arc_polygon(15, 36, a0, a1, 0, 0, k), fill=SLICE)
    return img


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    master = draw_master()
    frames = [master.resize((s, s), Image.LANCZOS) for s in SIZES]
    frames[-1].save(OUT / "roundel.ico", format="ICO", sizes=[(s, s) for s in SIZES],
                    append_images=frames[:-1])
    master.resize((512, 512), Image.LANCZOS).save(OUT / "roundel.png")
    print("wrote", OUT / "roundel.ico")
