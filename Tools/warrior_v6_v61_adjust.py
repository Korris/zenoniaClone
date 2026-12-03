"""v6.1 adjustments of the v6 Warrior layered skin (01/12/2026; user approved ChatGPT's compromise,
docs/reference/character-trickster-style/chibi-reference-compare-chatgpt.txt): smaller eyes and smaller shoes by code warp on the existing
art (Tools/build-warrior-v6-layered-skin.py uses them; head x0.94 and the shorter neck are constants there).

eye_shrink(head, k): each eye (iris blob + the non-skin, non-hair px around it: white, lashes, lid line) scaled by k about the iris centre;
  the uncovered ring is filled from the surrounding skin (cv2 inpaint), brows (hair mask) and the face outline are left alone.
shoe_squash(cell, ky, kx): the band from the planted shoes' top to the sole squashed vertically by ky (anchored on the sole) and each shoe
  horizontally by kx about its own centre; everything above the band moves down by the lost height (returned) so the legs stay attached.
"""
import cv2
import numpy as np
from scipy import ndimage

import warrior_v6_layered_cells as C

FEET = C.FEET


def _iris(cell):
    rgb = cell[..., :3].astype(np.float32) / 255.0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return (cell[..., 3] > 128) & (b > 0.45) & (b > r + 0.2) & (b > g + 0.05) & ((rgb.max(-1) - rgb.min(-1)) > 0.3)


def eye_shrink(head, hair_mask, k):
    """(head, report) with each eye scaled by k. hair_mask: R channel of the head's hair mask (brows are hair)."""
    out = head.copy()
    ir = _iris(head)
    lab, n = ndimage.label(ndimage.binary_closing(ir, iterations=2))
    a = head[..., 3] > 128
    sk = C.skin(head)
    hair = hair_mask[..., 0] > 100
    rep = []
    for i in range(1, n + 1):
        m = lab == i
        if m.sum() < 40:
            continue
        ys, xs = np.nonzero(m)
        cy, cx = ys.mean(), xs.mean()
        h, w = np.ptp(ys) + 1, np.ptp(xs) + 1
        y0, y1 = int(cy - 0.95 * h), int(cy + 0.75 * h)
        x0, x1 = int(cx - 0.9 * w), int(cx + 0.9 * w)
        box = np.zeros(a.shape, bool)
        box[max(0, y0):y1, max(0, x0):x1] = True
        # lashes / lid line are near-black and count as "hair" in the grey-hair mask: take dark px of the lash zone (below the brows) too
        val = head[..., :3].max(-1) / 255.0
        lash = np.zeros(a.shape, bool)
        lash[max(0, int(cy - 0.8 * h)):y1, max(0, x0):x1] = True
        eye = box & a & ~sk & (~hair | (lash & (val < 0.33)))
        # keep only the part connected to the iris (not the face outline / a far lock of hair)
        el, en = ndimage.label(eye | m)
        ids = np.unique(el[m])
        eye = np.isin(el, ids[ids > 0])
        if eye.sum() < 30:
            continue
        fill = ndimage.binary_dilation(eye, iterations=1)
        bgr = cv2.cvtColor(out[..., :3], cv2.COLOR_RGB2BGR)
        bgr = cv2.inpaint(bgr, fill.astype(np.uint8) * 255, 4, cv2.INPAINT_TELEA)
        base = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
        M = np.float32([[k, 0, cx * (1 - k)], [0, k, cy * (1 - k)]])
        src = head.copy()
        src[..., 3] = np.where(eye, 255, 0).astype(np.uint8)
        warped = cv2.warpAffine(src, M, (head.shape[1], head.shape[0]), flags=cv2.INTER_AREA, borderValue=(0, 0, 0, 0))
        wa = warped[..., 3:4].astype(np.float32) / 255.0
        rgb = base.astype(np.float32)
        rgb[fill] = rgb[fill]  # inpainted skin under the old eye
        mix = rgb * (1 - wa) + warped[..., :3].astype(np.float32) * wa
        region = fill | (wa[..., 0] > 0)
        out[..., :3] = np.where(region[..., None], mix.clip(0, 255), out[..., :3]).astype(np.uint8)
        rep.append((int(cx), int(cy), int(h), int(w)))
    return out, rep


def _red(cell):
    rgb = cell[..., :3].astype(np.float32) / 255.0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return (cell[..., 3] > 128) & (r > 0.6) & (r - g > 0.3) & (r - b > 0.25)


def shoe_squash(cell, ky, kx):
    """(cell, lost px, shoe top row) ; lost = rows the figure became shorter (head / fists must move down by it)."""
    a = cell[..., 3] > 128
    ys = np.nonzero(a.any(1))[0]
    top, bot = ys.min(), ys.max()
    low = np.zeros(a.shape, bool)
    low[int(bot - 0.16 * (bot - top)):] = True
    red = _red(cell) & low
    lab, n = ndimage.label(ndimage.binary_dilation(red, iterations=4))
    shoes = []
    for i in range(1, n + 1):
        m = (lab == i) & red
        if m.sum() < 60:
            continue
        yy, xx = np.nonzero(m)
        cols = slice(xx.min(), xx.max() + 1)
        sole = np.nonzero(a[:, cols].any(1))[0].max()
        if sole >= bot - 6:  # planted shoe
            shoes.append((yy.min(), xx.min(), xx.max()))
    if not shoes:
        return cell, 0, None
    T = max(0, min(s[0] for s in shoes) - 5)
    band = cell[T:bot + 1]
    bh = band.shape[0]
    nh = max(1, int(round(bh * ky)))
    lost = bh - nh
    sq = cv2.resize(band, (band.shape[1], nh), interpolation=cv2.INTER_AREA)
    # each planted shoe narrower about its own centre (shoe column ranges, merged when they overlap)
    # range = the whole opaque blob of each shoe in the squashed band (toe / sole stick out past the red: a red box left thin slivers)
    sa = sq[..., 3] > 20
    sl_, sn = ndimage.label(sa, np.ones((3, 3)))
    rng = []
    for s in shoes:
        cx = (s[1] + s[2]) // 2
        col = sl_[:, max(0, s[1]):s[2] + 1]
        ids = np.unique(col[col > 0])
        if not len(ids):
            rng.append((max(0, s[1] - 6), min(cell.shape[1], s[2] + 7)))
            continue
        xs = np.nonzero(np.isin(sl_, ids).any(0))[0]
        rng.append((max(0, xs.min() - 1), min(cell.shape[1], xs.max() + 2)))
    rng = sorted(rng)
    merged = []
    for r0, r1 in rng:
        if merged and r0 <= merged[-1][1]:
            merged[-1] = (merged[-1][0], max(merged[-1][1], r1))
        else:
            merged.append((r0, r1))
    for r0, r1 in merged:
        sl = sq[:, r0:r1].copy()
        nw = max(1, int(round((r1 - r0) * kx)))
        rs = cv2.resize(sl, (nw, nh), interpolation=cv2.INTER_AREA)
        sq[:, r0:r1] = 0
        o = r0 + ((r1 - r0) - nw) // 2
        sq[:, o:o + nw] = rs
    out = np.zeros_like(cell)
    out[lost:T + lost] = cell[:T]
    out[T + lost:bot + 1] = sq
    out[bot + 1:] = cell[bot + 1:]
    return out, lost, T
