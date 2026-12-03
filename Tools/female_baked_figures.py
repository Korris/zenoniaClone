"""Female `trickster-baked` figures (01/12/2026): ChatGPT whole female sprites -> cells of the shared hero cell (406 x 510, feet 498).

Source: Assets/ArtLibrary/classes/<class>/trickster-baked/<kind>/{down,right3,left4}.png (magenta key), the WHOLE female character drawn
by ChatGPT (design = trickster-lineup-chatgpt-2.png, grey hair, key-blue iris). down = 1 figure, right3 = down-right / right / up-right,
left4 = down-left / left / up-left / up (left dirs are drawn, never mirrored).
Each figure is scaled so chin -> sole equals the Warrior's (heads.json of male-v1: feetY - cut[d]) and placed with its chin centre on the
Warrior neck point of that dir: every class body and every shared female head then share one frame, like the male heads.
"""
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import baked_hair_dye as dye
import class_baked_reference as R

ROOT = R.ROOT
GROUPS = {"down": [0], "right3": [1, 2, 3], "left4": [7, 6, 5, 4]}
MALE = os.path.join(ROOT, "Assets/Resources/Sprites/heroes/heads/male-v1/heads.json")


# FEMALE_ART_KIND=trickster-v6 (01/12/2026): the same pipeline on the v6 "Compact Slim Chibi" art (Assets/ArtLibrary/classes/<class>/
# trickster-v6/: whole = the approved {down,right3,left4}.png at its root, edits in head/ body/ back/ weapon/), v6 frame below.
KIND = os.environ.get("FEMALE_ART_KIND", "trickster-baked")
V6 = KIND == "trickster-v6"
V6_CHIN_SOLE = 0.549 * 435  # Tools/class-whole-test-skin.py: chin -> sole of the v6 idles (Warrior v6 head size)


def male_frame():
    if V6:
        cut = int(round(498 - V6_CHIN_SOLE))
        return {"cellW": 406, "cellH": 510, "feetY": 498, "bodyPx": 396.73, "skullPx": 130, "cut": [cut] * 8,
                "neck": [[203.0, cut] for _ in range(8)]}
    with open(MALE, encoding="utf-8") as fh:
        h = json.load(fh)
    return h


_WHOLE_SKIN = None


def _green_key(path):
    im = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    c = np.concatenate([im[:8, :8].reshape(-1, 3), im[:8, -8:].reshape(-1, 3), im[-8:, :8].reshape(-1, 3), im[-8:, -8:].reshape(-1, 3)])
    r, g, b = np.median(c, 0)
    return g > 150 and r < 120 and b < 120


def figures(path, count):
    if V6:
        return _v6_figures(path, count)
    W = R.warrior_module()
    return W.figures(path, "magenta", count)


