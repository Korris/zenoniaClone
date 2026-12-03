"""Faces x hairstyles for a fully drawn sprite (Warrior test skin "trickster-baked", 29/11), approach agreed with ChatGPT
(docs/reference/character-trickster-style/ingame-vs-lineup2/warrior-baked/face-eye-approach-chatgpt.txt):

  game layers per direction: body (neck down) < HEAD BASE of the hairstyle (skin, ears, its own copy of face 0, hair: hairBack slot)
                             < FACE PLATE of the face (eyes, brows, nose, mouth + the skin around them: face slot)
                             < HAIR OVERLAY of the hairstyle (hair pixels only: hair slot), so the fringe still falls over any face.
  A face is drawn ONCE (on a bald head, ChatGPT edit of the approved frame) and combines with every hairstyle / hair colour / eye colour.

  plate region P (style-0 cell coords) = pixels where the face drawings differ, + every iris (blue, grown) of faces and head bases,
  minus pixels that are hair in ANY hairstyle (the overlay covers them, and a plate must never carry hair), inside the head region.
  Feathered FEATHER px at its rim (skin over matching skin).
  Eyes: irises are drawn in a key BLUE (nothing else on a face is blue): mask R = iris weight, the blue becomes grey with its lightness
  histogram-matched to the grey irises of the modular faces (so palettes' eye ramps land the same way), each face's own blue read back
  as its eyeRamp (default look = the drawing). Brows (grey, above the eyes) get mask G: HeroLayeredView dyes G with the hair colour.
"""
import glob
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import baked_hair_dye as dye

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
DIFF_T = 70        # summed RGB difference marking a changed face pixel
EYE_GROW = 7       # px every iris is grown into the plate (whites, lashes, old iris specks)
COVER_GROW = 6     # px around style-0 hair whose face-0 pixels come from another hairstyle drawing (its strand outlines)
FEATHER = 2        # px soft rim of the plate
KNOTS = dye.KNOTS


def iris_weight(cell):
    """Soft iris mask of one RGBA cell: saturated blue pixels (any lightness: dark pupil rims too), fading on the anti-aliased rim."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    a = cell[..., 3] > 128
    core = a & (hue >= 195) & (hue <= 255) & (sat > 0.35) & (val > 0.12)
    lab, n = ndimage.label(core)
    if n:  # drop specks (a blue glint elsewhere): irises are blobs of 25+ px
        sizes = ndimage.sum(core, lab, range(1, n + 1))
        core = np.isin(lab, np.where(sizes >= 25)[0] + 1)
    # light cyan-blue parts of the iris (lower glow, anti-aliased rim): weight by saturation; pure white glints stay white
    soft = (hue >= 180) & (hue <= 265) & (sat > 0.10) & a
    w = core.astype(np.float32)
    rim = ndimage.binary_dilation(core, iterations=3) & ~core & soft
    w[rim] = np.clip((sat[rim] - 0.10) / 0.20, 0, 1)
    return w


def modular_iris_quantiles():
    ys = []
    for p in glob.glob(os.path.join(ROOT, "Assets/Resources/Sprites/classes/warrior/faces/trickster-modular/[0-9]*-mask.png")):
        sh = p.replace("-mask.png", ".png")
        if not os.path.exists(sh):
            continue
        m = np.array(Image.open(p).convert("RGBA"))[..., 0] > 200
        im = np.array(Image.open(sh).convert("RGBA")).astype(np.float32) / 255.0
        ys.append(dye.luma(im[..., :3])[m & (im[..., 3] > 0.5)])
    y = np.concatenate(ys) if ys else np.linspace(0.1, 0.9, 50)
    return np.percentile(y, np.linspace(0, 100, 101))


def brow_mask(cell, iris, region):
    """Grey brow strokes of the plate: neutral pixels, not white, above the top of the irises."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    chroma = rgb.max(-1) - rgb.min(-1)
    y = dye.luma(rgb)
    out = np.zeros(iris.shape, bool)
    rows = np.where(iris.any(1))[0]
    if not rows.size:
        return out
    top = rows.min()
    cand = region & (cell[..., 3] > 128) & (chroma < 0.10) & (y > 0.12) & (y < 0.80)
    cand[top:] = False
    cand[:max(0, top - 60)] = False
    return cand


def shift(cell, dy, dx):
    return np.roll(np.roll(cell, dy, 0), dx, 1)


def fit_face(cell0, cellf, head_region):
    """Small shift of a registered face drawing so its skin / collar around the head region matches style 0 (ring just outside)."""
    ring = ndimage.binary_dilation(head_region, iterations=6) & ~head_region
    ref = cell0.astype(np.float32)
    best = (None, 0, 0)
    for dy in range(-6, 7):
        for dx in range(-6, 7):
            s = shift(cellf, dy, dx).astype(np.float32)
            w = ring & (ref[..., 3] > 128) & (s[..., 3] > 128)
            if w.sum() < 50:
                continue
            err = np.abs(s[..., :3] - ref[..., :3]).sum(-1)[w].mean()
            if best[0] is None or err < best[0]:
                best = (err, dy, dx)
    return shift(cellf, best[1], best[2])


