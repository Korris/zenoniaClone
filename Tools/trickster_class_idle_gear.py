"""Weapons / offhands of the Trickster modular idle of the other classes (29/11/2026; Tools/build-class-trickster-modular-skin.py `write`).

Art: one ChatGPT image per item (Assets/ArtLibrary/classes/<class>/trickster-modular/src/), drawn upright (tip / head UP, bow string on the
right), keyed with the flood-fill key (trickster_class_idle_fit.figures). Scaled to a fixed length in cell px (one size in every dir, grip
rule 3) and the grip put on the shaft / handle at `grip` (fraction of the art height from the top, centre x).
Grips: the class's own painted fists (FISTS, measured on the fitted cells, docs/sprite-rules.md grip rules): the main weapon always on the
anatomical RIGHT fist, the offhand / bow on the LEFT fist (Archer: bow in the left hand, user 26/11), never mirrored per dir. Every item is
drawn BEHIND the body: the painted fist then closes over the shaft (no weapon over the hand, no hand layer needed); in side views the far
hand's item is hidden by the body like the Warrior sword (dir 6).
Dir8: 0 down, 1 down-right, 2 right, 3 up-right, 4 up, 5 up-left, 6 left, 7 down-left.
"""
import os

import numpy as np

import trickster_class_idle_fit as fit

ROOT = fit.ROOT

# fitted-cell px of the right / left fist centre per Dir8 dir (None = hidden behind the body: the item is drawn there anyway, behind)
FISTS = {
    "wizard": {0: ((122, 337), (272, 337)), 1: ((145, 337), (282, 335)), 2: ((192, 336), (196, 336)), 3: ((267, 332), (120, 335)),
               4: ((272, 335), (110, 335)), 5: ((255, 335), (127, 337)), 6: ((206, 337), (202, 337)), 7: ((115, 340), (270, 337))},
    "cleric": {0: ((120, 337), (270, 337)), 1: ((147, 332), (282, 325)), 2: ((185, 332), (189, 332)), 3: ((260, 327), (127, 330)),
               4: ((275, 337), (110, 337)), 5: ((250, 335), (127, 337)), 6: ((215, 337), (211, 337)), 7: ((115, 337), (265, 337))},
    "assassin": {0: ((125, 347), (267, 347)), 1: ((145, 345), (277, 342)), 2: ((187, 347), (191, 347)), 3: ((260, 345), (152, 340)),
                 4: ((272, 342), (112, 342)), 5: ((257, 340), (127, 342)), 6: ((191, 345), (187, 345)), 7: ((115, 342), (262, 340))},
    "mechanic": {0: ((117, 335), (272, 332)), 1: ((132, 335), (285, 332)), 2: ((190, 335), (194, 335)), 3: ((275, 332), (132, 332)),
                 4: ((277, 337), (110, 335)), 5: ((255, 337), (132, 337)), 6: ((201, 350), (197, 350)), 7: ((115, 345), (260, 340))},
    "archer": {0: ((118, 342), (272, 342)), 1: ((147, 342), (287, 342)), 2: ((192, 345), (196, 345)), 3: ((265, 342), (135, 340)),
               4: ((275, 335), (112, 335)), 5: ((255, 335), (135, 337)), 6: ((201, 345), (197, 345)), 7: ((120, 342), (260, 337))},
}

