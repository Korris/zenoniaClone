"""Eyes + brows rules of the Warrior Trickster modular face layers (user 29/11/2026: "default lông mày màu đen, cho phép đổi màu mắt thôi").

  black_brows(cell, eye_y)   every face's brows -> near-black #241C26 (ChatGPT's brow colour, not dyed), shading kept; matte-thin brows
                             (method B on light-brown brows) get their alpha stretched so they read solid black, not grey-brown.
  dye_iris(cells, eye_ys, is_iris)  the iris ONLY -> neutral grey on the HeroRecolor Ramp5 knots (trickster_modular_hair.to_grey, the hair's
                             own mapping) + a mask strip (R = iris) + the face's own iris tones ("deep,shadow,base,light,line" = class.json
                             face eyeRamp, the default eye colour). Whites, lashes / eye outline, catch-lights, brows, mouth untouched.
  eye_line(cell)             eye centre row of a face cell (its iris blobs), for the band the two rules above use.
Iris tests: RED_IRIS (face 1 / 3 "Mischievous"), BLUE_IRIS (faces 4-8: ChatGPT painted every new iris Sapphire Blue on purpose, so the mask
is a clean hue cut; face 0 = the approved blue eyes too).
"""
import numpy as np
from scipy import ndimage

import trickster_modular_hair as hairmod

BROW = np.array([0x24, 0x1C, 0x26], float)  # ChatGPT 29/11: every brow near-black #241C26
EYE_BAND = (-14, 13)  # rows around the eye line that may hold the iris (the mouth sits ~25 px lower)
TALL_EYE_BAND = (-22, 22)  # 29/11 lineup-2 faces: tall irises (the lower iris glow fell outside (-14, 13) and stayed blue on red / purple eyes)


def RED_IRIS(rgb):
    r, g, b = [rgb[..., i].astype(int) for i in range(3)]
    return (r > g + 60) & (r > b + 40) & (r > 120)


def BLUE_IRIS(rgb):
    r, g, b = [rgb[..., i].astype(int) for i in range(3)]
    return (b > r + 35) & (b > g + 8) & (b > 70)


def eye_line(cell, is_iris):
    """Mean row of the iris pixels in the upper part of a face cell, or None (back dirs: empty cells)."""
    op = cell[..., 3] > 100
    m = op & is_iris(cell[..., :3])
    m[hairmod.HAY + 70:] = False  # never the mouth
    ys = np.where(m)[0]
    return float(np.median(ys)) if len(ys) >= 6 else None


def iris_mask(cell, eye_y, is_iris, brow=None, eye_band=EYE_BAND):
    """Bool iris (+ pupil) of a face cell: iris-hue pixels in the eye band, holes filled (the pupil), catch-lights / whites left out."""
    rgb = cell[..., :3].astype(int)
    a = cell[..., 3] > 60
    m = a & is_iris(rgb)
    band = np.zeros(m.shape, bool)
    band[max(0, int(eye_y + eye_band[0])):int(eye_y + eye_band[1])] = True
    m &= band
    if brow is not None:
        m &= ~brow
    m = ndimage.binary_fill_holes(ndimage.binary_closing(m, iterations=1)) & a & band
    white = (rgb.min(-1) > 190) & (rgb.max(-1) - rgb.min(-1) < 50)  # catch-light / eye white
    lab, n = ndimage.label(m)
    if n:  # drop specks (stray hue pixels on a lash)
        sizes = ndimage.sum(m, lab, range(1, n + 1))
        m = np.isin(lab, np.where(sizes >= 4)[0] + 1)
    return m & ~white


