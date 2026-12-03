"""Swappable sword / shield for the template-first Warrior "trickster-baked" (29/11; user: weapon and shield must be swappable).

The body is drawn by ChatGPT WITHOUT sword and shield (template-body/: empty fists in the holding pose). The approved painted frames
(style-0 sheet, sword + shield baked in) give, per direction, where the items were: weapon pixels = the old frame minus the weaponless
body (registered on it). Each pixel group goes to the nearest painted fist; from that: sword grip = right fist, angle = fist -> tip,
held length; shield centre + box. Rules (docs/sprite-rules.md "Quy tắc tư thế cầm"): sword always in the anatomical RIGHT hand, shield
LEFT, never mirrored per dir; drawn BEHIND the body so the painted fist closes over the hilt; where the old item was in front of the body
it is drawn in front with the rows under the fist cleared (sword "-front" view, like Tools/trickster_class_idle_gear.front_art); one
length for every tier and every dir.
Items: Assets/ArtLibrary/classes/warrior/weapons-tiers/sword-t0..t9.png (+ tiers.json grip), shields from shields/src (2 side by side).
"""
import json
import math
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TIERS = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/weapons-tiers")
SHIELDS = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/shields/src/shields-chatgpt-1.png")
# Dir8: (right fist (x, y), sword angle, sword in front, shield box (x0, y0, x1, y1), shield in front), cell px of trickster-baked (406x510),
# measured by eye, fists snapped to the glove blob centre, on the weaponless body (fists) and the old painted frames (angles, shield boxes), 29/11. Sword always in the anatomical
# RIGHT hand, shield LEFT, never mirrored per dir; dir 6 (left): the right fist is hidden behind the body, the sword comes out under it.
GRIPS = {
    0: ((122, 303), -151, False, (262, 240, 360, 385), True),
    1: ((135, 326), -151, False, (254, 245, 299, 385), False),
    2: ((197, 337), 137, True, (136, 235, 178, 400), False),
    3: ((255, 313), 140, False, (87, 245, 132, 415), False),
    4: ((285, 314), 144, False, (70, 240, 130, 395), False),
    5: ((278, 304), 147, False, (74, 220, 149, 375), True),
    6: ((210, 325), 129, False, (110, 245, 213, 400), True),
    7: ((132, 314), -147, False, (232, 225, 337, 395), True),
}
GUARD_CLEAR = 23  # px from the grip point to the guard (fist half height + margin), cell scale
FIST_BAND = 13    # px of the sword art cleared around the grip when the sword is drawn in front (the fist covers it)


