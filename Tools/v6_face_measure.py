"""Face size of the v6 layered heroes AS INSTALLED (01/12/2026, user: "Warrior's head and face still look bigger than the females"):
composes body + head (+ iris plate) from the installed json / sheets of a Resources root and measures, per class x dir:
  face width (filled face skin at the row 30 % from the eye line to the chin), iris height / width, eye centre spacing, eye -> chin,
  hair box w x h (head layer alpha bbox).
usage: python Tools/v6_face_measure.py RES [dirs=0,1,7] [--png OUT]
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import baked_hair_dye as dye  # noqa: E402
import female_baked_figures as F  # noqa: E402

IRIS_HUE = {"warrior": (190, 250), "mechanic": (190, 250), "archer": (70, 160), "wizard": (255, 305), "assassin": (340, 375), "cleric": (190, 250)}


def _png(res, rel):
    p = os.path.join(res, rel + ".png")
    return np.array(Image.open(p).convert("RGBA")) if os.path.exists(p) else None


def _cell(a, d, cw=406, ch=510):
    return a[:, d * cw:(d + 1) * cw] if a.shape[1] >= 8 * cw else a[d * ch:(d + 1) * ch]


def compose(res, cls, d, style=0):
    """(full cell, head-only cell) of class cls, dir d, idle, as HeroLayeredView places them (no weapons, no recolour)."""
    root = os.path.join(res, "Data/classes/%s/test-skins/%s" % (cls, os.environ.get("MEASURE_SKIN", "trickster-baked")))  # MEASURE_SKIN=greatsword (08/12)
    b = json.load(open(os.path.join(root, "body.json"), encoding="utf-8"))
    c = json.load(open(os.path.join(root, "class.json"), encoding="utf-8"))
    hd = next(h for h in c["hair"] if h["style"] == style)
    he = next(h for h in b["head"] if h["anim"] == "idle" and h["dir"] == d)
    ox, oy = int(round(he["x"] - hd["ax"])), int(round(he["y"] - hd["ay"]))
    sh = lambda a: np.roll(np.roll(a, oy, 0), ox, 1)
    can = Image.new("RGBA", (406, 510))
    if hd.get("backSheet") and _png(res, hd["backSheet"]) is not None:
        can.alpha_composite(Image.fromarray(sh(_cell(_png(res, hd["backSheet"]), d))))
    body = _png(res, b["sheets"] + "idle")
    can.alpha_composite(Image.fromarray(body[d * 510:(d + 1) * 510, :406]))
    head = sh(_cell(_png(res, hd["sheet"]), d))
    can.alpha_composite(Image.fromarray(head))
    fe = next((f for f in c.get("face", []) if f.get("forHair") == style), None)
    irism = None
    if fe and _png(res, fe["sheet"]) is not None:
        can.alpha_composite(Image.fromarray(sh(_cell(_png(res, fe["sheet"]), d))))
        irism = sh(_cell(_png(res, fe["mask"]), d))[..., 0] > 128  # the iris plate mask = the iris exactly
    col = _png(res, b["sheets"] + "collar/idle")
    if col is not None:
        can.alpha_composite(Image.fromarray(col[d * 510:(d + 1) * 510, :406]))
    return np.array(can), head, irism


def _bbox(m):
    ys, xs = np.nonzero(m)
    o = np.zeros_like(m)
    o[ys.min():ys.max() + 1, xs.min():xs.max() + 1] = True
    return o


def measure(full, head, cls, irism=None):
    a = full[..., 3] > 128
    sk = F.skin(full)
    ha = head[..., 3] > 128
    hy = np.nonzero(ha.any(1))[0]
    hx = np.nonzero(ha.any(0))[0]
    sk_h = sk & ha
    lab, n = ndimage.label(sk_h)
    if not n:
        return None
    sz = ndimage.sum(sk_h, lab, range(1, n + 1))
    face = ndimage.binary_fill_holes(ndimage.binary_closing(lab == (int(np.argmax(sz)) + 1), iterations=2))
    # chin = lowest face row before the neck narrows (widest row ... first row < 55 % of the widest)
    w = face.sum(1)
    i = int(np.argmax(w))
    chin = i
    for y in range(i, len(w)):
        if w[y] < 0.55 * w[i]:
            break
        chin = y
    h, s, v = dye.hsv(full[..., :3].astype(np.float32) / 255.0)
    lo, hi = IRIS_HUE[cls]
    hh = np.where(h < 20, h + 360, h)
    iris = (irism & ndimage.binary_dilation(face, iterations=3)) if irism is not None else (_bbox(face) & (hh >= lo) & (hh <= hi) & (s > 0.3) & (v > 0.15))
    il, inn = ndimage.label(ndimage.binary_closing(iris, iterations=2))
    blobs = []
    if inn:
        isz = ndimage.sum(iris, il, range(1, inn + 1))
        for j in np.argsort(isz)[::-1][:2]:
            if isz[j] > 15:
                yy, xx = np.nonzero(il == j + 1)
                blobs.append((yy.mean(), xx.mean(), np.ptp(yy) + 1, np.ptp(xx) + 1))
    if not blobs:
        return None
    eye = float(np.mean([bb[0] for bb in blobs]))
    # visible face width: extent of skin (head layer) on the rows just under the eyes, the run through the face centre (between the eyes),
    # small gaps (lines, blush) bridged; max over 6 rows
    ebot = int(max(bb[0] + bb[2] / 2.0 for bb in blobs))
    cx = int(round(np.mean([bb[1] for bb in blobs])))
    face_w = 0
    for row in range(ebot + 2, ebot + 8):
        r = ndimage.binary_closing(sk_h[row], iterations=3)
        if not r[cx]:
            continue
        x0 = cx
        while x0 > 0 and r[x0 - 1]:
            x0 -= 1
        x1 = cx
        while x1 < len(r) - 1 and r[x1 + 1]:
            x1 += 1
        face_w = max(face_w, x1 - x0 + 1)
    return dict(face_w=face_w, iris_h=int(max(bb[2] for bb in blobs)), iris_w=int(max(bb[3] for bb in blobs)),
                spacing=round(abs(blobs[0][1] - blobs[1][1]), 1) if len(blobs) == 2 else None,
                eye_chin=round(chin - eye, 1), hair_w=int(np.ptp(hx) + 1), hair_h=int(np.ptp(hy) + 1), eye=eye, chin=chin, row=row)


if __name__ == "__main__":
    res = sys.argv[1]
    dirs = [int(x) for x in (sys.argv[2] if len(sys.argv) > 2 and not sys.argv[2].startswith("--") else "0,1,7").split(",")]
    print("| class | dir | face W | iris h x w | eye spacing | eye->chin | hair box |")
    print("|---|---|---|---|---|---|---|")
    for cls in ("warrior", "wizard", "assassin", "cleric"):
        for d in dirs:
            full, head, irism = compose(res, cls, d)
            m = measure(full, head, cls, irism)
            if m is None:
                print("| %s | %d | - | - | - | - | - |" % (cls, d))
                continue
            print("| %s | %d | %d | %d x %d | %s | %s | %d x %d |" % (cls, d, m["face_w"], m["iris_h"], m["iris_w"], m["spacing"],
                                                                     m["eye_chin"], m["hair_w"], m["hair_h"]))
