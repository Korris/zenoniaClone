"""Asteria Paper Doll V3 (29/11/2026): alignment of isolated ChatGPT hair / face assets onto the LOCKED master heads.

ChatGPT never places isolated art exactly where it was asked, so every figure gets a similarity transform (scale s, offset dx, dy) from its
canvas into the master head's anchor frame (px relative to body.json's head anchor = the skull centre; the game puts the layer cell there).
Auto-initialised by fitting the visible edge of the flat #00FF00 head placeholder ChatGPT keeps in its drawing (its pixels that touch the
magenta background are, by construction, the master head's outline) to the master silhouette outline (chamfer distance + a penalty for
placeholder pixels outside the master head). A per-asset / per-dir manual correction (mdx, mdy, ms) is stored in
Assets/ArtLibrary/classes/warrior/trickster-modular/src/paperdoll/alignment.json and kept across runs (tune it while LOOKING at composites).
"""
import json
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import trickster_paperdoll_refs as refs

ALIGN_JSON = os.path.join(refs.PD, "alignment.json")
MIRROR_OF = {5: 3, 6: 2, 7: 1}  # left dirs use the right dir's art flipped, fitted to the left master head
# kinds whose placeholder shows head + shoulders: register on the head only, rows above this anchor-relative y (master chin ~ +56)
HEAD_ONLY = {"long": 60, "left-long": 60}


def load_alignment(path=None):
    """Manual + auto alignment per asset; `path` = another alignment json (gender hair: Assets/ArtLibrary/hair/alignment.json)."""
    path = path or ALIGN_JSON
    if os.path.exists(path):
        with open(path, encoding="utf-8") as fh:
            return json.load(fh)
    return {}


def save_alignment(al, path=None):
    with open(path or ALIGN_JSON, "w", encoding="utf-8") as fh:
        json.dump(al, fh, indent=1, sort_keys=True)


def figures(fg, kind):
    """Assign foreground (art + placeholder) pixels to the ref slots: label map of slot index per pixel (-1 = none). Big blobs go to the
    nearest slot centre; ChatGPT keeps the slot layout roughly (it is asked to)."""
    centres = np.array(refs.slots(kind))
    lab, n = ndimage.label(ndimage.binary_dilation(fg, iterations=6))
    out = -np.ones(fg.shape, int)
    for i in range(1, n + 1):
        reg = lab == i
        if reg.sum() < 400:
            continue
        ys, xs = np.where(reg)
        c = np.array([xs.mean(), ys.mean()])
        j = int(np.argmin(((centres - c) ** 2).sum(1)))
        out[reg & fg] = j
    return out


def master_silhouette(cell, anchor, kind):
    """Bool silhouette of the master head in anchor-relative crop coords (CROP[kind]) + the crop origin; the bottom cut row is excluded
    from the outline later."""
    crop = refs.head_crop(cell, anchor, kind)
    return crop[..., 3] > 128