def glove_blobs(cell):
    """Centres of the two dark glove fists of a weaponless body cell (largest dark low-saturation blobs in the lower body)."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    a = cell[..., 3] > 128
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    ys = np.where(a.any(1))[0]
    top, h = ys.min(), ys.max() - ys.min()
    dark = a & (mx < 0.33) & (sat < 0.45)
    dark[:top + int(h * 0.42)] = False
    dark[top + int(h * 0.80):] = False
    dark = ndimage.binary_opening(dark, iterations=1)
    lab, n = ndimage.label(dark)
    if n == 0:
        return []
    sizes = ndimage.sum(dark, lab, range(1, n + 1))
    order = np.argsort(sizes)[::-1][:2]
    return [tuple(np.array(ndimage.center_of_mass(dark, lab, i + 1))[::-1]) for i in order if sizes[i] > 40]


def analyse(old, body, cut):
    """old: the approved painted cell (sword + shield), body: weaponless body cell registered on it. Returns dict per item."""
    d = np.abs(old[..., :3].astype(np.int32) - body[..., :3].astype(np.int32)).sum(-1)
    W = (old[..., 3] > 128) & ((d > 70) | (body[..., 3] <= 128))
    W[:cut] = False
    W = ndimage.binary_opening(W, iterations=1)
    fists = glove_blobs(body)
    lab, n = ndimage.label(W, np.ones((3, 3)))
    sizes = ndimage.sum(W, lab, range(1, n + 1)) if n else []
    comps = [i + 1 for i in range(n) if sizes[i] >= 60]
    return W, lab, comps, fists


def sword_shield(old, body, cut, right_is_screen_left=None):
    """Sword grip / angle / reach and shield box in one dir. old = template WITH sword / shield, body = weaponless body (registered).
    Sword = the most elongated item component; its grip = centre of the body's dark glove pixels around the sword's body end (the
    painted fist closes there); tip = the sword pixel farthest from it. Shield = the largest remaining component."""
    W, lab, comps, _ = analyse(old, body, cut)
    rgb = body[..., :3].astype(np.float32) / 255.0
    dark = (body[..., 3] > 128) & (rgb.max(-1) < 0.30)
    ys_b, xs_b = np.where(body[..., 3] > 128)
    bc = (xs_b.mean(), ys_b.mean())
    best, info = None, {}
    for c in comps:
        ys, xs = np.where(lab == c)
        pts = np.stack([xs, ys], 1).astype(np.float32)
        cov = np.cov((pts - pts.mean(0)).T)
        ev = np.sort(np.linalg.eigvalsh(cov))
        elong = ev[1] / max(ev[0], 1e-3)
        info[c] = (elong, len(xs))
        if best is None or elong * min(len(xs), 4000) > info[best][0] * min(info[best][1], 4000):
            best = c
    out = {}
    if best is not None and info[best][0] > 4:
        m = lab == best
        ys, xs = np.where(m)
        d = np.hypot(xs - bc[0], ys - bc[1])
        near = d <= np.percentile(d, 25)
        zone = np.zeros(m.shape, bool)
        zone[ys[near], xs[near]] = True
        zone = ndimage.binary_dilation(zone, iterations=14)
        gl = zone & dark
        if gl.sum() < 20:
            gy, gx = ys[near].mean(), xs[near].mean()
        else:
            gy, gx = ndimage.center_of_mass(gl)
        dist = np.hypot(xs - gx, ys - gy)
        i = int(np.argmax(dist))
        ang = math.degrees(math.atan2(xs[i] - gx, -(ys[i] - gy)))
        front = (body[ys, xs, 3] > 128).mean() > 0.12
        out["sword"] = {"grip": (float(gx), float(gy)), "angle": ang, "reach": float(dist.max()), "front": bool(front), "px": int(len(xs))}
    rest = [c for c in comps if c != best]
    if rest:
        c = max(rest, key=lambda c: info[c][1])
        if info[c][1] > 300:
            ys, xs = np.where(lab == c)
            front = (body[ys, xs, 3] > 128).mean() > 0.25
            out["shield"] = {"box": (int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1), "front": bool(front)}
    return out


def key_alpha(rgb, key):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    if key == "green":
        keyness = g - np.maximum(r, b)
    else:
        keyness = np.minimum(r, b) - g
    return np.clip((150.0 - keyness) / 80.0, 0, 1)


def shields():
    """The two shield arts (keyed, trimmed), left = the current shield, right = the alternate."""
    im = np.array(Image.open(SHIELDS).convert("RGB")).astype(np.float32)
    a = key_alpha(im, "green")
    cols = (a > 0.5).sum(0) > 2
    runs, s0 = [], None
    for x, on in enumerate(list(cols) + [False]):
        if on and s0 is None:
            s0 = x
        elif not on and s0 is not None:
            runs.append((s0, x))
            s0 = None
    runs = sorted(sorted(runs, key=lambda r: r[1] - r[0], reverse=True)[:2])
    out = []
    for x0, x1 in runs:
        sub = a[:, x0:x1]
        ys = np.where((sub > 0.5).any(1))[0]
        rgb = im[ys.min():ys.max() + 1, x0:x1]
        al = sub[ys.min():ys.max() + 1]
        # despill green on the rim
        rgb[..., 1] = np.minimum(rgb[..., 1], np.maximum(rgb[..., 0], rgb[..., 2]) + 10 * (al < 0.99))
        out.append(np.dstack([rgb, al * 255]).clip(0, 255).astype(np.uint8))
    return out


def swords():
    with open(os.path.join(TIERS, "tiers.json"), encoding="utf-8") as fh:
        tj = json.load(fh)
    out = []
    for t in tj["tiers"]:
        a = np.array(Image.open(os.path.join(TIERS, t["file"])).convert("RGBA"))
        out.append((a, (t["grip_x"], t["grip_y"]), t))
    return out


def resize(a, k):
    return np.array(Image.fromarray(a, "RGBA").resize((max(1, round(a.shape[1] * k)), max(1, round(a.shape[0] * k))), Image.LANCZOS))
