"""Shared hero head standard (30/11, user: the Warrior heads become the head of every class).

A head image holds ONLY head + hair + neck skin: everything of the drawing that is not the head (hood, collar) is dropped (head_region keeps
hair + face / ear / neck skin + their outline) and the neck skin goes NECK_EXT rows below the chin cut, so any class body covers the joint
with its own collar. The body supplies the collar in two parts:
  - body sheet: the headless body below the cut + its own collar above the cut (drawn under the head);
  - collar sheet (`collar/<anim>.png`, drawn OVER the head): the collar px around the neck + every body px on the rows the neck skin
    reaches, never where a head has hair (nape hair hangs over the collar in back views).
Warrior (the heads come from its approved drawings): the clothes above the cut are the approved drawing's own hood (the drawing minus its
head), faded into the weaponless body over FEATHER rows below the cut. Rewritten 30/11 after "đứt cổ": the old version classified the hood
by colour (dark / pink hood shades read as non-cloth -> holes in the hood, the neck skin under the chin dropped -> a gap between chin and
collar in every front / diagonal view).
Format of the shared heads: Assets/Resources/Sprites/heroes/heads/<set>/ (docs/sprite-rules.md item 10, "Đầu dùng chung").
"""
import numpy as np
from scipy import ndimage

import baked_hair_dye as dye

NECK_EXT = 18     # rows of neck skin below the chin cut (under the body's collar)
BAND_UP = 50      # the collar may rise this many rows above the cut
FEATHER = 6       # rows below the cut where the approved drawing's hood fades into the weaponless body (two drawings of one hood)
NECK_UP = 2       # the made-up neck skin starts at most this many rows above the cut (only drawn neck above it)
NEAR_X = 85      # clothes taken from the approved drawing only this close (px) to the neck (never a sword / shield tip)


