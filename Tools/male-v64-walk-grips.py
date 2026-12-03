"""Mechanic / Archer V6.4 walk: weapon on the TRACKED fist of every walk frame (03/12/2026).

The V6.4 walk pictures have no weapon (user: "mày lấy cái hình mẫu ở nhánh unity kêu nó vẽ tay chân chuyển động theo nhưng giữ nguyên
nhân vật hiện tại"), so `build-male-v62-anims.py install` (MALE_WALK_SET=v64) writes no walk grips. This tool, run after it:
- idle fist of dir d = centroid of the installed hand/idle cell (front weapon) or the idle grip point (weapon behind the body);
- walk fist = best match of the idle fist patch (48 px) in the walk body, searched within SEARCH px of the idle fist carried by the
  frame's neck shift (head[] walk vs idle); a weak match (hand hidden behind the body) keeps the carried point;
- the 8 points are fitted with ONE sine per cycle (mean + cos + sin) so the weapon glides with the arm swing, no jumps (Wizard jerk
  03/12) and no synthetic bob (Warrior sword 03/12): grip = fitted fist + (idle grip - idle fist), angle / layer / view = the idle grip;
- hand/walk.png = the body disc around the fist where the weapon is drawn in front (fist closes over the handle).

usage: MALE_RES=<copy>/Assets/Resources python Tools/male-v64-walk-grips.py <mechanic|archer> [--dry] [--dump OUT.json]
"""
import json
import os
import sys

import numpy as np
from PIL import Image

RES = os.environ.get("MALE_RES", "D:/temp/zu-copy/Assets/Resources")
PATCH = 24          # half size of the fist patch
SEARCH = 60         # px around the carried idle fist
WEAK = 38.0         # mean colour error above which the fist is taken as hidden
STAR = {"mechanic": True}
SMOOTH3 = {}  # per class: 3-tap smoothing instead of the one-sine fit (unused: glove centroids alternate 1-25 px)  # weapon-hand glove carries a yellow star
GLOVE_MIN, GLOVE_MAX = 300, 2200  # px of a dark-brown glove blob


def star_px(cell, mm):
    """Yellow px (the Mechanic's glove star) inside the filled blob."""
    from scipy import ndimage
    f = ndimage.binary_fill_holes(ndimage.binary_dilation(mm, iterations=2))
    r, g, b = (cell[..., i].astype(int) for i in range(3))
    return int((f & ~mm & (r > 200) & (g > 160) & (b < 130)).sum())


def glove(cell, near, rad=SEARCH, star=False):
    """Centroid of the dark-brown glove blob nearest `near` (both classes wear dark-brown gloves, 03/12): r 70-175, g/b 20-85, r > g + 30."""
    from scipy import ndimage
    r, g, b, a = (cell[..., i].astype(int) for i in range(4))
    m = (a > 200) & (r >= 70) & (r <= 175) & (g >= 20) & (g <= 85) & (b >= 20) & (b <= 85) & (r > g + 30)
    lab, n = ndimage.label(ndimage.binary_closing(m, iterations=2))
    best = None
    for i in range(1, n + 1):
        mm = lab == i
        if not GLOVE_MIN <= mm.sum() <= GLOVE_MAX:  # the Mechanic backpack (~3100 px) and boots share the colour
            continue
        cy, cx = ndimage.center_of_mass(mm)
        if not 270 <= cy <= 420:
            continue
        if star and star_px(cell, mm) < 8:  # the weapon hand of the Mechanic wears the star glove (the far hand does not)
            continue
        dd = np.hypot(cx - near[0], cy - near[1])
        if dd <= rad and (best is None or dd < best[0]):
            best = (dd, float(cx), float(cy))
    return (best[1], best[2]) if best else None


# per class / dir: always use the carried point (hand hidden in every frame), chosen by eye on the fist proof
FIXED = {"mechanic": set(), "archer": set()}


def fist_disc(body, xy, r=17):
    yy, xx = np.mgrid[:body.shape[0], :body.shape[1]]
    w = np.clip((r - np.sqrt((xx - xy[0]) ** 2 + (yy - xy[1]) ** 2)) / 3.0, 0, 1)
    out = body.copy()
    out[..., 3] = (body[..., 3] * w).astype(np.uint8)
    return out


def match(body, tpl, cx, cy):
    """Best (x, y, err) of the template centre within SEARCH px of (cx, cy); error over the template's opaque px."""
    m = tpl[..., 3] > 128
    if m.sum() < 60:
        return cx, cy, 999.0
    t = tpl[..., :3].astype(np.float32)
    best = (cx, cy, 999.0)
    H, W = body.shape[:2]
    for y in range(int(cy) - SEARCH, int(cy) + SEARCH + 1, 2):
        for x in range(int(cx) - SEARCH, int(cx) + SEARCH + 1, 2):
            y0, x0 = y - PATCH, x - PATCH
            if y0 < 0 or x0 < 0 or y0 + 2 * PATCH > H or x0 + 2 * PATCH > W:
                continue
            c = body[y0:y0 + 2 * PATCH, x0:x0 + 2 * PATCH]
            e = np.where(c[..., 3] > 128, np.abs(c[..., :3].astype(np.float32) - t).mean(-1), 160.0)[m].mean()
            e += 0.08 * np.hypot(x - cx, y - cy)  # prefer the carried point on ties
            if e < best[2]:
                best = (x, y, float(e))
    return best


