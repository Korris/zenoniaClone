"""Same face size for every whole-head combo (Warrior "trickster-baked", 30/11; user: switching face / hairstyle changed the head size).

ChatGPT draws each (face, hairstyle) head at its own size. Per dir, every combo drawing is resampled with ONE uniform scale + offset so its
FACE (eye centres, skin of face / ears / neck: never the hair silhouette) matches the reference combo (face 0 x hairstyle 0):
  - both drawings show 2 irises: scale = eye spacing ratio, offset = eye midpoint, then a +-2 px skin IoU refine;
  - else (side / back views): scale + offset searched for the best skin-mask IoU, the eye distance added when one eye shows.
The whole cell is resampled (LANCZOS), nothing is cut or subtracted.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

import baked_face_swap as fs
import baked_hair_dye as dye


def features(cell, cut):
    """(skin mask above the cut + 3, eye centres [(x, y)] left to right) of one registered drawing (key-blue irises)."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    a = cell[..., 3] > 128
    skin = a & (hue >= 5) & (hue <= 45) & (sat > 0.12) & (sat <= 0.55) & (val > 0.6)
    skin[cut + 3:] = False
    lab, n = ndimage.label(skin)
    if n:
        sizes = ndimage.sum(skin, lab, range(1, n + 1))
        skin = np.isin(lab, np.where(sizes >= 40)[0] + 1)
    iw = fs.iris_weight(cell) > 0.5
    iw[cut:] = False
    lab, n = ndimage.label(iw)
    eyes = []
    for k in range(1, n + 1):
        m = lab == k
        if m.sum() >= 25:
            y, x = ndimage.center_of_mass(m)
            eyes.append((x, y))
    return skin, sorted(eyes)


def transform(cell, s, cx, cy, tx, ty):
    """Scale by s about (cx, cy), then move that point to (tx, ty): LANCZOS resample of the whole RGBA cell (premultiplied)."""
    h, w = cell.shape[:2]
    a = cell[..., 3:4].astype(np.float32) / 255.0
    pre = np.dstack([cell[..., :3] * a, cell[..., 3:4].astype(np.float32)])
    inv = 1.0 / s
    coeffs = (inv, 0, cx - tx * inv, 0, inv, cy - ty * inv)  # output (x, y) -> input
    out = np.zeros_like(pre)
    for ch in range(4):
        im = Image.fromarray(pre[..., ch].astype(np.float32), "F")
        out[..., ch] = np.array(im.transform((w, h), Image.AFFINE, coeffs, resample=Image.BICUBIC))
    al = np.clip(out[..., 3], 0, 255)
    rgb = np.where(al[..., None] > 0.5, out[..., :3] / np.maximum(al[..., None], 1e-3) * 255.0, 0)
    return np.dstack([np.clip(rgb, 0, 255), al]).astype(np.uint8)


def _mask_tf(m, s, cx, cy, tx, ty):
    return transform(np.dstack([np.zeros(m.shape + (3,), np.uint8), (m * 255).astype(np.uint8)]), s, cx, cy, tx, ty)[..., 3] > 128


def _iou(a, b):
    return (a & b).sum() / float((a | b).sum() + 1)


def face_region(cell, cut):
    """Opaque px above the cut that are not hair (grey) and not the red hood: the face, ears, neck with their lines."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    hair = ndimage.binary_dilation(dye.grey_hair_weight(cell) > 0.3, iterations=2)
    hood = (sat > 0.5) & (val > 0.3) & ((hue < 35) | (hue > 330))
    m = (cell[..., 3] > 128) & ~hair & ~hood
    m[cut:] = False
    m[:max(0, cut - 170)] = False
    return m


def match(cell, cut, ref_cell):
    """cell resampled (one uniform scale + offset) so its face region matches ref_cell's: colour difference on the face px of both, 150
    where only one has face. Coarse search at half size, refined at full size. Returns (cell, (scale, dx, dy), cost)."""
    fr, fc = face_region(ref_cell, cut), face_region(cell, cut)
    if fr.sum() < 200 or fc.sum() < 200:
        return cell, (1.0, 0.0, 0.0), 0.0
    ys, xs = np.where(fr)
    y0, y1, x0, x1 = max(0, ys.min() - 20), ys.max() + 20, max(0, xs.min() - 20), xs.max() + 20
    yc, xc = np.where(fc)
    cx, cy = xc.mean(), yc.mean()
    tx0, ty0 = xs.mean(), ys.mean()
    R = ref_cell[y0:y1, x0:x1, :3].astype(np.float32)
    FR = fr[y0:y1, x0:x1]
    src = cell.copy()
    src[..., 3] = np.where(fc, src[..., 3], 0)

    def cost(s, tx, ty, step=1):
        t = transform(src, s, cx, cy, tx, ty)[y0:y1:step, x0:x1:step]
        ft = t[..., 3] > 128
        fr_ = FR[::step, ::step]
        both = ft & fr_
        d = np.abs(t[..., :3].astype(np.float32) - R[::step, ::step]).sum(-1) / 3.0
        return (d[both].sum() + 150.0 * (ft ^ fr_).sum()) / float((ft | fr_).sum() + 1)
    best = None
    for s in np.arange(0.90, 1.101, 0.02):
        for dy in range(-12, 13, 3):
            for dx in range(-12, 13, 3):
                c = cost(s, tx0 + dx, ty0 + dy, 2)
                if best is None or c < best[0]:
                    best = (c, s, tx0 + dx, ty0 + dy)
    for step_s in (0.01, 0.005):
        _, s0, tx, ty = best
        for s in (s0 - step_s, s0, s0 + step_s):
            for dy in (-2, -1, 0, 1, 2):
                for dx in (-2, -1, 0, 1, 2):
                    c = cost(s, tx + dx, ty + dy)
                    if c < best[0]:
                        best = (c, s, tx + dx, ty + dy)
    c, s, tx, ty = best
    return transform(cell, s, cx, cy, tx, ty), (round(float(s), 3), round(float(tx - cx), 1), round(float(ty - cy), 1)), round(float(c), 1)