def skin_mask(cell):
    """Face / ear / neck skin (warm, not the saturated orange-red of a hood: skin sat 0.2-0.47, hood 0.55+)."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    return (cell[..., 3] > 100) & (hue >= 3) & (hue <= 45) & (sat > 0.06) & (sat < 0.52) & (val > 0.45)


def head_region(full, cut, hair):
    """Bool: the head of a whole drawing above the cut = hair + the face skin blob + skin islands touching it (ears, neck under the chin
    line) + dark outline px next to them, holes filled (eyes, brows, mouth); never the hood."""
    a = full[..., 3] > 100
    rgb = full[..., :3].astype(np.float32) / 255.0
    sk = skin_mask(full)
    sk[cut + 1:] = False
    hr = hair & a
    hr[cut + 1:] = False
    lab, n = ndimage.label(sk)
    if n:
        sizes = ndimage.sum(sk, lab, range(1, n + 1))
        main = lab == (int(np.argmax(sizes)) + 1)
        near = ndimage.binary_dilation(main | hr, iterations=3)
        keep = [i + 1 for i in range(n) if sizes[i] > 12 and (near & (lab == i + 1)).any()]
        sk = np.isin(lab, keep)
    # eyes at the face edge (3/4 back views: not enclosed by skin, fill_holes misses them): blue key irises next to the skin + the eye
    # whites / lashes around them
    hue, sat, val = dye.hsv(rgb)
    eye = a & (hue >= 180) & (hue <= 270) & (sat > 0.15) & ndimage.binary_dilation(sk, iterations=6)
    near_eye = ndimage.binary_dilation(eye, iterations=4)
    eye |= a & near_eye & (((sat < 0.15) & (val > 0.75)) | (rgb.max(-1) < 0.42))
    dark = a & (rgb.max(-1) < 0.42) & ndimage.binary_dilation(sk | hr, iterations=2)
    dark[cut + 1:] = False
    head = ndimage.binary_fill_holes(ndimage.binary_closing(sk | hr | dark | eye, iterations=1)) & a
    head[cut + 1:] = False
    return head


def strip_head(cell, full_cell, cut, hair, B=None):
    """Head cell (grey, cut lower) -> head + hair + neck skin only. The neck: the drawn neck run under the chin (or 0.55 x the jaw when
    the hood hides it), each column continued straight down from its lowest drawn skin px to cut + NECK_EXT (colours blurred across the
    columns, 8 % darker, 2 px outline); that part is hidden under the body's collar overlay. B is unused (kept for the call signature)."""
    out = cell.copy()
    hreg = head_region(full_cell, cut, hair)
    out[..., 3] = np.where(hreg, out[..., 3], 0)
    sk = skin_mask(out) & hreg
    runs = []
    for y in range(max(0, cut - 22), cut + 1):
        xs = np.where(sk[y])[0]
        if xs.size >= 6:
            runs.append((y, xs.min(), xs.max()))
    if runs:
        wide = max(runs, key=lambda r: r[2] - r[1])
        jw = wide[2] - wide[1]
        low = runs[-1]
        if low[0] >= wide[0] + 4 and 0.3 * jw <= (low[2] - low[1]) <= 0.8 * jw:
            x0, x1 = low[1], low[2]
        else:
            # the hood hides the neck (side / back views): a neck 0.45 x the jaw, under the jaw's middle shifted 12 % toward the back of
            # the head (profile: the neck sits under the ear, not under the chin), so it never pokes out in front of a class's collar
            nw = max(10, int(round(jw * 0.45)))
            cx = (wide[1] + wide[2]) / 2.0
            ys, xs = np.nonzero(hair & hreg)
            sy, sx = np.nonzero(sk)
            if xs.size and sx.size and abs(sx.mean() - xs.mean()) > 6:
                cx -= np.sign(sx.mean() - xs.mean()) * 0.12 * jw
            cx = int(round(cx))
            x0, x1 = cx - nw // 2, cx + nw // 2
        xs_, tops, cols = [], [], []
        for x in range(x0, x1 + 1):
            col = np.where(out[:cut + NECK_EXT, x, 3] > 128)[0]
            col = col[col <= cut]
            top = col.max() if col.size else cut - 6
            sks = np.where(sk[:top + 1, x])[0]
            xs_.append(x)
            tops.append(top)
            cols.append(out[sks.max(), x, :3].astype(np.float32) if sks.size else np.array([np.nan] * 3, np.float32))
        cols = np.array(cols)
        ok = ~np.isnan(cols[:, 0])
        if ok.any():
            for ch in range(3):
                cols[~ok, ch] = np.interp(np.where(~ok)[0], np.where(ok)[0], cols[ok, ch])
            cols = ndimage.gaussian_filter1d(cols, 2.0, axis=0, mode="nearest")
        else:
            cols[:] = (214, 160, 132)
        cols *= 0.92
        for k, x in enumerate(xs_):
            edge = x - x0 < 2 or x1 - x < 2
            c = np.array([40, 26, 26], np.uint8) if edge else np.clip(cols[k], 0, 255).astype(np.uint8)
            # the made-up part starts NECK_UP rows over the cut at most: above it only the drawn neck shows (a side view's hanging neck
            # strip stuck out as a stub in front of Mechanic / Archer collars); the Warrior's own hood fills the rest
            for y in range(max(tops[k] + 1, cut - NECK_UP), cut + NECK_EXT):
                if out[y, x, 3] < 200:
                    out[y, x, :3] = c
                    out[y, x, 3] = 255
    out[cut + NECK_EXT:, :, 3] = 0
    return out


