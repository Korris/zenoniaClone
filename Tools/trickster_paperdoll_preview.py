"""Asteria Paper Doll V3 (29/11/2026): preview / validation sheets of the Warrior Trickster modular idle hair + faces
(build-warrior-trickster-modular-skin.py paperdoll-preview OUT_DIR). Composed the way HeroLayeredView draws (body, FaceEyes with the iris
recoloured, FaceMouth, hair recoloured by the Ramp5 shader knots, gear in front), nearest-neighbour zoom.
  keyed-assets-<bg>.png     every keyed asset cell alone on dark / sand / white (halos, holes, key fringe)
  composite-hair<n>.png     hair n x every face x 8 dirs, head + shoulders, 3x
  fullbody-styles.png       full figures (gear on): every hair x every face, 8 dirs, half size
  hair-dyes.png             silver / black / red / blond (palettes.json) x 8 dirs on sand, face 0: ears and skin must never recolour
  eye-colours.png           every face (down) x the 8 class.json eye colours, 4x
"""
import json
import os

import numpy as np
from PIL import Image

import trickster_modular_check as chk
import trickster_modular_core as core
import trickster_modular_hair as hairmod

BGS = {"dark": (34, 36, 46), "sand": (226, 204, 160), "white": (250, 250, 250)}
DYES = [("moon silver", 3), ("soft charcoal", 1), ("autumn coral", 4), ("starlight blonde", 8)]


def palettes():
    with open(os.path.join(core.ROOT, "Assets/Resources/Data/hero-layered/palettes.json"), encoding="utf-8") as fh:
        return json.load(fh)


def eyes_coloured(face, d, ramp):
    cells, masks, own, mouth = face
    c = cells[d]
    if masks is None:
        return c
    r = (ramp or own).split(",") if isinstance(ramp or own, str) else ramp
    return np.where(masks[d][..., :1] > 128, chk.ramp5(c, r), c)


def head_compose(m, d, hair, face, hair_ramp, eye_ramp=None, bg=None):
    """Body + face + hair (no gear) of dir d; hair / face None = left out."""
    b = m["b"]
    cell = np.zeros((b["cellH"], b["cellW"], 4), np.uint8)
    if bg is not None:
        cell[...] = bg + (255,)
    cell = core.paste(cell, m["bodies"][d], 0, 0)
    ax, ay = m["anchors"][d]
    x0, y0 = int(round(ax - hairmod.HAX)), int(round(ay - hairmod.HAY))
    if face is not None:
        cell = core.paste(cell, eyes_coloured(face, d, eye_ramp), x0, y0)
        cell = core.paste(cell, face[3][d], x0, y0)
    if hair is not None:
        cell = core.paste(cell, chk.ramp5(hair[d], hair_ramp), x0, y0)
    return cell


def crop_head(cell, anchor, w=280, top=140, bottom=100):
    ax, ay = int(round(anchor[0])), int(round(anchor[1]))
    out = np.zeros((top + bottom, w, 4), np.uint8)
    H, W = cell.shape[:2]
    sx0, sy0, sx1, sy1 = max(0, ax - w // 2), max(0, ay - top), min(W, ax + w // 2), min(H, ay + bottom)
    out[sy0 - (ay - top):sy1 - (ay - top), sx0 - (ax - w // 2):sx1 - (ax - w // 2)] = cell[sy0:sy1, sx0:sx1]
    return out


def grid(rows, bg, zoom):
    h = max(c.shape[0] for r in rows for c in r)
    w = max(c.shape[1] for r in rows for c in r)
    n = max(len(r) for r in rows)
    im = Image.new("RGBA", (w * n, h * len(rows)), bg + (255,))
    for i, r in enumerate(rows):
        for j, c in enumerate(r):
            im.alpha_composite(Image.fromarray(c, "RGBA"), (j * w, i * h))
    return im.resize((im.width * zoom, im.height * zoom), Image.NEAREST)


def run(m, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    pal = palettes()
    blond = m["ramp"]
    faces = m["faces"]
    # keyed assets alone on 3 backgrounds
    for name, bg in BGS.items():
        rows = []
        for n, h in sorted(m["hairs"].items()):
            rows.append([chk.ramp5(h[d], blond)[20:260, 40:280] for d in range(8)])
        for n, f in sorted(faces.items()):
            rows.append([np.maximum(eyes_coloured(f, d, None), 0)[150:270, 60:260] for d in range(8)])
            rows.append([f[3][d][150:270, 60:260] for d in range(8)])
        grid(rows, bg, 2).save(os.path.join(out_dir, "keyed-assets-%s.png" % name))
    # every hair x every face x 8 dirs, head crops 3x
    for hn, h in sorted(m["hairs"].items()):
        rows = [[crop_head(head_compose(m, d, h, f, blond), m["anchors"][d]) for d in range(8)] for _, f in sorted(faces.items())]
        grid(rows, (74, 96, 84), 3).save(os.path.join(out_dir, "composite-hair%d.png" % hn))
    # full figures with gear (check.compose, 2x)
    rows = []
    for hn in sorted(m["hairs"]):
        for fn in sorted(faces):
            rows.append([chk.compose(m, d, hn, blond, face=fn) for d in range(8)])
    im = grid(rows, (74, 96, 84), 1)
    im.resize((im.width // 2, im.height // 2), Image.LANCZOS).save(os.path.join(out_dir, "fullbody-styles.png"))  # half size: the sheet is 14 rows
    # hair dyes on sand: ears / skin never change
    rows = []
    for label, idx in DYES:
        ramp = pal["hairRamps"][idx].split(",")
        for hn, h in sorted(m["hairs"].items()):
            rows.append([crop_head(head_compose(m, d, h, faces.get(0), ramp, bg=BGS["sand"]), m["anchors"][d]) for d in range(8)])
    grid(rows, BGS["sand"], 2).save(os.path.join(out_dir, "hair-dyes.png"))
    # eye colours: every face down x 8 ramps (+ the face's own first)
    rows = []
    for fn, f in sorted(faces.items()):
        row = [crop_head(head_compose(m, 0, None, f, blond, eye_ramp=None, bg=BGS["sand"]), m["anchors"][0], 150, 80, 70)]
        for r in m["eye_ramps"]:
            row.append(crop_head(head_compose(m, 0, None, f, blond, eye_ramp=r, bg=BGS["sand"]), m["anchors"][0], 150, 80, 70))
        rows.append(row)
    grid(rows, BGS["sand"], 3).save(os.path.join(out_dir, "eye-colours.png"))
    print("wrote", out_dir)
