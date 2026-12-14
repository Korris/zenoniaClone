"""Astral Kin Warrior walk: RIGHT / LEFT / UP layers (14/12/2026; user: walk 4 directions only, left drawn separately).

Sources (ChatGPT Tan Pham, chat https://chatgpt.com/c/6b1fd1b4-9a1c-83ec-a793-bae00f2d1c9a):
  Assets/ArtLibrary/astral-kin/walk/<dir>/body.png  2 x 4 frames (384 x 512) headless + tailless body, the neck opening filled with flat
                                                    #00FFFF (anchor marker)
  Assets/ArtLibrary/astral-kin/walk/dirs/heads.png  3 rows (lion, rabbit, fox) x 4 columns (down copy, right, left, up), 384 x 341 cells,
                                                    neck stub flat #00FFFF (its top edge = chin / nape)
  Assets/ArtLibrary/astral-kin/walk/dirs/tails.png  same grid, tail root marked with a #00FFFF dot
Size: every head / tail of a row is scaled by the factor that makes that row's DOWN copy as big as the installed down layer (which is
the idle head / tail), so all directions keep the idle size. The body is scaled so chin (cyan top + CHIN_IN of the cyan height) ->
planted sole equals the idle chin -> sole (235.5 game px), the same rule as walk-down.
Called from Tools/build-astral-kin-walk.py (write right|left|up).
"""
import json
import os

import numpy as np
from PIL import Image

COLS = {"down": 0, "right": 1, "left": 2, "up": 3}
CHIN_IN = 0.30         # chin sits this far (fraction of the cyan patch height) below the cyan top on the body
PLANTED = (1, 5)       # F2 / F6
HIP_FROM_NECK = {"right": (-22.0, 88.0), "left": (22.0, 88.0), "up": (0.0, 132.0)}  # game px, tail root on the body (back of the hip)
# ChatGPT review 14/12 (right / left P1; review px at 2/3 scale -> game px x1.5): move tails down / back so they do not merge with the hair
TAIL_OFFSET = {("lion", "right"): (-6.0, 18.0), ("rabbit", "right"): (-10.0, 0.0), ("fox", "right"): (0.0, 21.0),
               ("lion", "left"): (6.0, 18.0), ("rabbit", "left"): (10.0, 0.0), ("fox", "left"): (0.0, 21.0)}
TAIL_SCALE = {("fox", "right"): 0.93, ("fox", "left"): 0.93}
TAIL_BEHIND = {"right": True, "left": True, "up": False}  # seen from behind the tail is drawn over the body


def cyan(a):
    c = a.astype(int)
    return (a[..., 3] > 100) & (c[..., 1] > 170) & (c[..., 2] > 170) & (c[..., 0] < 110)