def _v6_figures(path, count):
    """v6: the whole picture keyed (green: the whole-test-skin keyer; magenta: the warrior keyer on the whole picture as ONE figure), then
    split into `count` figures by x: pieces (strand locks of head-only / back-hair pictures are separate blobs, two figures' locks can
    touch) are merged into column intervals and cut at the count-1 widest gaps between intervals."""
    full = _keyed_full(path, green=_green_key(path))
    a = full[..., 3] > 128
    lab, n = ndimage.label(ndimage.binary_dilation(a, iterations=2))
    sl = ndimage.find_objects(lab)
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    iv = sorted((s[1].start, s[1].stop) for s, z in zip(sl, sizes) if z >= 150)
    merged = []
    for x0, x1 in iv:
        if merged and x0 <= merged[-1][1]:
            merged[-1][1] = max(merged[-1][1], x1)
        else:
            merged.append([x0, x1])
    if len(merged) < count:  # touching figures: cut the widest column at its thinnest alpha column
        prof = a.sum(0)
        while len(merged) < count:
            i = int(np.argmax([m[1] - m[0] for m in merged]))
            x0, x1 = merged[i]
            q = (x1 - x0) // 4
            c = x0 + q + int(np.argmin(prof[x0 + q:x1 - q]))
            merged[i:i + 1] = [[x0, c], [c, x1]]
    while len(merged) > count:  # join across the narrowest gap
        gaps = [merged[i + 1][0] - merged[i][1] for i in range(len(merged) - 1)]
        i = int(np.argmin(gaps))
        merged[i:i + 2] = [[merged[i][0], merged[i + 1][1]]]
    out, orig = [], []
    cx = np.array([(s[1].start + s[1].stop) / 2.0 for s in sl])
    for x0, x1 in merged:
        # each blob goes to the figure its centre is in (a lock cut off by a column cut stays with its own figure)
        mine = np.isin(lab, np.nonzero((cx >= x0) & (cx < x1))[0] + 1) & a
        xs_m = np.nonzero(mine.any(0))[0]
        x0, x1 = (int(xs_m.min()), int(xs_m.max()) + 1) if xs_m.size else (x0, x1)
        sub = full[:, x0:x1].copy()
        sub[..., 3] = np.where(mine[:, x0:x1], sub[..., 3], 0)
        ys = np.nonzero(sub[..., 3].any(1))[0]
        xs = np.nonzero(sub[..., 3].any(0))[0]
        out.append(sub[ys.min():ys.max() + 1, xs.min():xs.max() + 1])
        orig.append((x0 + int(xs.min()), int(ys.min())))
    ORIGINS[os.path.abspath(path)] = orig
    return out


ORIGINS = {}  # v6: picture path -> top-left (x, y) of each returned figure in the picture (edits keep the canvas of the whole picture)


def _keyed_full(path, green):
    """RGBA of the whole picture keyed on its corner colour (soft edge, key spill pulled out)."""
    im = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    c = np.concatenate([im[:10, :10].reshape(-1, 3), im[:10, -10:].reshape(-1, 3), im[-10:, :10].reshape(-1, 3), im[-10:, -10:].reshape(-1, 3)])
    key = np.median(c, 0)
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    rgb = im.copy()
    if green:
        a = np.clip((150.0 - (g - np.maximum(r, b))) / 90.0, 0.0, 1.0)
        rgb[..., 1] = np.where(a < 0.999, np.minimum(g, np.maximum(r, b) + 10), g)
    else:
        a = np.clip((np.sqrt(((im - key) ** 2).sum(-1)) - 70.0) / 70.0, 0.0, 1.0)
        edge = a < 0.999
        cap = g + 40
        rgb[..., 0] = np.where(edge, np.minimum(r, np.maximum(cap, r * a)), r)
        rgb[..., 2] = np.where(edge, np.minimum(b, cap), b)
    return np.dstack([rgb, a * 255.0]).clip(0, 255).astype(np.uint8)


def art_dir(cls, kind):
    """Folder of one kind of drawings of a class (v6: whole = the trickster-v6 root)."""
    d = os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, KIND, kind)
    if V6 and kind == "whole" and not os.path.isdir(d):
        d = os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, KIND)
    return d