def body_and_collar(B, cut, hair_any, full=None, head_reg=None, cx=None, alts=(), heads_alpha=None):
    """(body cell, collar overlay cell). B = weaponless body (below the cut). full / head_reg = the whole drawing the heads come from and
    its head_region (Warrior): above the cut the body is that drawing minus its head; alts = [(full, head_reg)] of the other hairstyles:
    where hairstyle 0's hair does not exist in them, their own hood fills in (no hole behind a shorter hairstyle). Overlay = those clothes
    above the cut + every body px on the rows the neck skin reaches, minus any hair."""
    H, W = B.shape[:2]
    body = B.copy()
    body[:cut + 1, :, 3] = 0
    above = np.zeros((H, W), bool)
    near = np.ones(W, bool) if cx is None else np.abs(np.arange(W) - cx) < NEAR_X
    if full is not None:
        a = (full[..., 3] > 0) & ~head_reg & near[None, :]
        a[:max(0, cut - BAND_UP)] = False
        a[cut + 1:] = False
        lab, _ = ndimage.label(a, np.ones((3, 3)))
        ids = np.unique(lab[cut - 2:cut + 1][a[cut - 2:cut + 1]])
        above = np.isin(lab, ids[ids > 0])  # only the pieces joined to the body at the cut
        for ch in range(4):
            body[..., ch] = np.where(above, full[..., ch], body[..., ch])
        grown = ndimage.binary_dilation(above, iterations=40)
        for full2, reg2 in alts:
            a2 = (full2[..., 3] > 0) & ~reg2 & head_reg & near[None, :] & grown & ~above
            a2[:max(0, cut - BAND_UP)] = False
            a2[cut + 1:] = False
            for ch in range(4):
                body[..., ch] = np.where(a2, full2[..., ch], body[..., ch])
        if heads_alpha is not None:
            # px the drawing's head region holds but no shared head paints (hood lining enclosed by hair / jaw outline, dropped from
            # the head): the drawing itself shows through there (else a background hole at the neck, checker neck_gap)
            for fsrc, rsrc in [(full, head_reg)] + list(alts):
                g = (fsrc[..., 3] > 0) & rsrc & ~heads_alpha & near[None, :] & (body[..., 3] == 0)
                g[:max(0, cut - BAND_UP)] = False
                g[cut + 1:] = False
                for ch in range(4):
                    body[..., ch] = np.where(g, fsrc[..., ch], body[..., ch])
        lab2, _ = ndimage.label((full[..., 3] > 0) & ~head_reg, np.ones((3, 3)))
        cont = np.isin(lab2, np.unique(lab2[above]))
        for k in range(1, FEATHER + 1):
            y = cut + k
            if y >= H:
                break
            m = cont[y] & (B[y, :, 3] > 0) & (full[y, :, 3] > 0) & near
            t = 1.0 - k / float(FEATHER + 1)
            body[y, m, :3] = (full[y, m, :3] * t + B[y, m, :3] * (1 - t)).astype(np.uint8)
    else:
        # no whole drawing: B's own clothes above the cut (non-skin px joined to the body at the cut)
        a = (B[..., 3] > 0) & ~skin_mask(B) & near[None, :]
        a[:max(0, cut - BAND_UP)] = False
        a[cut + 1:] = False
        lab, _ = ndimage.label(a, np.ones((3, 3)))
        ids = np.unique(lab[cut - 2:cut + 1][a[cut - 2:cut + 1]])
        above = np.isin(lab, ids[ids > 0])
        body[..., 3] = np.where(above, B[..., 3], body[..., 3])
    col = np.zeros_like(B)
    under = np.zeros((H, W), bool)
    under[cut + 1:cut + NECK_EXT + 2] = True
    under &= body[..., 3] > 0  # every body px on the rows the neck skin reaches is drawn again over it (its own drawn neck too)
    src_above = full if full is not None else B
    hair_d = ndimage.binary_dilation(hair_any, iterations=1)
    for ch in range(4):
        col[..., ch] = np.where(under, body[..., ch], col[..., ch])
        col[..., ch] = np.where(above, src_above[..., ch], col[..., ch])
    col[..., 3] = np.where((under | above) & ~hair_d, col[..., 3], 0)
    return body, col