def grid(lay, rows, cols):
    """Cells by blob ownership: every connected blob goes to the grid cell holding its centroid (rabbit ears cross the row line).
    Each cell is returned as a full-sheet-height window around its blobs, so nothing is cut."""
    from scipy import ndimage
    H, W = lay.shape[:2]
    ch, cw = H / rows, W / cols
    a = lay[..., 3] > 20
    lab, n = ndimage.label(a)
    cms = ndimage.center_of_mass(a, lab, range(1, n + 1))
    out = [[None] * cols for _ in range(rows)]
    for r in range(rows):
        for c in range(cols):
            ids = [i + 1 for i, (cy, cx) in enumerate(cms) if int(cy // ch) == r and int(cx // cw) == c]
            m = np.isin(lab, ids)
            cell = lay.copy()
            cell[~m] = 0
            out[r][c] = cell
    return out


def bbox(a):
    ys, xs = np.where(a[..., 3] > 40)
    return xs.min(), ys.min(), xs.max(), ys.max()


def drop_border_bits(cell):
    """Remove blobs touching the cell border (bits of the neighbour cell, e.g. a rabbit ear tip in the lion cell)."""
    from scipy import ndimage
    a = cell[..., 3] > 20
    lab, n = ndimage.label(a)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    out = cell.copy()
    for i in edge:
        out[lab == i] = 0
    return out


def strip_cyan(cell, fill=None):
    from scipy import ndimage
    m0 = cyan(cell)
    c = cell.astype(int)
    teal = (c[..., 1] > c[..., 0] + 40) & (c[..., 2] > c[..., 0] + 40) & (cell[..., 3] > 0)  # anti-aliased cyan fringe
    m = m0 | (ndimage.binary_dilation(m0, iterations=3) & teal)
    ys, xs = np.where(m0)
    out = cell.copy()
    if fill is None:
        out[m] = 0
    else:
        out[m, :3] = fill
    return out, (xs.mean() if len(xs) else None, ys.min() if len(ys) else None, ys.max() if len(ys) else None)


def race_layers(w, kind, d):
    """Heads or tails for direction d: {race: (rgba game px, pivot game px)}."""
    lay = w.key_rgba(os.path.join(w.SRC, "dirs", kind + ".png"))
    g = grid(lay, 3, 4)
    out = {}
    for ri, race in enumerate(w.RACES):
        ref = np.asarray(Image.open(os.path.join(w.ROOT, "Assets", "Resources", "Sprites", "astral-kin", "walk", kind,
                                                 "warrior-%s-down.png" % race)).convert("RGBA"))
        down, _ = strip_cyan(g[ri][0])
        x0, y0, x1, y1 = bbox(down)
        rx0, ry0, rx1, ry1 = bbox(ref)
        f = ((rx1 - rx0) / max(1, x1 - x0) + (ry1 - ry0) / max(1, y1 - y0)) / 2.0  # cell px -> game px
        cell, (cx, ctop, cbot) = strip_cyan(g[ri][COLS[d]])
        if cx is None:
            raise SystemExit("%s %s %s: no cyan marker" % (kind, race, d))
        py = ctop if kind == "heads" else (ctop + cbot) / 2.0
        gimg = w.premul_resize(cell, f)
        img, piv = w.crop_with_anchor(gimg, cx * f, py * f)
        out[race] = (img, (round(piv[0], 2), round(piv[1], 2)), round(f, 4))
    return out


def body(w, d):
    lay = w.hue_grade(w.key_rgba(os.path.join(w.SRC, d, "body.png")))
    H, W = lay.shape[:2]
    cells = [lay[(i // 4) * (H // 2):(i // 4 + 1) * (H // 2), (i % 4) * (W // 4):(i % 4 + 1) * (W // 4)].copy() for i in range(8)]
    marks, cleaned = [], []
    for c in cells:
        cc, m = strip_cyan(c, fill=(58, 40, 66))  # cyan opening -> dark collar interior
        marks.append(m)
        cleaned.append(cc)
    soles = [float(np.where(c[..., 3] > 128)[0].max()) for c in cleaned]
    chins = [m[1] + CHIN_IN * (m[2] - m[1]) for m in marks]
    # PER-FRAME scale (14/12 bug "walk left gradually gets smaller": ChatGPT drew the bottom row ~3 % smaller, same collar row, sole
    # 8 px higher): every frame is scaled so its chin -> lowest sole = the idle chin -> sole (235.5 game px), and its sole sits on SOLE_ROW
    target = (w.IDLE_SOLE - w.NECK[1]) * w.G
    ks = [target / (soles[i] - chins[i]) for i in range(len(cleaned))]
    k = float(np.mean(ks))
    sole_ref = float(np.mean([soles[i] for i in PLANTED]))
    feet = []
    for c in cleaned:
        a = c[..., 3] > 128
        ys = np.where(a.any(1))[0]
        band = a[ys.max() - 40:ys.max() + 1]
        xs = np.where(band.any(0))[0]
        feet.append((xs.min() + xs.max()) / 2.0)
    # neck x of every frame on one screen column (torso steady), chosen so the mean feet centre lands on CW / 2
    neck_col = w.CW / 2 + float(np.mean([(marks[i][0] - feet[i]) * ks[i] for i in range(len(cleaned))]))
    return cleaned, marks, chins, soles, ks, neck_col



def write_dir(w, d):
    heads = race_layers(w, "heads", d)
    tails = race_layers(w, "tails", d)
    cleaned, marks, chins, soles, ks, neck_col = body(w, d)
    CW, CH = w.CW, w.CH
    sheet = np.zeros((CH, CW * 8, 4), np.uint8)
    frames = []
    for i, c in enumerate(cleaned):
        k = ks[i]
        gx0 = int(round(neck_col - marks[i][0] * k))
        gy0 = int(round(w.SOLE_ROW - soles[i] * k))
        g = w.premul_resize(c, k)
        dst = sheet[:, i * CW:(i + 1) * CW]
        h, wd = g.shape[:2]
        sx0, sy0, tx0, ty0 = max(0, -gx0), max(0, -gy0), max(0, gx0), max(0, gy0)
        ww, hh = min(wd - sx0, CW - tx0), min(h - sy0, CH - ty0)
        dst[ty0:ty0 + hh, tx0:tx0 + ww] = g[sy0:sy0 + hh, sx0:sx0 + ww]
        bob = w.BOB[i]
        neck = [round(marks[i][0] * k + gx0, 2), round(chins[i] * k + gy0, 2)]
        hx, hy = HIP_FROM_NECK[d]
        hip = [round(neck[0] + hx, 2), round(neck[1] + hy, 2)]
        if bob:
            dst[:] = np.roll(dst, bob, axis=0)
            if bob > 0:
                dst[:bob] = 0
            else:
                dst[bob:] = 0
            neck[1] += bob
            hip[1] += bob
        frames.append(dict(f=i, neck=neck, collarX=round(marks[i][0] * k + gx0, 2), hip=hip, bob=bob, scale=round(k, 4), sole=round(w.SOLE_ROW + bob, 1)))
    Image.fromarray(sheet).save(os.path.join(w.OUT_SPR, "body", "warrior-walk-%s.png" % d))
    races = {}
    for race in w.RACES:
        hi, hp, hf = heads[race]
        ti, tp, tf = tails[race]
        sc = TAIL_SCALE.get((race, d), 1.0)
        if sc != 1.0:
            ti = w.premul_resize(ti, sc)
            tp = (round(tp[0] * sc, 2), round(tp[1] * sc, 2))
        ox, oy = TAIL_OFFSET.get((race, d), (0.0, 0.0))
        tp = (round(tp[0] - ox, 2), round(tp[1] - oy, 2))
        Image.fromarray(hi).save(os.path.join(w.OUT_SPR, "heads", "warrior-%s-%s.png" % (race, d)))
        Image.fromarray(ti).save(os.path.join(w.OUT_SPR, "tails", "warrior-%s-%s.png" % (race, d)))
        races[race] = dict(head=dict(sprite="Sprites/astral-kin/walk/heads/warrior-%s-%s" % (race, d), pivot=list(hp), w=hi.shape[1], h=hi.shape[0], dx=0.0, scaleFromSrc=hf),
                           tail=dict(sprite="Sprites/astral-kin/walk/tails/warrior-%s-%s" % (race, d), pivot=list(tp), w=ti.shape[1], h=ti.shape[0],
                                     front=not TAIL_BEHIND[d], scaleFromSrc=tf))
    path = os.path.join(w.OUT_DAT, "warrior-walk.json")
    data = json.load(open(path, encoding="utf-8"))
    data["dirs"][d] = dict(body="Sprites/astral-kin/walk/body/warrior-walk-%s" % d, bodyScaleGamePxPerSrcPx=[round(x, 4) for x in ks], frames=frames, races=races)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1)
    print(d, "body k per frame", [round(x, 4) for x in ks], "heads f", {r: heads[r][2] for r in w.RACES}, "tails f", {r: tails[r][2] for r in w.RACES})
    for fr in frames:
        print(fr)
