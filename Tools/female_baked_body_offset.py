"""v6 female: per-class per-dir HEAD offset so the head sits on that class's body as in the approved WHOLE idle (01/12/2026, user: "Cleric
idle left: head sunk into the body / neck too short").

ChatGPT redraws the weaponless body edits with a slightly different torso; the body is registered on its legs (feet on the ground), so
its collar can end up higher / lower than in the whole idle while the shared head sits where the whole's head was -> the chin sinks into
the collar (Cleric left / down-left) or floats. The relation that reads as "neck length" is CHIN -> COLLAR TOP under the chin:

  whole:   chin = bottom of the face skin; collar = first opaque px below the chin, under the jaw centre, that is neither skin nor hair
  layered: chin = bottom of the face skin of the class's own head cell; collar = top of the body cell under the same jaw centre

head_offsets(cls, wholes, bodies, heads, cut) -> {dir: (dx, dy)}: dy = (layered gap) - (whole gap), applied to body.json head[] (the head
moves; shared heads, shared neck point and the body stay as they are). Front / side dirs only (back views: hair covers the neck).
Horizontal: the jaw centre's offset from the collar's centre, whole vs layered.
"""
import numpy as np
from scipy import ndimage

import baked_hair_dye as dye
import female_baked_figures as F
import female_baked_split as S

HAIR_HUE = {"wizard": (255, 305), "assassin": (315, 359), "cleric": (28, 60)}
FRONT = (0, 1, 2, 6, 7)
MAX = 14


def hair(cell, cls):
    h, s_, v = dye.hsv(cell[..., :3].astype(np.float32) / 255.0)
    lo, hi = HAIR_HUE[cls]
    return (cell[..., 3] > 128) & (h >= lo) & (h <= hi) & (s_ > 0.25)


def non_hair(cell, cls):
    return (cell[..., 3] > 128) & ~hair(cell, cls)


def jaw(cell, cut):
    f = S._no_neck(S._face_skin(cell, cut + 10))
    if f.sum() < 150:
        return None
    ys = np.nonzero(f.any(1))[0]
    chin = int(ys.max())
    xs = np.nonzero(f[(ys.min() + chin) // 2:chin + 1].any(0))[0]
    return chin, (xs.min() + xs.max()) / 2.0


def collar(cell, chin, jx, cls=None, half=6):
    """(top row, centre x) of the clothing just under the chin around the jaw centre."""
    cloth = (cell[..., 3] > 128) & ~F.skin(cell)
    if cls:
        cloth &= ~hair(cell, cls)
    x0, x1 = int(jx - half), int(jx + half + 1)
    rows = np.nonzero(cloth[chin + 1:chin + 60, x0:x1].sum(1) >= 3)[0]
    if not rows.size:
        return None
    top = chin + 1 + int(rows[0])
    band = cloth[top:top + 6]
    lab, n = ndimage.label(band)
    xs = np.nonzero(band.any(0))[0]
    near = xs[np.abs(xs - jx) < 40]
    return top, float((near.min() + near.max()) / 2.0) if near.size else jx


def head_offsets(cls, wholes, bodies, heads, cut, verbose=True):
    out = {}
    for d in FRONT:
        jw = jaw(wholes[d], cut[d])
        jh = jaw(heads[d], cut[d])
        if not jw or not jh:
            continue
        cw = collar(wholes[d], jw[0], jw[1], cls)
        cb = collar(bodies[d], jh[0], jh[1])
        if not cw or not cb:
            continue
        gap_w, gap_l = cw[0] - jw[0], cb[0] - jh[0]
        dy = int(np.clip(gap_l - gap_w, -MAX, MAX))
        dx = int(np.clip((jw[1] - cw[1]) - (jh[1] - cb[1]), -MAX, MAX))
        if verbose:
            print("  %s d%d chin->collar whole %d layered %d, jaw-collar x whole %.0f layered %.0f -> head offset (%d, %d)"
                  % (cls, d, gap_w, gap_l, jw[1] - cw[1], jh[1] - cb[1], dx, dy))
        out[d] = (dx if abs(dx) > 2 else 0, dy if abs(dy) > 2 else 0)
    return out
