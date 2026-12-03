"""Weapon layer of the baked class skins (Mechanic hand cannon, Archer bow; 30/11/2026, Tools/build-class-baked-skins.py).

Art: ArtLibrary/classes/<class>/trickster-baked/weapon/<name>.png, one ChatGPT image (faithful to trickster-lineup-chatgpt-2.png), drawn
upright (muzzle / limb tips UP, bow string on the right), keyed by trickster_class_idle_fit.figures. One size in every dir (grip rule 3).
Grips (docs/sprite-rules.md grip rules, as Tools/trickster_class_idle_gear.py): main weapon on the anatomical RIGHT fist (Mechanic), bow on
the LEFT fist (Archer, user 26/11), never mirrored per dir; drawn BEHIND the body so the painted fist closes over the handle; in the side
view of the near hand the item is drawn in FRONT with the band under the fist cleared (view 1 "-front").
FISTS: fist centres on the fitted cells (406 x 510), read by eye on Tools/build-class-baked-skins.py `fit` tiles and snapped to the
centroid of the dark glove px nearby; None-marked dirs (hand hidden behind the body) are estimates (not snapped).
Dir8: 0 down, 1 down-right, 2 right, 3 up-right, 4 up, 5 up-left, 6 left, 7 down-left.
"""
import os

import numpy as np
from scipy import ndimage

import trickster_class_idle_fit as fit

ROOT = fit.ROOT

# (right fist, left fist, hidden hands) per dir
FISTS = {  # body-head/ sources (30/11 v2)
    "mechanic": {0: ((96, 291), (276, 307), ""), 1: ((169, 319), (288, 307), ""), 2: ((197, 323), (200, 320), "L"),
                 3: ((280, 319), (150, 315), "L"), 4: ((300, 298), (114, 310), ""), 5: ((265, 300), (130, 298), "R"),
                 6: ((205, 305), (146, 306), "R"), 7: ((114, 290), (268, 306), "")},
    "archer": {0: ((110, 315), (288, 299), ""), 1: ((158, 315), (288, 307), ""), 2: ((193, 323), (205, 320), "L"),
               3: ((280, 319), (150, 315), "L"), 4: ((292, 306), (118, 306), ""), 5: ((265, 305), (126, 302), "R"),
               6: ((210, 305), (162, 306), "R"), 7: ((126, 298), (256, 310), "")},
}

ITEMS = {
    # hand cannon carried by its pistol grip, muzzle down along the leg (angles as the modular skin, ChatGPT scored 9.3 there)
    "mechanic": dict(part="weapon", src="cannon.png", name="cannon", length=175, grip=0.86, hand="R",
                     angle={0: -165, 1: -165, 2: 155, 3: 165, 4: 165, 5: 165, 6: -155, 7: -165}, front={2: (0.78, 1.0)}),
    # bow in the LEFT hand, string toward the body (art string on the right, flipped where the body is on its left)
    "archer": dict(part="offhand", src="bow.png", name="bow", length=305, grip=0.50, hand="L",
                   angle={0: 4, 1: 4, 2: 0, 3: -4, 4: -4, 5: -4, 6: 0, 7: 4},
                   flip={0: True, 1: True, 2: False, 3: False, 4: False, 5: False, 6: False, 7: True}, front={}),  # all behind: in front the tall bow crossed the face (left view, 30/11)
}


def glove(cell):
    rgb = cell[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    return (cell[..., 3] > 128) & (mx < 0.36) & (sat < 0.5)


def fists(cls, cells):
    """{dir: (right (x, y), left (x, y))}: the table snapped to the dark glove px within 22 px (visible hands only)."""
    out = {}
    for d in range(8):
        r, l, hidden = FISTS[cls][d]
        g = glove(cells[d])
        res = []
        for hand, (x, y) in (("R", r), ("L", l)):
            if hand in hidden:
                res.append((x, y))
                continue
            yy, xx = np.ogrid[:g.shape[0], :g.shape[1]]
            m = g & ((xx - x) ** 2 + (yy - y) ** 2 <= 22 ** 2)
            if m.sum() > 30:
                cy, cx = ndimage.center_of_mass(m)
                res.append((round(float(cx), 1), round(float(cy), 1)))
            else:
                res.append((x, y))
        out[d] = tuple(res)
    return out


def art(cls):
    """(art RGBA at game size, (gx, gy) grip point)."""
    it = ITEMS[cls]
    f = fit.figures(os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-baked/weapon", it["src"]), 1)[0]
    a = fit.resize(f, it["length"] / float(f.shape[0]))
    # magenta key left on thin parts (bow string): G lifted to min(R, B) where the px is tinted magenta
    rgb = a[..., :3].astype(np.int32)
    tint = (np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1] > 25)
    rgb[..., 1] = np.where(tint, np.minimum(rgb[..., 0], rgb[..., 2]), rgb[..., 1])
    a = a.copy()
    a[..., :3] = rgb.astype(np.uint8)
    gy = it["grip"] * a.shape[0]
    xs = np.where(a[int(gy), :, 3] > 128)[0]
    return a, ((xs.min() + xs.max()) / 2.0 if len(xs) else a.shape[1] / 2.0, gy)


def views(cls):
    """{view: (art, grip)}: 0 = whole item, 1 = item with the band under the fist cleared (drawn in front)."""
    it = ITEMS[cls]
    a, g = art(cls)
    v = {0: (a, g)}
    if not it["front"]:
        return v
    band = list(it["front"].values())[0]
    fr = a.copy()
    fr[int(band[0] * a.shape[0]):int(band[1] * a.shape[0])] = 0
    v[1] = (fr, g)
    return v


def grips(cls, fist):
    it = ITEMS[cls]
    out = []
    for d in range(8):
        r, l = fist[d]
        x, y = r if it["hand"] == "R" else l
        front = d in it["front"]
        out.append({"part": it["part"], "anim": "idle", "dir": d, "f": 0, "x": x, "y": y, "angle": it["angle"][d], "behind": not front,
                    "flip": bool(it.get("flip", {}).get(d, False)), "view": 1 if front else 0})
    return out