# items per class: part, source, length px (top -> bottom of the art in the cell), grip (fraction from the top), hand ("R" / "L"),
# angle per Dir8 (clockwise degrees from tip-up, as HeroLayeredView / the Warrior sword); optional flip {dir: bool}, shift {dir: (dx, dy)},
# front {dir: (y0, y1[, grip])} = drawn in front of the body with that band of the art (under the fist) cleared (view 1 sheet
# "<name>-front", its own grip when given: side-view staves are held under the head so the orb / emblem does not cover the face)
ITEMS = {
    "wizard": [dict(part="weapon", src="wizard-staff-chatgpt-1.png", name="staff", length=300, grip=0.62, hand="R",
                    angle={0: -6, 1: -6, 2: -6, 3: 6, 4: 6, 5: 6, 6: -4, 7: -6},
                    front={2: (0.40, 0.50, 0.45)})],  # ChatGPT 29/11: side views showed only the orb behind the neck
    "cleric": [dict(part="weapon", src="cleric-staff-chatgpt-1.png", name="staff", length=320, grip=0.70, hand="R",
                    angle={0: -5, 1: -5, 2: -6, 3: 5, 4: 5, 5: 5, 6: -4, 7: -5},
                    front={2: (0.41, 0.51, 0.46)})],
    # daggers point down and out (reverse grip look of the lineup), one art for both hands
    "assassin": [dict(part="weapon", src="assassin-dagger-chatgpt-1.png", name="dagger", length=130, grip=0.80, hand="R",
                      angle={0: -160, 1: -160, 2: 160, 3: 160, 4: 160, 5: 160, 6: -160, 7: -160}, front={2: (0.66, 1.0)}),
                 dict(part="offhand", src="assassin-dagger-chatgpt-1.png", name="dagger-off", length=130, grip=0.80, hand="L",
                      angle={0: 160, 1: 160, 2: 160, 3: -160, 4: -160, 5: -160, 6: -160, 7: 160}, front={6: (0.66, 1.0)})],
    # hand cannon carried by its pistol grip, muzzle down along the leg
    "mechanic": [dict(part="weapon", src="mechanic-cannon-chatgpt-1.png", name="cannon", length=165, grip=0.86, hand="R",
                      angle={0: -165, 1: -165, 2: 155, 3: 165, 4: 165, 5: 165, 6: -155, 7: -165},
                      front={2: (0.78, 1.0)})],  # side view: the near hand's cannon in FRONT of the body, its grip trimmed off (view 1) so the fist shows
    # bow in the LEFT hand (user 26/11), string toward the body: art string on the right, flipped where the body is on its left
    "archer": [dict(part="offhand", src="archer-bow-chatgpt-1.png", name="bow", length=295, grip=0.50, hand="L",
                    angle={0: 4, 1: 4, 2: 0, 3: -4, 4: -4, 5: -4, 6: 0, 7: 4},
                    flip={0: True, 1: True, 2: False, 3: False, 4: False, 5: False, 6: True, 7: True}, front={6: (0.44, 0.56)})],
}


def cut(cls, item):
    """(art RGBA, (gx, gy)) of an item at game size."""
    f = fit.figures(os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-modular/src", item["src"]), 1)[0]
    k = item["length"] / float(f.shape[0])
    a = fit.resize(f, k)
    rows = a[..., 3] > 128
    gy = item["grip"] * a.shape[0]
    xs = np.where(rows[int(gy)])[0]
    gx = (xs.min() + xs.max()) / 2.0 if len(xs) else a.shape[1] / 2.0
    return a, (gx, gy)


def front_art(art, band):
    """The item drawn in FRONT of the body (side views, near hand): the rows of `band` (fractions of the height) cleared, i.e. the part
    of the shaft / handle under the fist, so the painted fist stays visible over it (like the Warrior hilt_cut)."""
    out = art.copy()
    out[int(band[0] * art.shape[0]):int(band[1] * art.shape[0])] = 0
    return out


def grips(cls, item):
    out = []
    front = item.get("front", {})
    for d in range(8):
        r, l = FISTS[cls][d]
        x, y = r if item["hand"] == "R" else l
        dx, dy = item.get("shift", {}).get(d, (0, 0))  # far-hand side view: the item moved to the body's front edge so its shaft shows
        x, y = x + dx, y + dy
        out.append({"part": item["part"], "anim": "idle", "dir": d, "f": 0, "x": x, "y": y, "angle": item["angle"][d],
                    "behind": d not in front, "flip": bool(item.get("flip", {}).get(d, False)), "view": 1 if d in front else 0})
    return out


def views(art, g, item):
    """{view: (art, grip)}: 0 = the whole item, 1 = the front-trimmed item (only when the item has `front` dirs)."""
    v = {0: (art, g)}
    if item.get("front"):
        band = list(item["front"].values())[0]
        gy = band[2] * art.shape[0] if len(band) > 2 else g[1]
        xs = np.where(art[int(gy), :, 3] > 128)[0]
        v[1] = (front_art(art, band), ((xs.min() + xs.max()) / 2.0 if len(xs) else g[0], gy))
    return v


def items(cls):
    """[(views {view: (art, grip point)}, [8 grip dicts])] for composites."""
    out = []
    for it in ITEMS.get(cls, []):
        art, g = cut(cls, it)
        out.append((views(art, g, it), grips(cls, it)))
    return out


def write_gear(cls, save):
    """Saves the item sheets; returns (class.json weapons, class.json grips)."""
    weapons, gl = [], []
    for it in ITEMS.get(cls, []):
        art, g = cut(cls, it)
        for view, (a, (gx, gy)) in views(art, g, it).items():
            rel = "Sprites/classes/%s/weapons/trickster-modular/%s%s" % (cls, it["name"], "" if view == 0 else "-front")
            save(rel + ".png", a)
            weapons.append({"part": it["part"], "sheet": rel, "gx": round(gx, 1), "gy": round(gy, 1), "overHand": False, "view": view})
        gl += grips(cls, it)
    return weapons, gl
