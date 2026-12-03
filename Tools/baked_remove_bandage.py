"""Remove the cheek bandage from the approved Warrior "trickster-baked" source frames (user 30/11: keep the original face exactly, only
without the bandage). Per source a box around the bandage (measured on a grid, BOXES); inside it the bandage = convex hull of the non-skin
px (white plaster, red / pink edges; pure black lines and grey hair excluded). The hull is filled from the surrounding SKIN only (OpenCV
normalised Gaussian of the skin px; dark outline / hair / eye px are never sources and stay as they are). Everything outside the hull is untouched.

usage: python Tools/baked_remove_bandage.py   (writes <folder>/nobandage/<name>.png for every BOXES entry)
"""
import os

import cv2
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked")
BOXES = {  # source (relative to SRC) -> bandage boxes (x0, y0, x1, y1) in source px
    "grey/down.png": [(650, 462, 712, 518)],
    "grey/left4.png": [(365, 252, 405, 288), (793, 256, 832, 288)],
    "grey/up-left.png": [(395, 420, 450, 480)],
    "hair1/grey/down.png": [(588, 488, 648, 545)],
    "hair1/grey/left4.png": [(233, 330, 272, 365), (573, 328, 617, 365)],
    "hair1/grey/up-left.png": [(428, 443, 500, 512)],
}


def skin_of(rgb):
    r, g, b = [rgb[..., k].astype(np.int32) for k in range(3)]
    return (r > 225) & (g > 165) & (g < 228) & (b > 125) & (b < 205) & (r - b > 45) & (np.abs(g - (r + b) / 2) < 40)


def bandage_hull(rgb, box):
    x0, y0, x1, y1 = box
    sub = rgb[y0:y1, x0:x1].astype(np.int32)
    mx, mn = sub.max(-1), sub.min(-1)
    r, g, b = sub[..., 0], sub[..., 1], sub[..., 2]
    # plaster colours only: near-white, red / pink edge, pink fill (pinker than skin: B close to G); never eye blue, hair grey, outline
    white = (mn > 215) & (mx - mn < 35)
    red = (r > 190) & (r - g > 45) & (r - b > 30) & (np.abs(g - b) < 45) & (g < 200)
    pink = (r > 225) & (g - b < 22) & (g > 150)
    cand = white | red | pink
    core = ndimage.binary_opening(cand, iterations=2)  # thin bridges to the eye white / hood trim break here
    lab, n = ndimage.label(core, np.ones((3, 3)))
    if not n:
        return np.zeros(rgb.shape[:2], bool)
    # the plaster = the biggest blob holding BOTH white and red (eye whites / glints have no red, the hood trim little white)
    score = [((lab == k) & white).sum() * ((lab == k) & red).sum() for k in range(1, n + 1)]
    keep = lab == (int(np.argmax(score)) + 1)
    keep = ndimage.binary_fill_holes(ndimage.binary_dilation(keep, iterations=2) & cand | keep)
    pts = np.argwhere(keep)[:, ::-1].astype(np.int32)
    hull = np.zeros(sub.shape[:2], np.uint8)
    cv2.fillConvexPoly(hull, cv2.convexHull(pts), 1)
    full = np.zeros(rgb.shape[:2], bool)
    full[y0:y1, x0:x1] = hull.astype(bool)
    return full


