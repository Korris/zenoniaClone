"""Reference sheets sent to ChatGPT for the Trickster-style modular idle of the other classes (29/11/2026,
Tools/build-class-trickster-modular-skin.py `refs`).

Every class shares the Warrior's LOCKED head master (Paper Doll V3, docs/sprite-rules.md rule 9): bald, blank face, same skull size and shape,
so all hair / face layers fit every class with no new art. ChatGPT gets the Warrior bald blank-face body (the exact game cells, the pose and
proportion master) on the class's key colour, plus the class design crop from the approved lineup (lineup-design-<class>-x2.png, made once).
Outputs in Assets/ArtLibrary/classes/<class>/trickster-modular/ref/:
  master-down.png     Warrior bald body, down, figure crop x2 (nearest), on the class key
  master-left4.png    3/4 front L, side L, 3/4 back L, back (Dir8 7, 6, 5, 4) in one strip, x1
  master-right3.png   3/4 front R, side R, 3/4 back R (Dir8 1, 2, 3), x1
"""
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
WARRIOR_BODY = os.path.join(ROOT, "Assets/Resources/Sprites/classes/warrior/body/trickster-modular/idle.png")
CELL_W, CELL_H = 382, 510
KEYS = {"magenta": (255, 0, 255), "green": (0, 255, 0)}


def warrior_cells():
    s = np.array(Image.open(WARRIOR_BODY).convert("RGBA"))
    return [s[i * CELL_H:(i + 1) * CELL_H] for i in range(8)]


def crop_fig(cell, pad=12):
    ys, xs = np.where(cell[..., 3] > 16)
    return cell[max(0, ys.min() - pad):ys.max() + pad + 1, max(0, xs.min() - pad):xs.max() + pad + 1]


def on_key(rgba, key):
    bg = Image.new("RGBA", (rgba.shape[1], rgba.shape[0]), KEYS[key] + (255,))
    bg.alpha_composite(Image.fromarray(rgba, "RGBA"))
    return bg.convert("RGB")


def strip(cells, dirs, key, gap=60):
    figs = [crop_fig(cells[d]) for d in dirs]
    h = max(f.shape[0] for f in figs)
    w = sum(f.shape[1] for f in figs) + gap * (len(figs) + 1)
    out = Image.new("RGB", (w, h + 2 * gap), KEYS[key])
    x = gap
    for f in figs:
        out.paste(on_key(f, key), (x, gap + h - f.shape[0]))  # soles on one line
        x += f.shape[1] + gap
    return out


def write_refs(cls, key):
    out = os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-modular/ref")
    os.makedirs(out, exist_ok=True)
    cells = warrior_cells()
    down = on_key(crop_fig(cells[0], 40), key)
    down.resize((down.width * 2, down.height * 2), Image.NEAREST).save(os.path.join(out, "master-down.png"))
    strip(cells, (7, 6, 5, 4), key).save(os.path.join(out, "master-left4.png"))
    strip(cells, (1, 2, 3), key).save(os.path.join(out, "master-right3.png"))
    return out
