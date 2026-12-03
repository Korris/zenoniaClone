"""Cells of the v6 Warrior LAYERED test skin (01/12/2026; Tools/build-warrior-v6-layered-skin.py): weaponless body frames cut from ChatGPT
pictures on a flat magenta key, scaled to the game cell (406 x 510, feet 498) so the head is the size of the approved v6 idle.

Sources (Assets/ArtLibrary/classes/warrior/trickster-v6/):
  bare/src/wv6atk-idle-bare-{down,right3,left4}-1.png  weaponless idle (ChatGPT edit of the approved idle: sword + shield removed)
  attack/src/wv6atk-<group>-1.png                      weaponless 5-pose slash strips, one row per dir (ATTACK_SRC)
Scale: idle = the whole-figure test (class-whole-test-skin.py): chin -> sole of the group's front figure = 0.549 * HEIGHT. Attack = the idle
scale of the same group x (idle head px / attack head px), head = hair top -> chin of the face rows (one scale per picture: back rows have
no chin). Placement: feet on feetY, the head box centre on the idle head centre of the same dir (the body moves, the head stays).
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-v6")
CELL_W, CELL_H, FEET = 406, 510, 498
HEIGHT = 435  # in-game height of the approved v6 idle (pending-tasks 01/12: --height 435)
GROUPS = {"down": [0], "right3": [1, 2, 3], "left4": [7, 6, 5, 4]}  # Dir8 per figure, left to right (idle pictures)
POSES = 5
# attack pictures: (file, rows in the picture, [(row, Dir8)], face rows used for the head size); rows top to bottom, 5 poses per row
# (wv6atk-right3-1 row 2 was meant as up-right but shows the face: unused, redrawn as wv6atk-upright-1)
ATTACK_SRC = [
    ("wv6atk-down-1.png", 1, [(0, 0)], [0]),
    ("wv6atk-right3-1.png", 3, [(0, 1), (1, 2)], [0, 1]),
    ("wv6atk-upright-1.png", 1, [(0, 3)], []),
    ("wv6atk-left4-1.png", 2, [(0, 7), (1, 6)], [0, 1]),
    ("wv6atk-upleft-up-2.png", 2, [(0, 5), (1, 4)], []),
]
FACE_DIRS = (0, 1, 2, 6, 7)


def key_figures(path):
    """RGBA figures of a picture on a flat key (key colour = median of the corners), each with its box centre: [(fig, cx, cy, x0, y0)]."""
    im = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    corners = np.concatenate([im[:10, :10].reshape(-1, 3), im[:10, -10:].reshape(-1, 3), im[-10:, :10].reshape(-1, 3), im[-10:, -10:].reshape(-1, 3)])
    key = np.median(corners, 0)
    dist = np.sqrt(((im - key) ** 2).sum(-1))
    a = np.clip((dist - 70.0) / 70.0, 0.0, 1.0)
    rgb = im.copy()
    if key[0] > 150 and key[2] > 150 and key[1] < 120:  # magenta spill on soft edges: R, B no higher than G + margin there
        edge = a < 0.999
        cap = rgb[..., 1] + 40
        rgb[..., 0] = np.where(edge, np.minimum(rgb[..., 0], np.maximum(cap, rgb[..., 0] * a)), rgb[..., 0])
        rgb[..., 2] = np.where(edge, np.minimum(rgb[..., 2], cap), rgb[..., 2])
    solid = a > 0.5
    lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=5))
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    out = []
    for i in range(1, n + 1):
        if sizes[i - 1] < 4000:
            continue
        ys, xs = np.nonzero((lab == i) & solid)
        x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
        f = np.dstack([rgb[y0:y1, x0:x1], a[y0:y1, x0:x1] * 255.0]).clip(0, 255).astype(np.uint8)
        f[lab[y0:y1, x0:x1] != i] = 0
        out.append((f, (x0 + x1) / 2.0, (y0 + y1) / 2.0, x0, y0))
    return out


def rows(figs, nrows, full=False):
    """Figures grouped into nrows rows (by box centre y, top to bottom), each row sorted left to right."""
    ys = np.array([f[2] for f in figs])
    order = np.argsort(ys)
    per = len(figs) // nrows
    out = []
    for r in range(nrows):
        idx = order[r * per:(r + 1) * per]
        out.append([figs[i] if full else figs[i][0] for i in sorted(idx, key=lambda i: figs[i][1])])
    return out


def skin(fig):
    """Skin pixels (same test as female_baked_figures.skin: hue 3-40 deg, sat 0.08-0.5, bright)."""
    rgb = fig[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = np.maximum(mx - mn, 1e-6)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60.0
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    return (fig[..., 3] > 128) & (hue >= 3) & (hue <= 40) & (sat > 0.08) & (sat < 0.5) & (mx > 0.62)


def chin(fig):
    """Chin row: bottom of the largest skin blob centred in the upper 60 % (the face)."""
    h = fig.shape[0]
    lab, n = ndimage.label(skin(fig))
    best, bs = None, 0
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is not None and (sl[0].start + sl[0].stop) / 2.0 < 0.6 * h:
            s = (lab[sl] == i).sum()
            if s > bs:
                best, bs = i, s
    return int(np.nonzero((lab == best).any(1))[0].max()) + 3 if best else int(0.45 * h)


def resize(a, k):
    return np.array(Image.fromarray(a).resize((max(1, round(a.shape[1] * k)), max(1, round(a.shape[0] * k))), Image.LANCZOS))


def head_cx(fig, k=1.0):
    """Centre x of the top 35 % of the figure (hair + face), scaled by k."""
    top = fig[:int(0.35 * fig.shape[0]), :, 3] > 128
    xs = np.nonzero(top.any(0))[0]
    return (xs.min() + xs.max()) / 2.0 * k


def hair_w(cell):
    """Width of the top 120 px of the figure (hair + head) in a cell."""
    a = cell[..., 3] > 128
    top = np.nonzero(a.any(1))[0].min()
    xs = np.nonzero(a[top:top + 120].any(0))[0]
    return xs.max() - xs.min()


# (anim, Dir8, pose) -> (source picture, k, ox, oy): cell px = source px * k + (ox, oy) (warrior_v6_head_layer registers edits with it)
PLACE = {}


def paste(fig, k, head_x, key=None, src=None):
    """Cell with fig scaled by k, feet on FEET, its head centre at head_x. key / src = ((anim, d, pose), (picture path, fig x0, fig y0)):
    records the source -> cell mapping in PLACE."""
    r = resize(fig, k)
    y0 = FEET - r.shape[0] + 1
    x0 = int(round(head_x - head_cx(r)))
    if key is not None:
        ky, kx = r.shape[0] / float(fig.shape[0]), r.shape[1] / float(fig.shape[1])
        PLACE[key] = (src[0], (kx + ky) / 2.0, x0 - src[1] * kx, y0 - src[2] * ky)
    cell = np.zeros((CELL_H, CELL_W, 4), np.uint8)
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(CELL_H, y0 + r.shape[0]), min(CELL_W, x0 + r.shape[1])
    cell[ys0:ys1, xs0:xs1] = r[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return cell


def idle_cells():
    """({Dir8: cell}, {group: (k, head px in source)}, {Dir8: head centre x in the cell}, {Dir8: figure height in game px}) of the weaponless idle."""
    cells, scale, hx, hgt = {}, {}, {}, {}
    chin_sole = 0.549 * HEIGHT
    for g, ids in GROUPS.items():
        path = os.path.join(SRC, "bare/src/wv6atk-idle-bare-%s-1.png" % g)
        full = sorted(key_figures(path), key=lambda f: f[1])
        figs = [f[0] for f in full]
        f0 = figs[0]
        c0 = chin(f0)
        k = chin_sole / float(f0.shape[0] - c0)
        scale[g] = (k, c0)
        for f, d, ff in zip(figs, ids, full):
            cells[d] = paste(f, k, CELL_W / 2.0 + (head_cx(f, k) - f.shape[1] * k / 2.0), ("idle", d, 0), (path, ff[3], ff[4]))
            hx[d] = CELL_W / 2.0 + (head_cx(f, k) - f.shape[1] * k / 2.0)
            hgt[d] = f.shape[0] * k
    return cells, scale, hx, hgt


def attack_cells():
    """{Dir8: [5 pose cells]} (dirs whose picture is missing are left out), {file: k}."""
    idle_cells.cache, scale, hx, hgt = idle_cells()
    group_of = {d: g for g, ids in GROUPS.items() for d in ids}
    out, ks = {}, {}
    for name, nrows, dirs, face_rows in ATTACK_SRC:
        p = os.path.join(SRC, "attack/src", name)
        if not os.path.exists(p):
            continue
        rr = rows(key_figures(p), nrows)
        g = group_of[dirs[0][1]]
        k_idle, head_idle = scale[g]
        heads = [chin(f) for r in face_rows for f in rr[r]]
        if heads:
            k = k_idle * head_idle / float(np.median(heads))
        else:  # back views (no chin): the tallest pose of the first row = the idle height of that dir
            r0, d0 = dirs[0]
            k = hgt[d0] / float(max(f.shape[0] for f in rr[r0]))
        # hair width as a second head measure (01/12: chin alone left dir 6 +6 %, dir 2 -6 % wide): k meets both halfway
        idle_cells_ = idle_cells.cache
        wr = np.median([hair_w(paste(f, k, hx[d])) / float(hair_w(idle_cells_[d])) for r, d in dirs for f in rr[r]])
        k /= np.sqrt(wr)
        ks[name] = k
        full = rows(key_figures(p), nrows, full=True)
        for r, d in dirs:
            out[d] = [paste(f[0], k, hx[d], ("attack", d, i), (p, f[3], f[4])) for i, f in enumerate(full[r])]
    return out, ks