def skin(fig):
    rgb = fig[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    return (fig[..., 3] > 128) & (hue >= 3) & (hue <= 40) & (sat > 0.08) & (sat < 0.5) & (val > 0.62)


def chin_row(fig, back=False):
    """Row just under the chin (the cut, like the male heads: the head ends below its chin line): the face = largest skin blob in the top
    45 % (the painted chin line separates it from the neck skin), its lowest row + 3 px for the chin outline. Back views (no face): the
    row at 0.355 of the figure height (only a fallback: class_cells takes the scale of the front views of the same image)."""
    h = fig.shape[0]
    if back:
        return int(round(h * 0.355))
    s = skin(fig)
    s[int(h * 0.45):] = False
    lab, n = ndimage.label(s)
    if not n:
        return int(round(h * 0.355))
    sizes = ndimage.sum(s, lab, range(1, n + 1))
    face = lab == (int(np.argmax(sizes)) + 1)
    return int(np.where(face.any(1))[0].max()) + 3


def chin_x(fig, cy):
    """Centre of the skin run just above the chin row (the jaw)."""
    s = skin(fig)
    for y in range(cy - 1, max(0, cy - 30), -1):
        xs = np.where(s[y])[0]
        if xs.size >= 6:
            return (xs.min() + xs.max()) / 2.0
    xs = np.where(fig[..., 3].any(0) > 0)[0]
    return (xs.min() + xs.max()) / 2.0


def resize(a, k):
    return np.array(Image.fromarray(a).resize((max(1, round(a.shape[1] * k)), max(1, round(a.shape[0] * k))), Image.LANCZOS))


def to_cell(fig, d, frame, cy=None, cx=None, k=None):
    """(cell RGBA, info): fig scaled (k, default chin -> sole = Warrior's) and pasted with its chin centre on the Warrior neck point."""
    cw, ch, feet = frame["cellW"], frame["cellH"], frame["feetY"]
    cut = frame["cut"][d]
    nx = frame["neck"][d][0]
    back = d in (3, 4, 5)
    if cy is None:
        cy = chin_row(fig, back)
    if cx is None:
        cx = chin_x(fig, cy) if not back else (np.where(fig[:cy, :, 3].max(0) > 128)[0].mean())
    if k is None:
        k = (feet - cut) / float(fig.shape[0] - cy)
    f = resize(fig, k)
    x0 = int(round(nx - cx * k))
    y0 = int(round(cut - cy * k))
    cell = np.zeros((ch, cw, 4), np.uint8)
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(ch, y0 + f.shape[0]), min(cw, x0 + f.shape[1])
    cell[ys0:ys1, xs0:xs1] = f[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return cell, {"k": k, "x0": x0, "y0": y0, "cy": cy, "cx": cx, "clipped": bool(y0 < 0 or x0 < 0 or y0 + f.shape[0] > ch or x0 + f.shape[1] > cw)}


def class_cells(cls, kind="whole"):
    """8 Dir8 cells of one kind of a class's drawings + per-dir info."""
    frame = male_frame()
    src = art_dir(cls, kind)
    cells, infos = [None] * 8, [None] * 8
    for g, ids in GROUPS.items():
        figs = figures(os.path.join(src, g + ".png"), len(ids))
        origs = ORIGINS.get(os.path.abspath(os.path.join(src, g + ".png")), [None] * len(ids))
        # one image = one scale (ChatGPT keeps the figures of a strip the same size): the back views (no face, no chin) take the mean
        # chin -> sole scale of the front views of the same image
        ks = []
        for f, d in zip(figs, ids):
            if d not in (3, 4, 5):
                cells[d], infos[d] = to_cell(f, d, frame)
                ks.append(infos[d]["k"])
        for f, d in zip(figs, ids):
            if d in (3, 4, 5):
                k = float(np.mean(ks))
                cy = int(round(f.shape[0] - (frame["feetY"] - frame["cut"][d]) / k))
                cells[d], infos[d] = to_cell(f, d, frame, cy=cy, k=k)
        for d, o in zip(ids, origs):
            infos[d]["orig"], infos[d]["group"] = o, g
    return cells, infos


def contact(cells, out_png, bg=(214, 196, 160), guides=None):
    """8 cells side by side on sand, optional horizontal guide rows (e.g. cut, feet)."""
    row = []
    for d, c in enumerate(cells):
        b = Image.new("RGBA", (c.shape[1], c.shape[0]), bg + (255,))
        b.alpha_composite(Image.fromarray(c))
        a = np.array(b)
        if guides:
            for y, col in guides(d):
                if 0 <= y < a.shape[0]:
                    a[y, ::3, :3] = col
        row.append(a)
    Image.fromarray(np.concatenate(row, 1)).convert("RGB").save(out_png)