def jaw_line(im, fill, width=4):
    """Jaw outline under the plaster: quadratic fitted to the dark outline px (max < 90) left and right of the fill, in the lower part of
    the fill. Returns (below-jaw px of the fill, outline px to draw, outline colour) or None when no outline crosses the fill."""
    ys, xs = np.where(fill)
    if not ys.size:
        return None
    x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
    dark = im.max(-1) < 90
    band = np.zeros(fill.shape, bool)
    band[y0 + (y1 - y0) // 3:y1 + 30, max(0, x0 - 30):x1 + 31] = True
    pts = np.argwhere(dark & band & ~ndimage.binary_dilation(fill, iterations=1))
    left, right = pts[pts[:, 1] < x0 + 3], pts[pts[:, 1] > x1 - 3]
    if len(left) < 15 or len(right) < 15:
        return None
    p = np.concatenate([left, right])
    c = np.polyfit(p[:, 1], p[:, 0], 2)
    xx = np.arange(x0, x1 + 1)
    yy = np.polyval(c, xx)
    inside = (yy > y0) & (yy < y1 + 3)
    if inside.sum() < 5:
        return None
    line = np.zeros(fill.shape, bool)
    below = np.zeros(fill.shape, bool)
    for x, y in zip(xx, yy):
        if y > y0 and y < y1 + 3:
            line[int(round(y - width / 2.0)):int(round(y + width / 2.0)), x] = True
        below[max(0, int(round(y + width / 2.0))):, x] = True
    line &= ndimage.binary_dilation(fill, iterations=1)
    below &= fill
    col = np.median(im[dark & band].reshape(-1, 3), 0)
    return below, line, col


def below_src(im, fill, jaw):
    """Fill sources under the jaw: px around the fill below the fitted jaw (neck shadow / hair / hood), never the skin above it."""
    if jaw is None:
        return np.zeros(fill.shape, bool)
    near = ndimage.binary_dilation(fill, iterations=14) & ~fill & (im.max(-1) >= 90)
    rows = {}
    for y, x in np.argwhere(jaw[1]):
        rows[x] = max(rows.get(x, 0), y)
    if not rows:
        return np.zeros(fill.shape, bool)
    xs_l = np.array(sorted(rows))
    out = np.zeros(fill.shape, bool)
    for y, x in np.argwhere(near):
        k = xs_l[np.argmin(np.abs(xs_l - x))]
        if abs(k - x) <= 14 and y > rows[k]:
            out[y, x] = True
    return out


def remove(path, boxes, use_jaw=False):
    im = np.array(Image.open(path).convert("RGB"))
    out = im.copy()
    mask = np.zeros(im.shape[:2], bool)
    for box in boxes:
        mask |= bandage_hull(im, box)
    fill = ndimage.binary_dilation(mask, iterations=2)
    dark = im.max(-1) < 70
    fill &= ~(dark & ~mask)  # the cheek outline next to the plaster stays
    # only plaster-coloured or skin px are replaced: outline, hair, eye px inside the hull stay as drawn
    r, g, b = [im[..., k].astype(np.int32) for k in range(3)]
    plaster = ((im.min(-1) > 215) & (im.max(-1).astype(np.int32) - im.min(-1) < 35)) | ((r > 190) & (r - g > 45) & (r - b > 30)) | ((r > 225) & (g - b < 22) & (g > 150))
    mx, mn = im.max(-1).astype(np.int32), im.min(-1).astype(np.int32)
    keepers = (mx < 90) | ((mx - mn < 18) & (mx < 215)) | ((b > r) & (b - g > 25)) | ((mx < 150) & ((mx - mn) < 0.35 * mx))  # outline, grey hair, eye blue, dull shadow
    fill &= ~keepers
    jaw = jaw_line(im, fill) if use_jaw else None  # (below-jaw px of the fill, outline px, outline colour) or None
    below = jaw[0] if jaw is not None else np.zeros(fill.shape, bool)
    # fill = normalised convolution of the surrounding SKIN only (eye, hair, outline never bleed in), widened until every px is covered
    res = np.zeros(im.shape, np.float32)
    for region, src in ((fill & ~below, skin_of(im) & ~fill), (fill & below, below_src(im, fill, jaw))):
        done = np.zeros(fill.shape, bool)
        for sigma in (4, 6, 10, 16, 24):
            w = ndimage.gaussian_filter(src.astype(np.float32), sigma)
            ok = region & ~done & (w > 0.02)
            for ch in range(3):
                v = ndimage.gaussian_filter(im[..., ch].astype(np.float32) * src, sigma) / np.maximum(w, 1e-6)
                res[..., ch][ok] = v[ok]
            done |= ok
    if jaw is not None:  # the jaw outline the plaster covered, along the curve fitted to the outline on both sides
        res[jaw[1]] = jaw[2]
        fill = fill | jaw[1]
    res = res.astype(np.uint8)
    out[fill] = res[fill]
    return out, fill


if __name__ == "__main__":
    for rel, boxes in BOXES.items():
        src = os.path.join(SRC, rel)
        out, fill = remove(src, boxes)
        d = os.path.join(os.path.dirname(src), "nobandage")
        os.makedirs(d, exist_ok=True)
        Image.fromarray(out).save(os.path.join(d, os.path.basename(rel)))
        print(rel, int(fill.sum()), "px filled")
