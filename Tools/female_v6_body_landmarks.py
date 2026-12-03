"""Body landmark rows of a headless body cell (406 x 510, feet 498) and a row-remap that moves them onto reference rows (01/12/2026, user:
"Cleric idle LEFT: the shoulders sit higher than in idle RIGHT" - the left4 / right3 / down pictures were drawn at different body
proportions). Landmarks (rows):
  collar   first opaque row of the body (the body cell holds nothing above the chin cut)
  shoulder first row whose silhouette width reaches 88 % of the widest row in collar .. collar + 70 (the shoulder line)
  fist     mean row of the bare fists (hands hang at the hips: a waist-height landmark)
  hem      top of the gap between the legs at the body's centre (crotch, or the skirt / coat hem)
  sole     last opaque row
warp(cell, src, dst): piecewise-linear vertical remap so each src landmark row lands on the dst row (rows above the first landmark and the
sole are kept: the neck joint and the feet stay put).
"""
import numpy as np
from scipy import ndimage

import female_baked_figures as F


def fists(cell, cut):
    sk = F.skin(cell)
    sk[:cut + 35] = False
    sk[cut + 200:] = False
    lab, n = ndimage.label(sk)
    ys = []
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        h, w = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
        m = (lab[sl] == i).sum()
        if 120 <= m <= 1600 and h < 60 and w < 60:
            ys.append(ndimage.center_of_mass(lab == i)[0])
    return float(np.mean(ys)) if ys else None


def landmarks(cell, cut):
    a = cell[..., 3] > 128
    rows = np.nonzero(a.any(1))[0]
    collar, sole = int(rows.min()), int(rows.max())
    w = np.array([np.ptp(np.nonzero(a[y])[0]) if a[y].any() else 0 for y in range(collar, collar + 71)])
    shoulder = collar + int(np.argmax(w >= 0.88 * w.max()))
    cx = int(round(np.nonzero(a[sole - 60:sole].any(0))[0].mean()))
    gap = ~a[:, cx - 2:cx + 3].any(1)
    hem = None
    for y in range(sole - 5, collar + 60, -1):
        if not gap[y]:
            hem = y + 1
            break
    return {"collar": collar, "shoulder": shoulder, "fist": fists(cell, cut), "hem": hem, "sole": sole}


def warp(cell, src, dst):
    """Vertical piecewise-linear remap of a cell: output row dst[i] takes input row src[i]; outside the outermost pairs: identity."""
    pairs = sorted(zip(dst, src))
    yd = np.array([p[0] for p in pairs], np.float32)
    ys = np.array([p[1] for p in pairs], np.float32)
    H = cell.shape[0]
    out_rows = np.arange(H, dtype=np.float32)
    inp = np.interp(out_rows, yd, ys)
    lo, hi = yd[0], yd[-1]
    inp = np.where(out_rows < lo, out_rows - lo + ys[0], inp)
    inp = np.where(out_rows > hi, out_rows - hi + ys[-1], inp)
    y0 = np.clip(np.floor(inp).astype(int), 0, H - 1)
    y1 = np.clip(y0 + 1, 0, H - 1)
    t = (inp - np.floor(inp))[:, None, None]
    c = cell.astype(np.float32)
    return (c[y0] * (1 - t) + c[y1] * t).clip(0, 255).astype(np.uint8)