def run(cls, dry=False, dump=None):
    data = os.path.join(RES, "Data/classes/%s/test-skins/trickster-baked/" % cls)
    B = json.load(open(data + "body.json", encoding="utf-8"))
    C = json.load(open(data + "class.json", encoding="utf-8"))
    cw, ch = B["cellW"], B["cellH"]
    n = {a["name"]: a["frames"] for a in B["anims"]}["walk"]
    sheets = os.path.join(RES, B["sheets"])
    idle = np.array(Image.open(sheets + "idle.png").convert("RGBA"))
    walk = np.array(Image.open(sheets + "walk.png").convert("RGBA"))
    hp = sheets + "hand/idle.png"
    hidle = np.array(Image.open(hp).convert("RGBA")) if os.path.exists(hp) else None
    head = {(h["anim"], h["dir"], h["f"]): (h["x"], h["y"]) for h in B["head"]}
    out_grips = [g for g in C["grips"] if g["anim"] != "walk"]
    hand = np.zeros_like(walk)
    log = {}
    for g in [g for g in C["grips"] if g["anim"] == "idle"]:
        d = g["dir"]
        ib = idle[d * ch:(d + 1) * ch, :cw]
        fist = (g["x"], g["y"])
        if hidle is not None and not g["behind"]:
            a = hidle[d * ch:(d + 1) * ch, :cw, 3] > 128
            if a.sum() > 80:
                ys, xs = np.nonzero(a)
                fist = (float(xs.mean()), float(ys.mean()))
        gi = glove(ib, fist, 40)  # the idle glove: walk fists are tracked as glove blobs (template fallback)
        star = gi is not None and STAR.get(cls, False) and glove(ib, fist, 40, True) is not None
        if gi is not None:
            fist = gi
        off = (g["x"] - fist[0], g["y"] - fist[1])
        fx, fy = int(round(fist[0])), int(round(fist[1]))
        tpl = ib[fy - PATCH:fy + PATCH, fx - PATCH:fx + PATCH]
        n0 = head[("idle", d, 0)]
        pts, errs = [], []
        for f in range(n):
            wb = walk[d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
            nf = head[("walk", d, f)]
            cx, cy = fist[0] + nf[0] - n0[0], fist[1] + nf[1] - n0[1]
            if d in FIXED[cls]:
                x, y, e = cx, cy, -1.0
            else:
                # chain from the previous frame's glove (the other hand's glove is often within SEARCH of the carried point)
                # 03/12 V6.4 art: in side / 3-4 views the two arms trade places every frame (ChatGPT's swing), so chaining a hand jumps
                # between hands; the glove NEAREST the carried idle fist keeps a fist on the weapon at the hip in every frame
                gw = glove(wb, (cx, cy), 45) if gi is not None else None
                if gw is not None:
                    x, y, e = gw[0], gw[1], 0.0
                else:
                    x, y, e = match(wb, tpl, cx, cy)
                    if e > WEAK:
                        x, y = cx, cy
            pts.append((x, y))
            errs.append(round(e, 1))
        P = np.array(pts, float)
        t = 2 * np.pi * np.arange(n) / n
        A = np.stack([np.ones(n), np.cos(t), np.sin(t)], 1)
        fit = A @ np.linalg.lstsq(A, P, rcond=None)[0]
        if SMOOTH3.get(cls):  # follow the frame's fist (no one-sine fit), 3-tap circular smoothing against 1-3 px jitter
            fit = (np.roll(P, 1, 0) + 2 * P + np.roll(P, -1, 0)) / 4.0
        log[d] = {"raw": [(round(x), round(y)) for x, y in pts], "fit": [(round(x), round(y)) for x, y in fit], "err": errs}
        print("%s d%d err %s\n   raw %s\n   fit %s" % (cls, d, errs, log[d]["raw"], log[d]["fit"]))
        for f in range(n):
            fx2, fy2 = float(fit[f, 0]), float(fit[f, 1])
            out_grips.append(dict(g, anim="walk", f=f, x=round(fx2 + off[0], 1), y=round(fy2 + off[1], 1)))
            if not g["behind"]:
                sl = (slice(d * ch, (d + 1) * ch), slice(f * cw, (f + 1) * cw))
                hand[sl] = fist_disc(walk[sl], (fx2, fy2))
    if dump:
        json.dump(log, open(dump, "w"), indent=1)
    if dry:
        return
    C["grips"] = out_grips
    with open(data + "class.json", "w", encoding="utf-8") as fh:
        json.dump(C, fh, indent=1)
    Image.fromarray(hand).save(sheets + "hand/walk.png")
    print("wrote", data + "class.json", sheets + "hand/walk.png")


if __name__ == "__main__":
    a = sys.argv
    run(a[1], "--dry" in a, a[a.index("--dump") + 1] if "--dump" in a else None)
