"""Masks of the Astral Kin Battlemage BM03 Frost Nova and BM04 Moon Prison light FX (22/12/2026).

Grey masks on black like every light-skill texture (LightBlob reads the red channel; colour comes from the material). Run from the repo root:
    python Tools/battlemage-frost-nova-moon-prison-masks.py
writes
  Assets/Resources/Sprites/fx/light-skill/bm-frost-nova/ice-crystal-shell.png
      faceted ice gem (4:5 quad) standing on its flat foot: translucent body (~0.3), bright outline, facet lines from the top point,
      a glint stripe; drawn over a frozen monster (BattlemageFrostNovaFx), the monster stays visible through it.
  Assets/Resources/Sprites/fx/light-skill/bm-moon-prison/crescent-pillar.png
      tall crescent blade "(" (1:3 quad, standing on its foot): thick in the middle, pointed at both ends, bright inner ridge and a soft
      halo; the lunar pillars of the cage (BattlemageMoonPrisonFx), mirrored in code for the right-hand side.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Sprites", "fx", "light-skill")


def _grid(w, h):
    y, x = np.mgrid[0:h, 0:w]
    return x / (w - 1) * 2 - 1, 1 - y / (h - 1) * 2  # x -1..1 left->right, y -1..1 bottom->top


def _seg_dist(x, y, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = np.clip(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1)
    return np.hypot(x - (ax + t * dx), y - (ay + t * dy))


def _poly_inside(x, y, pts):
    """Signed-ish inside test of a convex polygon (counter-clockwise points): min distance to the edges, negative outside."""
    d = np.full(x.shape, 9.0)
    n = len(pts)
    for i in range(n):
        ax, ay = pts[i]; bx, by = pts[(i + 1) % n]
        ex, ey = bx - ax, by - ay
        ln = np.hypot(ex, ey)
        d = np.minimum(d, ((x - ax) * ey - (y - ay) * ex) / ln * -1)  # left of the edge = inside for CCW
    return d


def ice_crystal_shell(w=128, h=160):
    x, y = _grid(w, h)
    pts = [(0.0, 0.97), (-0.82, 0.42), (-0.9, -0.62), (-0.5, -0.95), (0.5, -0.95), (0.9, -0.62), (0.82, 0.42)]
    d = _poly_inside(x, y, pts)
    inside = np.clip(d / 0.03, 0, 1)
    edge = np.exp(-(d / 0.035) ** 2) * (d > -0.06)
    facets = np.zeros_like(x)
    for (bx, by) in ((-0.82, 0.42), (-0.38, -0.95), (0.38, -0.95), (0.82, 0.42), (0.0, -0.95)):
        facets = np.maximum(facets, np.exp(-(_seg_dist(x, y, 0.0, 0.97, bx, by) / 0.022) ** 2))
    facets = np.maximum(facets, np.exp(-(_seg_dist(x, y, -0.86, 0.0, 0.86, 0.0) / 0.018) ** 2) * 0.5)
    left = np.where(x < -0.2, 0.08, 0.0)                                       # darker left facet, lighter right
    glint = np.exp(-(((x - 0.45) * 0.8 + (y - 0.15) * 0.6) / 0.06) ** 2) * np.clip(1 - np.abs(y - 0.15) / 0.6, 0, 1) * 0.45
    body = 0.26 + 0.12 * (y + 1) / 2 - left
    out = inside * (body + facets * 0.32 + glint) + edge * 0.95
    return np.clip(out, 0, 1)


def crescent_pillar(w=96, h=288):
    x, y = _grid(w, h)
    u = x * (w / h)                                                            # real aspect: u -0.33..0.33, y -1..1
    ax, ra = 1.0, 1.25                                                        # outer circle (left edge = the blade's back)
    bx, rb = 1.499, 1.619                                                        # cut-out circle (the blade's hollow)
    da = np.hypot(u - ax, y) - ra
    db = np.hypot(u - bx, y) - rb
    blade = np.minimum(-da, db)                                                # inside A and outside B
    taper = np.clip((0.99 - np.abs(y)) / 0.05, 0, 1)
    body = np.clip(blade / 0.012, 0, 1) * taper
    ridge = np.exp(-((db - 0.05) / 0.03) ** 2) * body * 0.35                   # bright line along the inner edge
    halo = np.exp(-(np.maximum(blade, -1) * -1 / 0.05) ** 2) * (blade < 0) * taper * 0.25
    tips = np.zeros_like(x)
    for ty in (0.93, -0.93):
        tips = np.maximum(tips, np.exp(-((u - (ax - np.sqrt(max(ra * ra - ty * ty, 0)))) ** 2 + (y - ty) ** 2) / 0.0025) * 0.5)
    return np.clip(body * (0.72 + 0.2 * (1 - np.abs(y))) + ridge + halo + tips, 0, 1)


def save(rel, arr):
    path = os.path.join(ROOT, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    g = (np.clip(arr, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(np.stack([g, g, g], -1), "RGB").save(path)
    print("wrote", os.path.normpath(path), g.shape)


if __name__ == "__main__":
    save("bm-frost-nova/ice-crystal-shell.png", ice_crystal_shell())
    save("bm-moon-prison/crescent-pillar.png", crescent_pillar())