def fit(green, magenta_bg, sil, kind, slot_c, k, mirror=False, covered=None):
    """Best (s, dx, dy, cost) mapping canvas px -> crop px: crop = (P - slot_c) / k * s + crop_centre + (dx, dy).
    `covered` (gender hair "long" HairFront, 29/11): canvas bool map of art | placeholder of this figure; the master HEAD must land inside it
    (a wig hides the head outline, so the outline alone cannot place the head: ChatGPT moved the M06 heads ~33 px under the hair)."""
    x0, y0, x1, y1 = refs.CROP[kind]
    cw, ch = x1 - x0, y1 - y0
    edge = green & ndimage.binary_dilation(magenta_bg, iterations=1)
    ys, xs = np.where(edge)
    if len(ys):  # the straight bottom cut of the placeholder is not head outline
        keep = ys < ys.max() - 3
        ys, xs = ys[keep], xs[keep]
    head_rows = HEAD_ONLY.get(kind)
    if head_rows is not None and len(ys):
        # head + shoulders sheets (gender hair "long", 29/11): ChatGPT redraws the shoulder blob freely, so only the HEAD outline registers:
        # placeholder edge above the master chin (nominal slot mapping) against the master outline above the same row
        nominal_v = (ys - slot_c[1]) / k + ch / 2.0
        keep = nominal_v < head_rows - y0
        if keep.sum() >= 60:
            ys, xs = ys[keep], xs[keep]
        else:  # HairFront: the hair hides the head outline (the face green borders hair, not magenta): whole silhouette + median check
            head_rows = None
    if mirror:
        xs = 2 * slot_c[0] - xs
    gy, gx = np.where(green)
    if mirror:
        gx = 2 * slot_c[0] - gx
    sel = np.random.default_rng(0).choice(len(gx), min(4000, len(gx)), replace=False) if len(gx) else []
    gx, gy = gx[sel], gy[sel]
    outline = sil & ~ndimage.binary_erosion(sil)
    outline[ch - 3:] = False  # bottom cut of the crop is not a real outline
    if head_rows is not None:
        outline[max(0, int(head_rows - y0) + 10):] = False  # (+10: a slightly lower drawn chin still finds its outline)
        gsel = ((gy - slot_c[1]) / k + ch / 2.0) < head_rows - y0
        gx, gy = gx[gsel], gy[gsel]
    dt = ndimage.distance_transform_edt(~outline)
    hu = hv = None
    if covered is not None:  # master head pixels (above the chin row), sampled
        hrow = int(HEAD_ONLY.get(kind, 60) - y0)
        hv, hu = np.where(sil[:hrow])
        pick = np.random.default_rng(1).choice(len(hu), min(3000, len(hu)), replace=False) if len(hu) else []
        hu, hv = hu[pick], hv[pick]
    CH, CW = (covered.shape if covered is not None else (0, 0))

    def uncovered(s, dx, dy):
        if hu is None or not len(hu):
            return 0.0
        px = (hu - cw / 2.0 - dx) / s * k
        if mirror:
            px = -px
        px = px + slot_c[0]
        py = (hv - ch / 2.0 - dy) / s * k + slot_c[1]
        inb = (px >= 0) & (px < CW) & (py >= 0) & (py < CH)
        hit = np.zeros(len(px), bool)
        hit[inb] = covered[py[inb].astype(int), px[inb].astype(int)]
        return 1.0 - hit.mean()

    def cost(s, dx, dy, s_ref, dx_ref, dy_ref):
        u = (xs - slot_c[0]) / k * s + cw / 2.0 + dx
        v = (ys - slot_c[1]) / k * s + ch / 2.0 + dy
        ok = (u >= 0) & (u < cw - 1) & (v >= 0) & (v < ch - 4)
        if len(ok) == 0:
            ok = np.zeros(1, bool)
        if ok.sum() < 30:
            if covered is None:
                return 1e9
            d = np.array([12.0])  # wig + placeholder hide the outline (bob, long hair): coverage + inside terms place the head
        else:
            d = dt[v[ok].astype(int), u[ok].astype(int)]
            d = np.minimum(d, 12.0)
        gu = (gx - slot_c[0]) / k * s + cw / 2.0 + dx
        gv = (gy - slot_c[1]) / k * s + ch / 2.0 + dy
        inb = (gu >= 0) & (gu < cw) & (gv >= 0) & (gv < ch)
        outside = 1.0 - (sil[gv[inb].astype(int), gu[inb].astype(int)].mean() if inb.any() else 0.0)
        # prior towards the starting guess: the sent layout (ChatGPT often keeps it) or the placeholder's own bounding box
        return float(d.mean() + 25.0 * outside + 20.0 * (1.0 - ok.mean()) + 25.0 * abs(s - s_ref) + 0.08 * (abs(dx - dx_ref) + abs(dy - dy_ref))
                     + 60.0 * uncovered(s, dx, dy))

    span = 30 if covered is None else 54

    def search(s_ref, dx_ref, dy_ref):
        best = None
        for s in np.arange(s_ref - 0.15, s_ref + 0.151, 0.03):
            for dx in np.arange(dx_ref - span, dx_ref + span + 1, 3):
                for dy in np.arange(dy_ref - span, dy_ref + span + 1, 3):
                    c = cost(s, dx, dy, s_ref, dx_ref, dy_ref)
                    if best is None or c < best[3]:
                        best = (s, dx, dy, c)
        s0, dx0, dy0, _ = best
        for s in np.arange(s0 - 0.03, s0 + 0.031, 0.006):
            for dx in np.arange(dx0 - 3, dx0 + 3.1, 0.5):
                for dy in np.arange(dy0 - 3, dy0 + 3.1, 0.5):
                    c = cost(s, dx, dy, s_ref, dx_ref, dy_ref)
                    if c < best[3]:
                        best = (float(s), float(dx), float(dy), c)
        return best

    starts = [(1.0, 0.0, 0.0)]
    if kind in HEAD_ONLY and covered is not None:
        # head-only placeholder cut flat at the chin (geometry-long-head.png): ChatGPT rescales / recentres the head under a long wig (29/11
        # M06 v2: ~1.3x, 120 px lower), far outside the +-30 px search. Its flat bottom edge is the chin row: width -> scale, position -> offset.
        gys, gxs = np.where(green)
        if len(gys) > 200:
            yb = gys.max()
            band = gys >= yb - 2
            xa, xb = gxs[band].min(), gxs[band].max()
            if mirror:
                xa, xb = 2 * slot_c[0] - xb, 2 * slot_c[0] - xa
            row = int(round(56 - y0 - 1))
            us = np.where(sil[row])[0]
            if len(us) > 10 and xb - xa > 10:
                sc = (us.max() - us.min()) / ((xb - xa) / k)
                if 0.4 < sc < 1.6:
                    dxc = us.min() - ((xa - slot_c[0]) / k * sc + cw / 2.0)
                    dyc = row - ((yb - slot_c[1]) / k * sc + ch / 2.0)
                    starts = [(float(sc), float(dxc), float(dyc))]
    if len(xs) > 30:  # the placeholder outline seen whole (faces): its box against the master outline's box
        oy, ox = np.where(outline)
        sb = (ox.max() - ox.min()) / max(1.0, (xs.max() - xs.min()) / k)
        dxb = ox.min() - ((xs.min() - slot_c[0]) / k * sb + cw / 2.0)
        dyb = oy.min() - ((ys.min() - slot_c[1]) / k * sb + ch / 2.0)
        if 0.6 < sb < 1.5:
            starts.append((float(sb), float(dxb), float(dyb)))
    return min((search(*st) for st in starts), key=lambda r: r[3])


