"""Shared collision builder for the three XIII Ophiuchus painted maps (06/12/2026: Nameless Sanctuary, Ruins of the First World, Nullstar Wastes),
read through their rows modules by Tools/build-willowbrook-village-painted.py rows <nameless|ruins|nullstar>. Same method as Tools/nacreveil_palace_rows.py:

1. per-pixel colour classifier on the INSTALLED painting (32 px / tile sample), each map passes its own `floor(hue, sat, val)` mask; a tile opens when
   >= open_frac of its inner 26 x 26 px is floor;
2. 1-tile holes in open floor (a pebble, a flower tuft) open when 3+ sides are open (walk-through decor, map rule 3);
3. hand overrides read on the zoomed solids crops, in order: FORCE_SOLID, FORCE_OPEN, POST_SOLID;
4. the 3 HUD rows and the border (except EDGE_OPEN) solid; every open tile not connected to START closes (flood fill, map rule 6).
PAINT is emitted as 1x1 rects.  p ground  T solid.
"""
import os
import numpy as np
from PIL import Image


def grid(painting, w, h, start, floor, open_frac=0.55, force_solid=(), force_open=(), post_solid=(), edge_open=(), noflood=False, tile_ok=None):
    """tile_ok(mean, std) of a tile's luminance (0-255, inner 26 px): optional extra test, e.g. smooth light paving vs busy ruins / rubble."""
    import cv2
    im = Image.open(painting).convert("RGB").resize((w * 32, h * 32), Image.LANCZOS)
    a = cv2.GaussianBlur(np.asarray(im).astype(np.float32), (0, 0), 1.0)
    hsv = cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_RGB2HSV)
    m = floor(hsv[..., 0], hsv[..., 1], hsv[..., 2])
    share = m.astype(np.float32).reshape(h, 32, w, 32)[:, 3:29, :, 3:29].mean((1, 3))
    g = [["p" if share[y, x] >= open_frac else "T" for x in range(w)] for y in range(h)]
    if tile_ok is not None:
        lum = np.asarray(im.convert("L")).astype(np.float32).reshape(h, 32, w, 32)[:, 3:29, :, 3:29]
        mean, std = lum.mean((1, 3)), lum.std((1, 3))
        for y in range(h):
            for x in range(w):
                if g[y][x] == "p" and not tile_ok(mean[y, x], std[y, x]): g[y][x] = "T"

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(h - 1, y1) + 1):
                for x in range(max(0, x0), min(w - 1, x1) + 1): g[y][x] = ch
    for _ in range(2):
        o = [[g[y][x] == "p" for x in range(w)] for y in range(h)]
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                if g[y][x] == "T" and o[y - 1][x] + o[y + 1][x] + o[y][x - 1] + o[y][x + 1] >= 3: g[y][x] = "p"
    fill(force_solid, "T"); fill(force_open, "p"); fill(post_solid, "T")
    for y in range(h):
        for x in range(w):
            if y >= h - 3 or ((x in (0, w - 1) or y == 0) and (x, y) not in edge_open): g[y][x] = "T"
    if noflood or os.environ.get("XIII_NOFLOOD"): return g
    seen, st = set(), [start]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < w and 0 <= y < h) or g[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(h):
        for x in range(w):
            if g[y][x] == "p" and (x, y) not in seen: g[y][x] = "T"
    return g


def paint(g):
    return [(ch, x, y, x, y) for y, row in enumerate(g) for x, ch in enumerate(row) if ch != "T"]


def finish(rows, w, h, start, force_solid=(), force_open=(), post_solid=(), edge_open=()):
    """Overrides, HUD rows / border and flood fill on an already drawn grid (rows of 'p' / 'T')."""
    g = [list(r) for r in rows]

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(h - 1, y1) + 1):
                for x in range(max(0, x0), min(w - 1, x1) + 1): g[y][x] = ch
    fill(force_solid, "T"); fill(force_open, "p"); fill(post_solid, "T")
    for y in range(h):
        for x in range(w):
            if y >= h - 3 or ((x in (0, w - 1) or y == 0) and (x, y) not in edge_open): g[y][x] = "T"
    if os.environ.get("XIII_NOFLOOD"): return g
    seen, st = set(), [start]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < w and 0 <= y < h) or g[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(h):
        for x in range(w):
            if g[y][x] == "p" and (x, y) not in seen: g[y][x] = "T"
    return g