def build_faces(grey0, style_heads, style_masks, faces, region, cell_h, rows=8):
    """grey0: style-0 grey sheet (face 0 drawing); style_heads / style_masks: per hairstyle the grey sheet + hair mask as used for the head
    (seam-fitted, sheet layout); faces: [sheet of face f registered to style 0] for f >= 1; region: head swap region (bool sheet).
    Returns (plates [RGBA sheet per face incl. face 0], plate masks [R iris, G brows], eyeRamps [hex csv per face], hair-only bool sheets
    per style)."""
    q_target = modular_iris_quantiles()
    faces = [f.copy() for f in faces]
    for f in faces:
        for r, k in EYE_NARROW.items():
            sl = slice(r * cell_h, (r + 1) * cell_h)
            f[sl] = narrow_eyes(f[sl], k)
    # the hair masks took the brows (grey strokes): brows belong to the FACE plate, so the hair overlay / exclusion must lose them
    hair_only = []
    for h, m in zip(style_heads, style_masks):
        hm = m[..., 0] > 0
        for r in range(rows):
            sl = slice(r * cell_h, (r + 1) * cell_h)
            hm[sl] &= ~brows_in_hair(h[sl], hm[sl], iris_weight(h[sl]))
            # white shine streaks are outside the dye mask (kept white): they still belong to the hair overlay, or the face plate's skin
            # shows through them (29/11). Close thin gaps and fill small enclosed holes, never into the eyes.
            cell_hm = hm[sl]
            closed = ndimage.binary_closing(cell_hm, iterations=2) & (h[sl][..., 3] > 128)
            holes = ndimage.binary_fill_holes(closed) & ~closed
            lab, n = ndimage.label(holes)
            if n:
                sizes = ndimage.sum(holes, lab, range(1, n + 1))
                closed |= np.isin(lab, np.where(sizes < 300)[0] + 1)
            closed &= ~ndimage.binary_dilation(iris_weight(h[sl]) > 0, iterations=3)
            hm[sl] = closed | cell_hm
        hair_only.append(hm)
    # plate excludes only pixels that are hair in EVERY hairstyle (no face shows there); a pixel that is hair in one style but skin in
    # another (e.g. forehead under the spiky fringe, bare with the swept cut) must come from the face, or the other style shows its own
    # copy of face 0 there (old brow / lashes under the new face, 29/11)
    hair_any = np.ones(region.shape, bool)
    for hm in hair_only:
        hair_any &= hm
    # face 0 drawing: the approved face (style 0); where style 0 has hair, take the first hairstyle drawing that is bare there
    src0 = grey0.copy()
    covered = np.zeros(region.shape, bool)  # style-0 hair grown 3 px: its dark outline / anti-aliased rim is outside the dye mask
    for r in range(rows):
        sl = slice(r * cell_h, (r + 1) * cell_h)
        covered[sl] = ndimage.binary_dilation(hair_only[0][sl], iterations=COVER_GROW) & ~(iris_weight(grey0[sl]) > 0)
    for (h, hm) in list(zip(style_heads, hair_only))[1:]:
        take = covered & ~hm & (h[..., 3] > 128)
        src0[take] = h[take]
        covered &= ~take
    drawings = [src0] + faces
    grey0 = src0
    P = np.zeros(region.shape, bool)
    for r in range(rows):
        sl = slice(r * cell_h, (r + 1) * cell_h)
        reg = region[sl]
        changed = np.zeros(reg.shape, bool)
        eyes = np.zeros(reg.shape, bool)
        for d in drawings:
            if d is not grey0:
                diff = np.abs(d[sl][..., :3].astype(np.int32) - grey0[sl][..., :3].astype(np.int32)).sum(-1)
                changed |= (diff > DIFF_T) | ((d[sl][..., 3] > 128) != (grey0[sl][..., 3] > 128))
            eyes |= iris_weight(d[sl]) > 0
        for h in style_heads:
            eyes |= iris_weight(h[sl]) > 0
        eyes = ndimage.binary_dilation(eyes, iterations=EYE_GROW)
        # the whole visible non-hair head (face skin, ears, features), kept a few px above the neck cut: features of every face fit
        # inside, and the plate's skin is the face drawing's own (fit_face aligned it on the collar ring)
        inner = ndimage.binary_erosion(reg, iterations=4)
        p = inner & ~hair_any[sl] & (grey0[sl][..., 3] > 128)
        for d in drawings[1:]:
            p &= d[sl][..., 3] > 128
        P[sl] = p
    feather = np.zeros(P.shape, np.float32)
    for r in range(rows):
        sl = slice(r * cell_h, (r + 1) * cell_h)
        dist = ndimage.distance_transform_edt(P[sl])
        feather[sl] = np.clip(dist / float(FEATHER + 1), 0, 1)
    plates, masks, ramps = [], [], []
    for d in drawings:
        rgb = d[..., :3].astype(np.float32) / 255.0
        iw = np.zeros(P.shape, np.float32)
        brows = np.zeros(P.shape, bool)
        for r in range(rows):
            sl = slice(r * cell_h, (r + 1) * cell_h)
            iw[sl] = iris_weight(d[sl]) * P[sl]
            dh = dye.grey_hair_weight(d[sl]) > 0
            brows[sl] = (brow_mask(d[sl], iw[sl] > 0.5, P[sl]) | brows_in_hair(d[sl], dh, iris_weight(d[sl]))) & P[sl]
        full = iw >= 0.999
        y = dye.luma(rgb)
        out = d.copy()
        tones = []
        if full.sum() > 20:
            src = np.sort(y[full])
            qs = np.searchsorted(src, y[full], side="left") / max(1, len(src) - 1) * 100.0
            g = np.interp(qs, np.linspace(0, 100, 101), q_target)
            gm = np.zeros_like(y)
            gm[full] = g
            for k in KNOTS:
                sel = full & (np.abs(gm - k) < 0.04)
                if sel.sum() < 6:
                    sel = full & (np.abs(gm - k) < 0.12)
                tones.append(rgb[sel].mean(0) if sel.sum() else rgb[full].mean(0))
            gv = (g * 255 + 0.5).astype(np.uint8)
            for ch in range(3):
                out[..., ch][full] = gv
        out[..., 3] = (out[..., 3].astype(np.float32) * feather).astype(np.uint8)
        m = np.zeros_like(d)
        m[..., 0] = (iw * 255 + 0.5).astype(np.uint8)
        m[..., 1] = np.where(brows, 255, 0)
        m[..., 3] = 255
        plates.append(out)
        masks.append(m)
        ramps.append(",".join("#%02X%02X%02X" % tuple(int(round(c * 255)) for c in tones[i]) for i in (1, 2, 3, 4, 0)) if tones else None)
    return plates, masks, ramps, hair_only, P