def brow_mask(cell, eye_y, carries_skin=False):
    """Bool brows: opaque pieces wholly above the iris line, centre >= 6 px over it (brows sit only ~15 px over the iris on face 0, and the
    reddish-brown brows of faces 1-3 pass the red iris test, so never pick them by hue). A detached lash flick passes too: harmless, it is
    near-black already."""
    a = cell[..., 3]
    brow = np.zeros(a.shape, bool)
    if eye_y is None:
        return brow
    import trickster_modular_face as facemod
    lab, n = ndimage.label((a > 40) & ~facemod.skinish(cell))  # faces 0 / 1 carry skin pixels joining brow and lash: split on non-skin
    for i in range(1, n + 1):
        piece = lab == i
        ys = np.where(piece)[0]
        if ys.mean() < eye_y - 6 and ys.max() < eye_y:
            brow |= piece
    skin = facemod.skinish(cell)
    if not carries_skin:  # a matte face (2-9) has no skin pixels: grow over the light-brown brow core too
        rows = np.arange(a.shape[0])[:, None] < eye_y - 2
        return ndimage.binary_dilation(brow, iterations=3) & (a > 0) & rows
    filled = ndimage.binary_fill_holes(brow)  # face 1's brows are a dark rim around a skin-light fill: take the fill too
    rows = np.arange(a.shape[0])[:, None] < eye_y - 2
    soft = ndimage.binary_dilation(brow, iterations=3) & (a > 0) & (a < 235) & rows  # face 3's light-brown brow core: matte, never opaque skin
    return (filled | soft | (ndimage.binary_dilation(brow, iterations=1) & ~skin)) & (a > 0)


def black_brows(cell, brow):
    """Brows -> near-black, lightness order kept, alpha stretched."""
    out = cell.copy()
    a = cell[..., 3].astype(float)
    if not brow.any():
        return out
    l = hairmod.lum_of(cell[..., :3].astype(float))
    lo, hi = np.percentile(l[brow], [5, 95])
    t = np.clip((l - lo) / max(1e-3, hi - lo), 0, 1)
    rgb = BROW[None, None, :] * (0.62 + 0.62 * t[..., None])  # dark core #161118 .. soft edge #2C2230
    out[..., :3] = np.where(brow[..., None], np.clip(rgb, 0, 255), cell[..., :3]).astype(np.uint8)
    q = np.percentile(a[brow & (a > 40)], 85) if (brow & (a > 40)).any() else 255.0
    out[..., 3] = np.where(brow, np.clip(a * 255.0 / max(q, 60.0), 0, 255), a).astype(np.uint8)
    return out


def drop_specks(cell, min_px=6):
    """Opaque crumbs smaller than min_px (a stray tick on the head edge of a mirrored dir) -> transparent."""
    lab, n = ndimage.label(cell[..., 3] > 40)
    if not n:
        return cell
    sizes = ndimage.sum(np.ones(lab.shape), lab, range(1, n + 1))
    peak = ndimage.maximum(cell[..., 3], lab, range(1, n + 1))
    sizes = np.where(peak < 100, 0, sizes)  # faint dashes along a mirrored head edge (registration ghost): never a feature
    small = np.isin(lab, np.where(sizes < min_px)[0] + 1)
    out = cell.copy()
    out[..., 3] = np.where(ndimage.binary_dilation(small, iterations=1) & ~np.isin(lab, np.where(sizes >= min_px)[0] + 1), 0, cell[..., 3])
    return out


def dye_iris(cells, is_iris, carries_skin=False, eye_band=EYE_BAND):
    """(cells with the iris grey, mask cells (R = iris), own tones "#deep,#shadow,#base,#light,#line" or None). Brows go black too."""
    cells = [drop_specks(c) for c in cells]
    eye_ys = [eye_line(c, is_iris) for c in cells]
    brows = [brow_mask(c, y, carries_skin) for c, y in zip(cells, eye_ys)]  # carries_skin: faces 0 / 1 hold skin pixels round the features
    masks = [iris_mask(c, y, is_iris, b, eye_band) if y is not None else np.zeros(c.shape[:2], bool) for c, y, b in zip(cells, eye_ys, brows)]
    only = []
    for c, m in zip(cells, masks):
        o = c.copy()
        o[..., 3] = np.where(m, np.maximum(c[..., 3], 200), 0)
        only.append(o)
    if not any(m.any() for m in masks):
        return [black_brows(c, b) for c, b in zip(cells, brows)], None, None
    grey, tones = hairmod.to_grey(only)  # the hair's lightness -> Ramp5 knots mapping, here on the iris pixels alone
    out, mcells = [], []
    for c, g, m, b in zip(cells, grey, masks, brows):
        o = c.copy()
        o[..., :3] = np.where(m[..., None], g[..., :3], c[..., :3])
        out.append(black_brows(o, b))
        mk = np.zeros_like(c)
        mk[..., 0] = np.where(m, 255, 0)
        mk[..., 3] = 255
        mcells.append(mk)
    return out, mcells, ",".join(tones)
