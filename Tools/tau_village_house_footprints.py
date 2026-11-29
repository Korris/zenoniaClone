"""Solid footprints of the Willowbrook houses read from their sprites (V6 compact town, 27/11/2026).

Why: V6 has houses turned 45 degrees (front facing south-east / south-west, user: "nhà chéo mặt"), whose ground contact is a V, not a rectangle.
The footprint follows the sprite: per tile column under the sprite, the lowest opaque pixel of that column is the building's foot there and the
column is solid from that foot `depth` tiles up (a staircase along the diagonal walls). Columns whose opaque run is under MIN_RUN tiles (a barrel,
a flower pot, a sign leg sticking out at the edge) stay walkable. Front-facing houses get the same treatment (their foot line is flat).

The sprite is the cut PNG (Assets/ArtLibrary/maps/taurus/props/cut/<name>.png) scaled to SIZE width (tiles), drawn by MapScenery with its bottom
centre at (tx + fw / 2, ty + 1): the same geometry Tools/place-tau-25d-props.py writes.
"""
import math
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CUT = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut")
MIN_RUN = 1.6      # tiles of opaque sprite a column needs to count as building
MAX_FOOT_RISE = 0.35   # share of the sprite height a column's foot may sit above the sprite bottom (a turned house's side corners rise ~20-30 %)


def sprite_alpha(name):
    """Alpha of the cut PNG as floats 0..1 (rows top -> bottom), or None when there is no art yet."""
    p = os.path.join(CUT, name + ".png")
    if not os.path.exists(p): return None
    return np.asarray(Image.open(p).convert("RGBA"))[..., 3].astype(np.float32) / 255.0


def footprint(name, tx, ty, fw, width_tiles, depth_frac):
    """Solid tiles {(x, y)} of house `name` standing on bottom-left tile (tx, ty) with FootW fw, sprite `width_tiles` wide.
    depth_frac: solid depth as a share of the sprite height (north houses ~0.6, houses whose back faces a street ~0.85)."""
    a = sprite_alpha(name)
    if a is None: return set()
    h_px, w_px = a.shape
    cols = np.nonzero(a.max(0) > 0.16)[0]
    ppt = (cols[-1] - cols[0] + 1) / float(width_tiles)            # px per tile of the art at its game size
    cx_px = w_px / 2.0                                              # the sprite is drawn centred on tx + fw / 2
    centre = tx + fw / 2.0
    depth = max(2, int(round(h_px / ppt * depth_frac)))
    out = set()
    for x in range(int(math.floor(centre - w_px / ppt / 2)), int(math.ceil(centre + w_px / ppt / 2))):
        px0 = int(cx_px + (x - centre) * ppt); px1 = int(cx_px + (x + 1 - centre) * ppt)
        band = a[:, max(0, px0):min(w_px, px1)]
        if band.size == 0: continue
        col = band.max(1) > 0.5
        ys = np.nonzero(col)[0]
        if len(ys) == 0 or (ys[-1] - ys[0] + 1) / ppt < MIN_RUN: continue
        if (h_px - 1 - ys[-1]) > MAX_FOOT_RISE * h_px: continue        # a hanging banner / sign: its lowest pixel floats well above the ground
        foot = ty - int(math.floor((h_px - 1 - ys[-1]) / ppt + 0.35))   # tile row of this column's foot (0.35: a sliver of wall over a row does not take it)
        for y in range(foot - depth + 1, foot + 1): out.add((x, y))
    return out
