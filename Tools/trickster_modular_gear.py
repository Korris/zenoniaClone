"""Sword + shield T0 of the Warrior Trickster modular idle (Tools/build-warrior-trickster-modular-skin.py).

Art: ChatGPT strip trickster-sword-shield-t0-chatgpt-1.png = sword upright (tip up), shield front, shield back (strap), shield 3/4 edge.
Grips (approved cell px of the fitted bald body, y down): the sword on the RIGHT fist of every Dir8 row (never mirrored: the sword stays in the
anatomical right hand, left dirs hold it in the far hand behind the body), angle = clockwise degrees from tip-up, measured from the approved
one-piece idle (fist -> blade tip); the shield's centre where the approved idle painted it, view 0 front / 1 back / 2 edge.
"""
import os

import numpy as np
from PIL import Image

import trickster_modular_core as core

GEAR_SRC = "trickster-sword-shield-t0-chatgpt-1.png"
SWORD_GRIP_TO_TIP = 150.0  # px in the approved cell (down: fist -> tip 147, side views 148-162); one size in every dir
SHIELD_FRONT_H = 118.0     # px, the approved down shield (overlay check 28/11: 135 drew it ~15 % too big)

# dir8: (fist x, fist y, angle, behind); 29/11 dirs 4 / 5 moved 11 / 5 px up the blade axis: with the handle cut (hilt_cut) the guard
# must sit under the knuckles as in the approved idle (it hung below the fist with a gap)
SWORD = {0: (111, 345, -146, False), 1: (146, 343, 139, False), 2: (197, 348, 136, False), 3: (260, 345, 136, False),
         4: (280, 340, 152, False), 5: (252, 343, 138, False), 6: (185, 348, -120, True), 7: (120, 342, -134, False)}
# dir8: (centre x, centre y, angle, view, behind)
SHIELD = {0: (283, 318, 10, 0, False), 1: (290, 300, 8, 0, False), 2: (262, 297, 0, 2, True), 3: (104, 290, 0, 1, False),
          4: (100, 315, 0, 1, False), 5: (130, 345, 0, 0, False), 6: (175, 355, 0, 0, False), 7: (267, 344, 8, 0, False)}
FIST_R = 13  # px: the fist cut into the hand layer (drawn over the sword handle)


def cut_gear():
    """(sword RGBA, (gx, gy), [shield front, back, edge] RGBA, [(gx, gy)] per shield), scaled to game size."""
    figs = core.skins.figures(os.path.join(core.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-modular/src", GEAR_SRC), "magenta", 4)
    sword = figs[0]
    a = sword[..., 3] > 128
    widths = a.sum(1)
    h = sword.shape[0]
    guard = int(np.argmax(widths[int(h * 0.55):])) + int(h * 0.55)  # the cross guard: widest row in the lower part
    gy = guard + 0.42 * (h - guard)  # handle centre between the guard and the pommel
    k = SWORD_GRIP_TO_TIP / gy
    sword = core.resize(sword, k)
    s_grip = (sword.shape[1] / 2.0, gy * k)
    sword = hilt_cut(sword)
    ks = SHIELD_FRONT_H / figs[1].shape[0]
    shields = [core.resize(f, ks) for f in figs[1:4]]
    return sword, s_grip, shields, [(f.shape[1] / 2.0, f.shape[0] / 2.0) for f in shields]


def hilt_cut(sword):
    """Sword without the handle and pommel (29/11): the fist painted on the body holds it, nothing is drawn over the hand.
    The old hand layer (glove / skin colours in a 13 px disc, cut from the body) missed the fist's outline, glove highlights and badge,
    so the sword handle showed through as dark specks and the pommel ring (11-33 px past the grip, the fist is ~30 px wide) sat on the
    glove's back. The approved one-piece idle hides the whole handle in the fist and the guard sits right under the knuckles: blade +
    guard only (rows below the guard, where the width drops to the handle's, cleared)."""
    a = sword[..., 3] > 128
    w = a.sum(1)
    h = sword.shape[0]
    guard = int(np.argmax(w[int(h * 0.55):])) + int(h * 0.55)
    below = w[guard:guard + 30]
    handle_w = below[below > 0].min()  # the handle: the narrowest run under the guard
    y = guard
    while y < h and w[y] > 1.15 * handle_w:  # the guard's lower rows
        y += 1
    out = sword.copy()
    out[y:] = 0
    return out


def rotate_about(img, pivot, angle):
    """img rotated clockwise by `angle` degrees about pivot: (RGBA array, new pivot)."""
    h, w = img.shape[:2]
    px, py = pivot
    r = int(np.ceil(np.hypot(max(px, w - px), max(py, h - py)))) + 2
    canvas = Image.new("RGBA", (2 * r, 2 * r), (0, 0, 0, 0))
    canvas.alpha_composite(Image.fromarray(img, "RGBA"), (int(round(r - px)), int(round(r - py))))
    return np.array(canvas.rotate(-angle, resample=Image.BICUBIC)), (float(r), float(r))


def hand_cell(body, d):
    """Hand layer of row d: EMPTY since 29/11 (hilt_cut: the sword has no handle / pommel, the body's own painted fist holds it).
    Kept as a sheet because the layered path reads body/<skin>/hand/idle.png."""
    return np.zeros_like(body)


def hand_cell_disc(body, d):
    """The pre-29/11 hand layer (glove / skin colours in a FIST_R disc): mottled, see hilt_cut. Not used."""
    out = np.zeros_like(body)
    fx, fy, _, behind = SWORD[d]
    if behind:
        return out
    yy, xx = np.mgrid[:body.shape[0], :body.shape[1]]
    near = (xx - fx) ** 2 + (yy - fy) ** 2 <= FIST_R ** 2
    rgb = body[..., :3].astype(int)
    lum = rgb.mean(2)
    skin = (rgb[..., 0] > 190) & (rgb[..., 1] > 0.6 * rgb[..., 0]) & (rgb[..., 2] > 0.5 * rgb[..., 0])
    glove = (lum < 110) & (np.abs(rgb[..., 0] - rgb[..., 2]) < 40)
    keep = near & (skin | glove | (body[..., 3] < 250))
    out[keep] = body[keep]
    return out


def grips_json():
    """class.json grips for idle: weapon on the right fist, offhand on the shield centre (view per dir)."""
    g = []
    for d in range(8):
        x, y, ang, behind = SWORD[d]
        g.append({"part": "weapon", "anim": "idle", "dir": d, "f": 0, "x": x, "y": y, "angle": ang, "behind": behind, "flip": False, "view": 0})
        x, y, ang, view, behind = SHIELD[d]
        g.append({"part": "offhand", "anim": "idle", "dir": d, "f": 0, "x": x, "y": y, "angle": ang, "behind": behind, "flip": False, "view": view})
    return g
