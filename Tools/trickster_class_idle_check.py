"""Check images of the Trickster modular idle of the other classes (Tools/build-class-trickster-modular-skin.py check <class|all> OUT).

Composed in game order (trickster_class_idle_compose) from the fitted body, the class gear and the Warrior Paper Doll V3 hair / faces:
  <class>-idle-8dir.png     8 dirs, weapon + hair 0 + face 0 (class hair colour), cropped, 3x nearest
  <class>-idle-styles.png   rows: bald blank body; hair 0 face 0; hair 1 face 2; dyes + other faces / eye colours; on a sand background
  classes-idle-lineup.png   (check all) down + down-right of every class side by side, 2x
"""
import json
import os

import numpy as np
from PIL import Image

import trickster_class_idle_classes as cfg
import trickster_class_idle_compose as comp
import trickster_class_idle_gear as gear

CROP = (40, 60, 342, 505)  # x0, y0, x1, y1 of the figure area in the 382 x 510 cell
SAND = (214, 190, 146, 255)


def crop(c):
    x0, y0, x1, y1 = CROP
    return c[y0:y1, x0:x1]


def class_json(cls):
    """The class's own class.json (its per-gender hair set and gender-tagged faces), not the Warrior one."""
    with open(os.path.join(comp.RES, "Data/classes/%s/test-skins/trickster-modular/class.json" % cls), encoding="utf-8") as fh:
        return json.load(fh)


def default_face(wj):
    """First face tagged with the class's hair gender (female classes -> 7 Radiant), else face 0."""
    g = wj.get("hairGender")
    return next((f["style"] for f in wj["face"] if g and f.get("gender") == g), 0)


def cells_for(cls, fitted, hair, face, ramp, eye=None, weapons=True):
    cells, anchors, b = fitted
    wj = class_json(cls)
    heads = None if hair is None else comp.head_layers(wj, hair, face, ramp, eye)
    its = gear.items(cls) if weapons else []
    out = []
    for d in range(8):
        ws = [v[gl[d]["view"]] + (gl[d],) for v, gl in its]
        out.append(comp.compose(cells[d], anchors[d], d, heads, ws))
    return out


def run(cls, fitted, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    ramp = cfg.CLASSES[cls]["hairRamp"].split(",")
    with open(os.path.join(comp.RES, "Data/hero-layered/palettes.json"), encoding="utf-8") as fh:
        dyes = [r.split(",") for r in json.load(fh)["hairRamps"]]
    wj = comp.warrior_class_json()
    eyes = [r.split(",") for r in wj["eyeRamps"]]
    face0 = default_face(class_json(cls))
    main = cells_for(cls, fitted, 0, face0, ramp)
    w, h = CROP[2] - CROP[0], CROP[3] - CROP[1]
    comp.sheet([[crop(c) for c in main]], w, h, scale=3).save(os.path.join(out_dir, "%s-idle-8dir.png" % cls))
    rows = [[crop(c) for c in cells_for(cls, fitted, None, 0, ramp, weapons=False)], [crop(c) for c in main],
            [crop(c) for c in cells_for(cls, fitted, 1, 2, ramp)]]
    mixed = []
    for d in range(8):
        hs, fs = d % 2, (3, 4, 5, 6, 1, 0, 2, 3)[d]
        mixed.append(crop(cells_for(cls, fitted, hs, fs, dyes[(1, 3, 4, 5, 6, 7, 0, 2)[d]], eyes[d % len(eyes)])[d]))
    rows.append(mixed)
    comp.sheet(rows, w, h, bg=SAND).save(os.path.join(out_dir, "%s-idle-styles.png" % cls))
    print("wrote", out_dir, cls)
    return main


def lineup(results, out_path):
    """results: [(class, 8 composed cells)] -> down + down-right of each class side by side, 2x."""
    row = []
    for _, cells in results:
        row += [crop(cells[0]), crop(cells[1])]
    w, h = CROP[2] - CROP[0], CROP[3] - CROP[1]
    comp.sheet([row], w, h, bg=SAND, scale=2).save(out_path)
