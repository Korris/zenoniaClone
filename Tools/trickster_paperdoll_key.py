"""Asteria Paper Doll V3 (29/11/2026): key removal + edge matting + alpha validation for isolated ChatGPT assets (hair / face features).

ChatGPT's rule (docs/reference/character-trickster-style/hair-face-without-cut-tool-answer-chatgpt.txt, step 5): no global colour threshold,
no strong erode / dilate. Here:
  key_layers(rgb)  background = key-coloured pixels FLOOD-FILLED from the image border (both flat keys: #FF00FF background and the #00FF00
                   head placeholder that touches it); enclosed key regions (magenta between strands, the green face under the bangs) are
                   handled explicitly: a closed region counts as key only when it is clearly key (core distance) and >= MIN_HOLE px,
                   everything else stays art. Returns alpha, de-spilled colour and the green placeholder mask (for registration).
  matte            the 1-2 px rim between art and key: alpha from projecting the pixel onto the line key -> nearest solid art colour,
                   colour = that art colour (so no pink / green fringe survives, and nothing is eroded).
  validate(rgba)   counts: half-transparent pixels inside the art, small loose components, key-hued pixels left.
"""
import numpy as np
from scipy import ndimage

MAGENTA = np.array([255.0, 0.0, 255.0])
GREEN = np.array([0.0, 255.0, 0.0])
MIN_HOLE = 6  # px: an enclosed key region smaller than this is kept as art only if it is not clearly key


def key_distance(rgb, key):
    """0 = exactly the key colour; hue-aware: a darker / lighter key (shade, JPEG-ish noise) is still near."""
    rgb = rgb.astype(float)
    if key is MAGENTA:
        # magenta at any brightness: R and B high and alike, G low
        m = np.minimum(rgb[..., 0], rgb[..., 2])
        score = (m - rgb[..., 1]) / np.maximum(1.0, np.maximum(rgb[..., 0], rgb[..., 2]))
        diff = np.abs(rgb[..., 0] - rgb[..., 2]) / 255.0
        return np.clip(1.0 - score, 0, 2) + diff * 1.5
    score = (rgb[..., 1] - np.maximum(rgb[..., 0], rgb[..., 2])) / np.maximum(1.0, rgb[..., 1])
    return np.clip(1.0 - score, 0, 2)


def is_key(rgb, loose=0.45, bright=110):
    """Bool maps (magenta-like, green-like) at a loose tolerance (used only for the flood fill, which must touch the border). The key must
    also be BRIGHT: a dark green / purple tinted pixel is the anti-aliased mix of a black stroke (lashes, brows, outline) with the key, art
    for the matte to un-mix, never background (that flood-filled holes into the lash wings)."""
    rgb = rgb.astype(float)
    mag = (key_distance(rgb, MAGENTA) < loose) & (np.minimum(rgb[..., 0], rgb[..., 2]) > bright)
    grn = (key_distance(rgb, GREEN) < loose) & (rgb[..., 1] > bright)
    return mag, grn


def key_layers(rgb, core=0.18):
    """(alpha float 0..1, colour float RGB de-spilled, green placeholder bool, report dict)."""
    rgb = rgb.astype(float)
    mag, grn = is_key(rgb)
    # anti-aliased seam between the two flat keys is a magenta/green mix (~#808080): key, never art, but only right on that seam
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mix = (np.abs(r - b) < 45) & (np.abs(r + g - 255) < 60)
    mix &= ndimage.binary_dilation(mag, iterations=2) & ndimage.binary_dilation(grn, iterations=2)
    keyish = mag | grn | mix
    lab, n = ndimage.label(keyish)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    border = border[border > 0]
    # the green placeholders touch the magenta border region, so they are one flood region with it
    bg = np.isin(lab, border)
    # enclosed key regions: explicit decision per region
    holes_taken, holes_kept = 0, 0
    dm, dg = key_distance(rgb, MAGENTA), key_distance(rgb, GREEN)
    for i in range(1, n + 1):
        if i in border:
            continue
        reg = lab == i
        size = int(reg.sum())
        coreish = ((dm < core) | (dg < core)) & reg
        if coreish.sum() >= max(MIN_HOLE, 0.5 * size):
            bg |= reg
            holes_taken += 1
        else:
            holes_kept += 1
    green = bg & (dg < dm)
    alpha, col = matte(rgb, bg, dm, dg)
    # green despill on art near the placeholder (no art is green: grey hair, blue / red irises, red mouths): G <= max(R, B)
    near = ndimage.binary_dilation(green, iterations=3) & ~bg
    col[..., 1] = np.where(near, np.minimum(col[..., 1], np.maximum(col[..., 0], col[..., 2])), col[..., 1])
    return alpha, col, green, {"enclosed_key_regions_removed": holes_taken, "enclosed_keyish_kept_as_art": holes_kept}


