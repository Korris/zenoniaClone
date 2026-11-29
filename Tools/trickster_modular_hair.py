"""Hair strips of the Warrior Trickster modular idle (Tools/build-warrior-trickster-modular-skin.py).

Every hair cell is HCW x HCH with the head anchor (bald skull centre of that dir's body cell) at (HAX, HAY), so HeroLayeredView places it on
body.json's head anchor with no scale (w = refW = REF_W). Hair is neutral grey: HeroRecolor's 5-tone ramp gives it its colour.
  style 0 (default blond): 8 cells cut from the APPROVED one-piece idle (hair0_mask: blond hair without the ears / brows / forehead skin), so the modular look keeps the painted hair; the blond
          tones become class.json hairRamp (the skin's own colour).
  style 1: ChatGPT second hairstyle drawn on the 5 bald heads we sent (ref/bald-heads-5dir-for-hair2.png); each head is matched
          back onto its body by the skin (face / ears / neck), hair = the non-skin, non-hoodie pixels of the head; 5 cells (left dirs mirrored).
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import trickster_modular_core as core

HCW, HCH, HAX, HAY = 320, 300, 160, 170
REF_W = 100.0
ART = os.path.join(core.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-modular")
HAIR2_SRC = os.path.join(ART, "src/trickster-hair1-5dir-chatgpt-1.png")
TONE_DST = np.array([0.10, 0.28, 0.41, 0.65, 0.88])  # HeroRecolor Ramp5 knots: line, deep, shadow, base, light


def lum_of(rgb):
    return (0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]) / 255.0


def cell_around(src, mask, anchor):
    """HCW x HCH cell of src (masked) with `anchor` (cell px of src) at (HAX, HAY)."""
    out = np.zeros((HCH, HCW, 4), np.uint8)
    x0, y0 = int(round(anchor[0] - HAX)), int(round(anchor[1] - HAY))
    m = src.copy()
    m[..., 3] = np.where(mask, m[..., 3], 0)
    H, W = src.shape[:2]
    sx0, sy0, sx1, sy1 = max(0, x0), max(0, y0), min(W, x0 + HCW), min(H, y0 + HCH)
    out[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = m[sy0:sy1, sx0:sx1]
    return out


def to_grey(cells):
    """Cells -> neutral grey, one lightness mapping for all of them (percentiles of every hair pixel onto the ramp knots); returns
    (grey cells, the source tones deep, shadow, base, light, line as #RRGGBB)."""
    vals, cols = [], []
    for c in cells:
        sel = c[..., 3] > 160
        vals.append(lum_of(c[..., :3].astype(float))[sel])
        cols.append(c[..., :3][sel].astype(float))
    vals, cols = np.concatenate(vals), np.concatenate(cols)
    src = np.percentile(vals, [2, 12, 25, 55, 93])
    tones = []
    for lo, hi in ((8, 16), (20, 30), (50, 60), (90, 96), (0, 4)):
        pl, ph = np.percentile(vals, [lo, hi])
        pick = (vals >= pl) & (vals <= ph)
        tones.append("#%02X%02X%02X" % tuple(int(v) for v in np.median(cols[pick], axis=0)))
    out = []
    for c in cells:
        g = np.interp(lum_of(c[..., :3].astype(float)), src, TONE_DST, left=0.05, right=0.95)
        v = np.clip(g * 255.0, 0, 255).astype(np.uint8)
        o = c.copy()
        o[..., 0] = o[..., 1] = o[..., 2] = v
        out.append(o)
    return out, tones


def hair0_mask(ref, it=2):
    """Hair pixels of the approved idle for style 0 (29/11 fix of core.blond_mask, which the bald-body fit still uses): blond_mask took the
    ear (its outline is "dark near blond", the skin inside became an enclosed hole), the forehead skin between the bangs and the painted
    orange-brown brows / lash tips into the hair layer; greyed and dyed (silver) they drew white ears, white strokes round the faces' brows
    and dark specks at the temples. Kept: the hair core (blond, cream highlight, thick warm / dark masses; thin dark strokes in the face zone
    are brows / lashes, never a mass), its rim within 2 px (strand lines, never skin), the soft silhouette outline within 4 px, and small
    enclosed holes that are highlight cream / yellow (g/r >= 0.92 or yellow), never skin or ear (g/r 0.74-0.91)."""
    r, g, b = [ref[..., i].astype(float) for i in range(3)]
    a = ref[..., 3]
    cand = core.blond_mask(ref)
    lum = (r + g + b) / 3.0
    warm = cand & (r > 90) & (b < 0.66 * r) & (g > 0.35 * r)
    blond = warm & (r > 140) & (g > 0.55 * r)
    pale = cand & (r > 215) & (((g > 0.91 * r) & (b < 0.83 * r)) | ((g > 0.93 * r) & (b < 0.89 * r)))
    dark = cand & (lum < 120)
    dmass = ndimage.binary_opening(dark, iterations=it)
    face = face_zone(ref)
    core_hair = blond | pale | ndimage.binary_opening(warm, iterations=it) | (dmass & ~face)
    return finish_mask(ref, cand, core_hair, dark, lambda gr, br: (gr >= 0.92) | ((gr >= 0.88) & (br <= 0.72)))  # cream / yellow highlight


def face_zone(rgba):
    """Bool zone from 40 px over the blue eyes down, 24 px beyond them: brows, lashes, temples (thin dark strokes there are the face's)."""
    zone = np.zeros(rgba.shape[:2], bool)
    e = core.eyes(rgba)
    if e is not None:
        ey = min(p[0] for p in e)
        xs = [p[1] for p in e]
        zone[max(0, int(ey) - 40):, max(0, int(min(xs)) - 24):int(max(xs)) + 25] = True
    return zone


def finish_mask(rgba, cand, core_hair, dark, hole_ok):
    """End of hair0_mask: the core's big blobs + its rim (candidate pixels within 2 px, never skin) + the soft silhouette
    outline within 4 px + small enclosed holes whose mean colour passes hole_ok(g/r, b/r) (highlights, not skin / ear)."""
    r, g, b = [rgba[..., i].astype(float) for i in range(3)]
    a = rgba[..., 3]
    lab, n = ndimage.label(core_hair)
    if n:
        sizes = ndimage.sum(core_hair, lab, range(1, n + 1))
        core_hair = np.isin(lab, np.where(sizes >= 0.02 * sizes.max())[0] + 1)
    bg = ndimage.binary_dilation(a < 16, iterations=2)
    rim = cand & ~_skinish(rgba) & ~skin(rgba) & (ndimage.binary_dilation(core_hair, iterations=2) |
                                                  ((dark | (a < 200)) & bg & ndimage.binary_dilation(core_hair, iterations=4)))
    m = core_hair | rim
    holes = ndimage.binary_fill_holes(m) & ~m & (a > 20)  # highlight dashes inside the hair stay; the forehead between bangs is bigger
    lab, n = ndimage.label(holes)
    if n:
        sizes = ndimage.sum(holes, lab, range(1, n + 1))
        gr = ndimage.mean(g / np.maximum(r, 1), lab, range(1, n + 1))
        br = ndimage.mean(b / np.maximum(r, 1), lab, range(1, n + 1))
        m |= np.isin(lab, np.where((sizes <= 60) & hole_ok(gr, br))[0] + 1)
    return m


def _skinish(rgba):
    from trickster_modular_face import skinish
    return skinish(rgba)


def default_hair(refs, anchors):
    """Style 0: 8 grey cells cut from the approved idle (hair0_mask) + its blond ramp."""
    cells = [cell_around(refs[d], hair0_mask(refs[d]), anchors[d]) for d in range(8)]
    return to_grey(cells)


def second_hair(bodies, anchors):
    """Style 1 (5 cells), or None while the ChatGPT image is missing. ChatGPT re-lays the strip out (other canvas, other head size), so each
    of its 5 heads is found as a figure and located by template matching: the body's own bald head crop (face, ears, neck, hoodie; the skull's
    upper half left out because the new hair covers it) searched over scales of the ChatGPT head (cv2.matchTemplate, masked)."""
    if not os.path.exists(HAIR2_SRC):
        return None
    import cv2
    figs = core.skins.figures(HAIR2_SRC, "magenta", 5)
    cells = []
    k_front = None  # ChatGPT draws the 5 heads one size: the front head (eyes, mouth: a sure match) sets the scale, the others search +-6 % of it
    for j in range(5):
        body = bodies[j]
        cx, cy = anchors[j]
        x0, y0, cw, ch = int(cx - 90), int(cy - 90), 180, 175
        tpl = body[y0:y0 + ch, x0:x0 + cw]
        mask = (tpl[..., 3] > 128).astype(np.uint8)
        mask[:int(cy - y0)] = 0  # the skull above its centre: under the new hair
        T = on_magenta(tpl)
        best = None
        for k in (np.arange(0.30, 0.62, 0.01) if k_front is None else k_front * np.arange(0.94, 1.061, 0.01)):
            f = core.resize(figs[j], k)
            F = on_magenta(np.pad(f, ((40, 40), (40, 40), (0, 0))))
            if F.shape[0] < ch or F.shape[1] < cw:
                continue
            r = cv2.matchTemplate(F, T, cv2.TM_CCORR_NORMED, mask=mask)
            _, mv, _, ml = cv2.minMaxLoc(r)
            if best is None or mv > best[0]:
                best = (mv, k, ml)
        _, k, (mx, my) = best
        if k_front is None:
            k_front = k
        f = core.resize(figs[j], k)
        px, py = x0 - (mx - 40), y0 - (my - 40)
        # the back views match the neck poorly (the new hair covers it): lift / shift the head until its hair covers the bald skull's upper half
        skull_top = body[..., 3] > 128
        skull_top[int(cy):] = False
        dy_used = 0
        for dy in (range(0, -41, -2) if j >= 3 else [0]):  # front / side views: the face match is sure, keep it
            covs = []
            for dx in (range(-8, 9, 2) if j >= 3 else [0]):
                full = core.paste(np.zeros_like(body), f, px + dx, py + dy)
                hm = hair_of(full, body)
                covs.append(((hm & skull_top).sum() / float(skull_top.sum()), dx, full, hm))
            cov, dx, full, hm = max(covs, key=lambda c: c[0])
            if cov >= 0.97 or dy == -40 or j < 3:
                dy_used = dy
                break
        cells.append(cell_around(full, hm, anchors[j]))
        print("hair 1 dir %d: scale %.2f, match %.3f, lifted %d px, skull covered %.0f %%" % (j, k, best[0], -dy_used, cov * 100))
    return to_grey(cells)[0]


def on_magenta(rgba):
    """RGBA -> BGR uint8 on #FF00FF (the matching sees the same background as the ChatGPT image)."""
    a = rgba[..., 3:4].astype(float) / 255.0
    rgb = rgba[..., :3].astype(float) * a + np.array([255.0, 0.0, 255.0]) * (1 - a)
    return np.ascontiguousarray(rgb[..., ::-1].astype(np.uint8))


def hair_of(head, body):
    """Hair pixels of a redrawn head placed on the body cell: brown (blue and green well under red: not skin, not the cream hoodie),
    above the neck, the hair mass only; the dark outline next to it; enclosed highlights."""
    a = head[..., 3] > 40
    r, g, b = [head[..., i].astype(float) for i in range(3)]
    ys = np.where((body[..., 3] > 128).any(1))[0]
    neck = ys.min() + int((ys.max() - ys.min()) * 0.40)
    lumv = (r + g + b) / 3.0
    brown = a & (b < 0.55 * r) & (g < 0.74 * r) & (lumv > 45) & (r > 70)
    brown[neck:] = False
    lab, n = ndimage.label(ndimage.binary_closing(brown, iterations=2))
    if n:
        sizes = ndimage.sum(np.ones_like(brown), lab, range(1, n + 1))
        brown = brown & np.isin(lab, np.where(sizes >= 0.15 * sizes.max())[0] + 1)
    dark = a & (lumv <= 70) & ndimage.binary_dilation(brown, iterations=3)
    dark[neck:] = False
    m = brown | dark
    return m | (ndimage.binary_fill_holes(ndimage.binary_closing(m, iterations=2)) & a & ~skin(head))




def skin(rgba):
    """Peach skin pixels (red high, green and blue a bit lower)."""
    r, g, b, a = [rgba[..., i].astype(float) for i in range(4)]
    return (a > 128) & (r > 200) & (g > 0.72 * r) & (g < 0.95 * r) & (b > 0.62 * r) & (b < 0.9 * r)
