"""Shared helpers of Tools/build-warrior-trickster-modular-skin.py (Warrior Trickster modular idle, 28/11/2026).

Keying (magenta, reused from Tools/build-warrior-trickster-test-skins.py), the approved one-piece Trickster idle cells (the reference every
layer is fitted to), hair / skin / eye segmentation and small image utilities. Cell coordinates are px, y down, origin top-left.
"""
import importlib.util
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
_spec = importlib.util.spec_from_file_location("trickster_skins", os.path.join(ROOT, "Tools/build-warrior-trickster-test-skins.py"))
skins = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(skins)  # alpha_of, despill_magenta, figures, DIR8

DIR8 = skins.DIR8
REF_SHEET = os.path.join(ROOT, "Assets/Resources/Sprites/classes/warrior/body/trickster-test/idle.png")
REF_BODY = os.path.join(ROOT, "Assets/Resources/Data/classes/warrior/test-skins/trickster/body.json")


def ref_cells():
    """The approved one-piece Trickster idle (8 Dir8 rows, sword + shield + hair baked in): list of RGBA arrays, one cell each."""
    import json
    with open(REF_BODY, encoding="utf-8") as fh:
        b = json.load(fh)
    s = np.array(Image.open(REF_SHEET).convert("RGBA"))
    return [s[i * b["cellH"]:(i + 1) * b["cellH"]] for i in range(8)], b


def key_image(path):
    """RGBA array of a ChatGPT image on #FF00FF (soft key + despill, magenta hue at any brightness is key)."""
    rgb = np.array(Image.open(path).convert("RGB")).astype(float)
    a = skins.alpha_of(rgb, "magenta")
    rgb = skins.despill_magenta(rgb, a)
    return np.dstack([rgb, a * 255.0]).astype(np.uint8)


def blond_mask(rgba, top_frac=0.42):
    """Blond hair pixels (warm yellow: blue well under red), plus the dark hair outline touching them; alpha > 0 only. Only the top
    `top_frac` of the figure (the gold sword guard / buckle lower down are never hair)."""
    r, g, b, a = [rgba[..., i].astype(float) for i in range(4)]
    ys = np.where((rgba[..., 3] > 128).any(1))[0]
    a = a.copy()
    if len(ys):
        a[int(ys.min() + (ys.max() - ys.min()) * top_frac):] = 0
    warm = (a > 20) & (r > 90) & (b < 0.66 * r) & (g > 0.35 * r) & (g < 0.97 * r)  # blond + its orange-brown strand lines
    blond = ndimage.binary_opening(warm & (g > 0.55 * r) & (r > 140), iterations=1)
    lab, n = ndimage.label(ndimage.binary_closing(blond, iterations=2))
    if n:  # the hair mass only (drops the gold star, buckle, sword guard): blobs of at least 15 % of the largest
        sizes = ndimage.sum(np.ones_like(blond), lab, range(1, n + 1))
        blond = np.isin(lab, np.where(sizes >= 0.15 * sizes.max())[0] + 1)
    # every warm region touching the blond mass (orange shadow of the back hair, strand lines); skin is never "warm" (blue too high)
    wl, wn = ndimage.label(warm)
    if wn:
        touch = np.unique(wl[blond & warm])
        blond = blond | np.isin(wl, touch[touch > 0])
    near = ndimage.binary_dilation(blond, iterations=3)
    dark = (a > 20) & ((r + g + b) / 3.0 < 120)
    pale = (a > 20) & (r > 215) & (g > 0.91 * r) & (b < 0.83 * r) & ndimage.binary_dilation(blond, iterations=6)  # highlight band
    hair = (blond & (warm | dark)) | ((warm | dark) & near) | pale
    # the pale highlight band is not "warm": take the enclosed holes of the hair mass, but never below the eyes' top (skin between bangs)
    holes = ndimage.binary_fill_holes(ndimage.binary_closing(hair, iterations=2)) & ~hair & (a > 20)
    e = eyes(rgba)
    if e is not None:
        holes[int(min(p[0] for p in e)) - 12:] = False
    return hair | holes


def eyes(rgba):
    """Centres (y, x) of the two blue eyes, left to right on screen, or None."""
    r, g, b, a = [rgba[..., i].astype(int) for i in range(4)]
    m = (b > r + 60) & (b > g + 20) & (a > 200)
    lab, n = ndimage.label(m)
    if n < 2:
        return None
    sizes = ndimage.sum(m, lab, range(1, n + 1))
    idx = np.argsort(sizes)[-2:] + 1
    return sorted([ndimage.center_of_mass(m, lab, i) for i in idx], key=lambda p: p[1])


def bbox(alpha, thr=128):
    ys, xs = np.where(alpha > thr)
    return ys.min(), ys.max() + 1, xs.min(), xs.max() + 1


def resize(rgba, k, resample=Image.LANCZOS):
    h, w = rgba.shape[:2]
    return np.array(Image.fromarray(rgba, "RGBA").resize((max(1, round(w * k)), max(1, round(h * k))), resample))


def paste(dst, src, x, y):
    """Alpha-composite src (RGBA array) onto dst (RGBA array) with its top-left at (x, y); returns dst."""
    im = Image.fromarray(dst, "RGBA")
    im.alpha_composite(Image.fromarray(src, "RGBA"), (int(x), int(y)))
    return np.array(im)


def skull(rgba, top_frac=0.30):
    """Bald skull of a body cell: (cx, cy, width). Width = the widest skin-and-outline row in the top `top_frac` of the figure above the
    ears' bottom; centre x of that row; cy = skull top + width / 2 (centre of the skull circle)."""
    a = rgba[..., 3] > 128
    y0, y1, _, _ = bbox(rgba[..., 3])
    h = y1 - y0
    best = (0, 0, 0)
    for y in range(y0, y0 + int(h * top_frac)):
        xs = np.where(a[y])[0]
        if len(xs) and xs.max() - xs.min() > best[0]:
            best = (xs.max() - xs.min() + 1, (xs.max() + xs.min()) / 2.0, y)
    w, cx, _ = best
    return cx, y0 + w / 2.0, float(w)


def to_hair_gray(rgba, mask):
    """Hair pixels -> neutral grey for HeroRecolor's 5-tone ramp: lightness remapped by percentiles so the outline, dark mass, main tone and
    highlight land on the ramp knots (0.10 / 0.41 / 0.65 / 0.88). Returns (grey RGBA, ramp of the source colours deep, shadow, base, light, line)."""
    rgb = rgba[..., :3].astype(float)
    lum = (0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]) / 255.0
    sel = mask & (rgba[..., 3] > 128)
    vals = lum[sel]
    src = np.percentile(vals, [2, 12, 25, 55, 93])
    dst = np.array([0.10, 0.28, 0.41, 0.65, 0.88])
    g = np.interp(lum, src, dst, left=0.05, right=0.95)
    tones = []
    for lo, hi in ((7, 17), (20, 32), (48, 62), (90, 97), (0, 4)):  # deep, shadow, base, light, line
        pl, ph = np.percentile(vals, [lo, hi])
        pick = sel & (lum >= pl) & (lum <= ph)
        tones.append("#%02X%02X%02X" % tuple(int(v) for v in np.median(rgb[pick], axis=0)))
    out = np.zeros_like(rgba)
    v = np.clip(g * 255.0, 0, 255).astype(np.uint8)
    out[..., 0] = out[..., 1] = out[..., 2] = v
    out[..., 3] = np.where(mask, rgba[..., 3], 0)
    return out, tones
