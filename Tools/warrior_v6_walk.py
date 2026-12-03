"""Walk of the v6 Warrior layered test skin (01/12/2026; Tools/build-warrior-v6-layered-skin.py): 8-frame walk cycle per Dir8 dir, HEADLESS
weaponless bodies drawn by ChatGPT directly (walk/src/, reference = the headless idle of the same picture group), head layer + sword /
shield as in idle.

Fit per dir (new drawings, not edits): one scale for the 8 frames = the headless idle body's neck-top -> sole height over the 75th
percentile of the frames' heights (the up frames stand a bit taller than the down frames); every frame's lowest foot on feetY (a walk
always has a foot on the ground: the bob is in the drawing); x = the chest band centred on the idle chest band (the body walks in place).
Fists: dark glove blobs tracked frame to frame from the idle fists (right = sword, left = shield); WALK_FIX overrides by eye.
Game: HeroController plays walk at cls.WalkCycleMs (600 ms) / frames, so 8 frames = 75 ms each, like the repo's 8-frame Warrior walk.
"""
import os

import numpy as np
from scipy import ndimage

import warrior_v6_layered_cells as C
import warrior_v6_head_layer as HL

FRAMES = 8
WALK_SRC = [
    ("wv6walk-down-1.png", 1, [(0, 0)]),
    ("wv6walk-right-1.png", 2, [(0, 1), (1, 2)]),
    ("wv6walk-upright-1.png", 1, [(0, 3)]),
    ("wv6walk-left-1.png", 2, [(0, 7), (1, 6)]),
    ("wv6walk-back-1.png", 2, [(0, 5), (1, 4)]),
]
WALK_FIX = {}  # {(dir, frame): ((rx, ry), (lx, ly))} fist corrections read on the grid


def _height(cell):
    ys = np.nonzero((cell[..., 3] > 128).any(1))[0]
    return ys.max() - ys.min() + 1


def _chest_cx(cell, neck_y):
    band = cell[int(neck_y) + 25:int(neck_y) + 70, :, 3] > 128
    xs = np.nonzero(band.any(0))[0]
    return (xs.min() + xs.max()) / 2.0


def place(fig, k, cx_target, neck_ref_y):
    """Cell with fig scaled by k, lowest px on FEET, chest band centred on cx_target."""
    r = C.resize(fig, k)
    y0 = C.FEET - r.shape[0] + 1
    tmp = np.zeros((C.CELL_H, C.CELL_W * 2, 4), np.uint8)
    x0 = C.CELL_W // 2
    tmp[max(0, y0):y0 + r.shape[0], x0:x0 + r.shape[1]] = r[max(0, -y0):]
    ny = HL.neck_top(tmp)[1]
    dx = int(round(cx_target - _chest_cx(tmp, ny))) + x0
    cell = np.zeros((C.CELL_H, C.CELL_W, 4), np.uint8)
    xs0, xs1 = max(0, dx), min(C.CELL_W, dx + r.shape[1])
    ys0 = max(0, y0)
    cell[ys0:y0 + r.shape[0], xs0:xs1] = r[max(0, -y0):, xs0 - dx:xs1 - dx]
    return cell


def cells(idle_bodies):
    """{Dir8: [8 headless walk cells]} for the pictures that exist; idle_bodies = {Dir8: headless idle cell}."""
    out = {}
    for name, nrows, dirs in WALK_SRC:
        p = os.path.join(C.SRC, "walk/src", name)
        if not os.path.exists(p):
            continue
        rr = C.rows(C.key_figures(p), nrows)
        for r, d in dirs:
            figs = rr[r]
            ib = idle_bodies[d]
            n0 = HL.neck_top(ib)
            k = _height(ib) / float(np.percentile([f.shape[0] for f in figs], 75))
            cx = _chest_cx(ib, n0[1])
            out[d] = [place(f, k, cx, n0[1]) for f in figs[:FRAMES]]
    return out


def gloves(cell):
    """Centres (x, y) of dark low-saturation blobs below the neck (glove candidates)."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    a = cell[..., 3] > 128
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    dark = a & (mx < 0.30) & (sat < 0.55)
    ny = HL.neck_top(cell)[1]
    dark[:int(ny) + 20] = False
    dark[int(ny) + 190:] = False
    dark = ndimage.binary_opening(dark, iterations=2)
    lab, n = ndimage.label(dark)
    res = []
    for i in range(1, n + 1):
        m = lab == i
        s = m.sum()
        if 120 <= s <= 2600:
            cy, cx = ndimage.center_of_mass(m)
            res.append((cx, cy))
    return res


def match(cell, patch, prev, rng=60):
    """Centre of the best match of patch (RGBA, centred on a fist) in cell within rng px of prev: mean RGB difference over the patch's
    opaque px, plus a penalty for transparent px under it."""
    ph, pw = patch.shape[:2]
    m = patch[..., 3] > 128
    pr = patch[..., :3].astype(np.float32)
    best = None
    for y in range(int(prev[1]) - rng, int(prev[1]) + rng + 1, 2):
        for x in range(int(prev[0]) - rng, int(prev[0]) + rng + 1, 2):
            y0, x0 = y - ph // 2, x - pw // 2
            if y0 < 0 or x0 < 0 or y0 + ph > cell.shape[0] or x0 + pw > cell.shape[1]:
                continue
            win = cell[y0:y0 + ph, x0:x0 + pw]
            err = np.abs(win[..., :3].astype(np.float32) - pr)[m].mean() + 120.0 * (win[..., 3][m] < 128).mean()
            err += 0.15 * np.hypot(x - prev[0], y - prev[1])
            if best is None or err < best[0]:
                best = (err, x, y)
    return (best[1], best[2]) if best else prev


def fists(walk, idle_fists, idle_bodies, half=20):
    """{Dir8: [(R, L) x 8]}: each fist = the best match of the idle fist patch (headless idle body) near its position in the previous frame
    (first frame: near the idle fist); WALK_FIX overrides by eye."""
    out = {}
    for d, frames in walk.items():
        pats = []
        for xy in idle_fists[d]:
            x, y = int(round(xy[0])), int(round(xy[1]))
            pats.append(idle_bodies[d][y - half:y + half, x - half:x + half])
        prev = list(idle_fists[d])
        seq = []
        for f, cell in enumerate(frames):
            cur = tuple(match(cell, pats[i], prev[i]) for i in range(2))
            cur = WALK_FIX.get((d, f), cur)
            seq.append(cur)
            prev = list(cur)
        out[d] = seq
    return out