def matte(rgb, bg, dm, dg, rim=2):
    """Soft alpha in a `rim`-px band of art next to the key + de-spilled colour. Inside art: alpha 1, colour untouched."""
    alpha = (~bg).astype(float)
    col = rgb.copy()
    art = ~bg
    band = art & ndimage.binary_dilation(bg, iterations=rim)
    solid = art & ~band
    if not band.any():
        return alpha, col
    # nearest solid art pixel (its colour = F) and nearest key pixel (its colour = K) for every band pixel
    _, fi = ndimage.distance_transform_edt(~solid, return_indices=True)
    _, ki = ndimage.distance_transform_edt(~bg, return_indices=True)
    ys, xs = np.where(band)
    F = rgb[fi[0][ys, xs], fi[1][ys, xs]]
    K = np.where((dg[ki[0][ys, xs], ki[1][ys, xs]] < dm[ki[0][ys, xs], ki[1][ys, xs]])[:, None], GREEN, MAGENTA)
    C = rgb[ys, xs]
    fk = F - K
    a = np.clip(((C - K) * fk).sum(1) / np.maximum(1.0, (fk * fk).sum(1)), 0.0, 1.0)
    # a pixel that is itself plainly art-coloured (far from the key line) stays opaque
    keyness = np.minimum(dm[ys, xs], dg[ys, xs])
    a = np.where(keyness > 0.9, np.maximum(a, 0.85), a)
    alpha[ys, xs] = a
    # colour: un-mix the key, fall back to F where alpha is tiny
    un = (C - (1.0 - a[:, None]) * K) / np.maximum(a[:, None], 1e-3)
    un = np.where(a[:, None] > 0.35, un, F)
    # never let any key hue back in: clamp towards F's hue family
    col[ys, xs] = np.clip(0.5 * un + 0.5 * F, 0, 255)
    col[bg] = 0
    return alpha, col


def to_rgba(alpha, col):
    out = np.zeros(alpha.shape + (4,), np.uint8)
    out[..., :3] = np.clip(col, 0, 255).astype(np.uint8)
    out[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    out[out[..., 3] == 0, :3] = 0
    return out


def drop_small(rgba, min_px=12):
    """Loose crumbs (< min_px opaque px, not near a bigger piece) -> transparent; returns (rgba, dropped count)."""
    op = rgba[..., 3] > 40
    lab, n = ndimage.label(op, structure=np.ones((3, 3)))
    if not n:
        return rgba, 0
    sizes = ndimage.sum(np.ones(op.shape), lab, range(1, n + 1))
    small = np.where(sizes < min_px)[0] + 1
    out = rgba.copy()
    kill = np.isin(lab, small)
    big = ndimage.binary_dilation(np.isin(lab, np.where(sizes >= min_px)[0] + 1), iterations=2)
    kill &= ~big
    out[kill] = 0
    faint = (rgba[..., 3] > 0) & (rgba[..., 3] <= 40) & ~ndimage.binary_dilation(op, iterations=2)
    out[faint] = 0
    return out, len(small)


def validate(rgba, name=""):
    """Alpha / key report of a keyed asset: dict of counts (the importer prints it; a non-zero 'key_hue_left' or many 'semi_inside' fails)."""
    a = rgba[..., 3].astype(int)
    op = a > 200
    inside = ndimage.binary_erosion(ndimage.binary_fill_holes(a > 40), iterations=3)
    semi_inside = int((inside & (a > 0) & (a < 200)).sum())
    holes = int((inside & (a == 0)).sum())
    rgb = rgba[..., :3]
    dm, dg = key_distance(rgb, MAGENTA), key_distance(rgb, GREEN)
    bright = rgba[..., :3].max(-1) > 110  # near-black brows are tinted on purpose (#241C26): only a bright key hue is a leftover
    key_left = int(((a > 40) & bright & ((dm < 0.5) | (dg < 0.5))).sum())
    lab, n = ndimage.label(a > 40, structure=np.ones((3, 3)))
    sizes = ndimage.sum(np.ones(a.shape), lab, range(1, n + 1)) if n else []
    return {"name": name, "opaque_px": int(op.sum()), "semi_inside": semi_inside, "holes_inside": holes, "key_hue_left": key_left,
            "components": int(n), "small_components": int(sum(1 for s in sizes if s < 12))}