def place(rgba_canvas, owner, slot, kind, slot_c, k, s, dx, dy, mirror, cell_w, cell_h, cell_ax, cell_ay, ex=1.0, ey=1.0):
    """The figure's art (alpha already keyed) resampled into a layer cell (cell_w x cell_h, anchor at cell_ax, cell_ay). ex / ey (29/11,
    alignment.json "ex" / "ey"): extra width / height factor about the piece's own centre (ChatGPT review: mouth 20 % narrower, eyes 6 % shorter)."""
    x0, y0, x1, y1 = refs.CROP[kind]
    cw, ch = x1 - x0, y1 - y0
    art = rgba_canvas.copy()
    art[owner != slot] = 0
    if mirror:
        art = art[:, ::-1]
        slot_c = (art.shape[1] - 1 - slot_c[0], slot_c[1])
    ys, xs = np.where(art[..., 3] > 0)
    if not len(ys):
        return np.zeros((cell_h, cell_w, 4), np.uint8)
    bx0, bx1, by0, by1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    piece = art[by0:by1, bx0:bx1].astype(float)
    f = s / k
    # premultiplied resample (no dark / key fringe from transparent neighbours)
    a = piece[..., 3:4] / 255.0
    pm = np.concatenate([piece[..., :3] * a, a * 255.0], axis=2)
    W0, H0 = piece.shape[1] * f, piece.shape[0] * f
    W = max(1, int(round(W0 * ex)))
    H = max(1, int(round(H0 * ey)))
    chans = [np.array(Image.fromarray(pm[..., i].astype(np.float32), "F").resize((W, H), Image.LANCZOS)) for i in range(4)]
    al = np.clip(chans[3], 0, 255)
    rgb = np.stack([np.where(al > 0.5, chans[i] / np.maximum(al / 255.0, 1e-3), 0) for i in range(3)], -1)
    small = np.dstack([np.clip(rgb, 0, 255), al]).astype(np.uint8)
    # top-left of the piece in anchor-relative coords
    rx = (bx0 - slot_c[0]) / k * s + cw / 2.0 + dx + x0
    ry = (by0 - slot_c[1]) / k * s + ch / 2.0 + dy + y0
    out = Image.new("RGBA", (cell_w, cell_h), (0, 0, 0, 0))
    if ex != 1.0 or ey != 1.0:  # ex / ey keep the piece centre (untouched pieces place exactly as before)
        rx += (W0 * ex - W0) / -2.0
        ry += (H0 * ey - H0) / -2.0
    out.alpha_composite(Image.fromarray(small, "RGBA"), (int(round(rx + cell_ax)), int(round(ry + cell_ay))))
    return np.array(out)