def brows_in_hair(cell, hair, iris):
    """Brows the hair mask took (grey strokes like hair): hair-mask pixels in a box above each eye whose blob in that box does not touch the
    box top (the fringe comes in from above; brows float). Returns bool."""
    out = np.zeros(hair.shape, bool)
    lab, n = ndimage.label(iris > 0.5)
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop
        eh = y1 - y0
        by0, by1 = max(0, y0 - int(eh * 1.3) - 6), max(0, y0 - 1)
        bx0, bx1 = max(0, x0 - int(eh * 0.8)), min(hair.shape[1], x1 + int(eh * 0.8))
        box = hair[by0:by1, bx0:bx1]
        bl, bn = ndimage.label(box, np.ones((3, 3)))
        for j in range(1, bn + 1):
            comp = bl == j
            if not comp[0].any() and comp.sum() >= 6:
                out[by0:by1, bx0:bx1] |= comp
    return out


EYE_NARROW = {3: 0.88, 5: 0.88}  # near-back views (up-right, up-left): the new face's eye drawn too big (ChatGPT 8.5) -> narrower


def narrow_eyes(cell, k):
    """Squeeze the eye (iris + whites + lashes box) horizontally by k about its centre; the freed sides get the surrounding skin."""
    iw = iris_weight(cell) > 0.5
    if iw.sum() < 10:
        return cell
    lab, n = ndimage.label(ndimage.binary_dilation(iw, iterations=2))
    out = cell.copy()
    for sl in ndimage.find_objects(lab):
        if sl is None:
            continue
        eh = sl[0].stop - sl[0].start
        y0, y1 = max(0, sl[0].start - eh // 2), min(cell.shape[0], sl[0].stop + eh // 3)
        x0, x1 = max(0, sl[1].start - eh // 2), min(cell.shape[1], sl[1].stop + eh // 2)
        patch = cell[y0:y1, x0:x1]
        w = x1 - x0
        nw = max(2, int(round(w * k)))
        small = np.array(Image.fromarray(patch, "RGBA").resize((nw, y1 - y0), Image.LANCZOS))
        ring = np.concatenate([patch[:, :2].reshape(-1, 4), patch[:, -2:].reshape(-1, 4)])
        ring = ring[ring[:, 3] > 200]
        fill = np.median(ring, 0).astype(np.uint8) if len(ring) else patch[0, 0]
        box = np.zeros_like(patch)
        box[...] = fill
        box[..., 3] = patch[..., 3]
        ox = (w - nw) // 2
        box[:, ox:ox + nw] = np.where(small[..., 3:4] > 0, small, box[:, ox:ox + nw])
        out[y0:y1, x0:x1] = box
    return out
