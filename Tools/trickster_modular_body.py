"""Bald body + default hair of the Warrior Trickster modular idle (Tools/build-warrior-trickster-modular-skin.py).

Bald Body Master (ChatGPT, chat Tay "Thiet ke nhan vat Trickster", 28/11): down = one big image, the other 7 dirs = two strips
(left 4: 3/4 front, side, 3/4 back facing LEFT + back; right 3: 3/4 front, side, 3/4 back facing RIGHT). Each figure is fitted into the cell
of the approved one-piece Trickster idle of the same Dir8 row (Tools/build-warrior-trickster-test-skins.py), so the default hair cut out of
that approved art sits exactly where it was painted:
  down: scale by the eye distance, eyes on the approved eyes; legs below the waist squeezed so the soles land on the approved soles
        (ChatGPT review 28/11: "rut ngan than duoi de de giay trung ban goc").
  other dirs: scaled so skull top -> soles is as tall as the fitted down body (one head size for every dir), soles on the approved soles,
        x where the body overlaps the approved figure best (hair, sword, shield left out).
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import trickster_modular_core as core

SRC = os.path.join(core.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-modular/src")
DOWN_SRC = "trickster-bald-down-chatgpt-1.png"
LEFT4_SRC = "trickster-bald-left4-chatgpt-1.png"    # 3/4 front L, side L, 3/4 back L, back
RIGHT3_SRC = "trickster-bald-right3-chatgpt-1.png"  # 3/4 front R, side R, 3/4 back R
WAIST = 0.56  # fraction of the figure (skull top -> soles) where the leg squeeze of the down body starts


def sources():
    """Bald figures per Dir8 row (RGBA, cropped), None where not drawn yet."""
    figs = [None] * 8
    figs[0] = core.skins.figures(os.path.join(SRC, DOWN_SRC), "magenta", 1)[0]
    p = os.path.join(SRC, LEFT4_SRC)
    if os.path.exists(p):
        f = core.skins.figures(p, "magenta", 4)
        figs[7], figs[6], figs[5], figs[4] = f[0], f[1], f[2], f[3]
    p = os.path.join(SRC, RIGHT3_SRC)
    if os.path.exists(p):
        f = core.skins.figures(p, "magenta", 3)
        figs[1], figs[2], figs[3] = f[0], f[1], f[2]
    return figs


def squeeze_legs(fig, target_h, waist_frac=WAIST):
    """Rows below waist_frac of the figure resized so the whole figure is target_h tall (head and torso untouched)."""
    h = fig.shape[0]
    wy = int(h * waist_frac)
    top, low = fig[:wy], fig[wy:]
    new_low = target_h - wy
    if new_low <= 0 or new_low == low.shape[0]:
        return fig
    low = np.array(Image.fromarray(low, "RGBA").resize((low.shape[1], new_low), Image.LANCZOS))
    return np.concatenate([top, low], axis=0)


def body_only(ref):
    """Alpha of the approved figure without hair (the fit target for the bald dirs)."""
    a = ref[..., 3] > 128
    return a & ~core.blond_mask(ref)


def skin_of(rgba):
    """Skin pixels (peach: red high, green and blue a bit lower, not the blond hair)."""
    r, g, b, a = [rgba[..., i].astype(float) for i in range(4)]
    return (a > 128) & (r > 200) & (g > 0.72 * r) & (g < 0.95 * r) & (b > 0.62 * r) & (b < 0.9 * r)


def place_score(fig, ref, ref_body, x, y, head_rows):
    """How well fig at (x, y) matches the approved cell: IoU with the approved body (hair left out) plus the head term: bald skin on the
    approved face / ear / neck skin, minus bald head pixels that would show outside the approved head (hair + skin) and peek out under the hair."""
    H, W = ref_body.shape
    h, w = fig.shape[:2]
    xs0, xs1, ys0, ys1 = max(0, x), min(W, x + w), max(0, y), min(H, y + h)
    if xs1 <= xs0 or ys1 <= ys0:
        return -9.0
    cell = np.zeros((H, W, 4), np.uint8)
    cell[ys0:ys1, xs0:xs1] = fig[ys0 - y:ys1 - y, xs0 - x:xs1 - x]
    fa = cell[..., 3] > 128
    iou = (fa & ref_body).sum() / float((fa | ref_body).sum())
    head = np.zeros_like(fa)
    head[y:y + head_rows] = True
    fh = fa & head
    ref_a = ref[..., 3] > 128
    hit = (skin_of(cell) & head & skin_of(ref)).sum() / float(max(1, (skin_of(ref) & head).sum()))
    peek = (fh & ~ref_a).sum() / float(max(1, fh.sum()))
    return iou + 0.6 * hit - 1.5 * peek


def best_place(fig, ref, sole):
    """(scaled fig, x, y, score): scale +-4 %, x anywhere sensible, soles within +-4 px of the approved soles."""
    ref_body = body_only(ref)
    best = None
    for kk in (0.96, 0.98, 1.0, 1.02, 1.04):
        f = core.resize(fig, kk) if kk != 1.0 else fig
        hr = int(f.shape[0] * 0.33)
        for dy in range(-4, 5, 2):
            y = sole - f.shape[0] + dy
            for x in range(40, ref.shape[1] - f.shape[1] - 10, 3):
                sc = place_score(f, ref, ref_body, x, y, hr)
                if best is None or sc > best[3]:
                    best = (f, x, y, sc)
    f, x0, y0, _ = best
    for x in range(x0 - 2, x0 + 3):  # refine x to 1 px
        sc = place_score(f, ref, ref_body, x, y0, int(f.shape[0] * 0.33))
        if sc > best[3]:
            best = (f, x, y0, sc)
    return best


def fit_all():
    """Fitted bald body cells (RGBA, approved cell size) per Dir8 row (None = not drawn), the approved cells, and a log list."""
    refs, b = core.ref_cells()
    figs = sources()
    cw, ch = b["cellW"], b["cellH"]
    out, log = [None] * 8, []
    # down: eyes on the approved eyes
    ref0, f0 = refs[0], figs[0]
    re, fe = core.eyes(ref0), core.eyes(f0)
    k = (re[1][1] - re[0][1]) / (fe[1][1] - fe[0][1])
    f = core.resize(f0, k)
    fe = core.eyes(f)
    ex, ey = (fe[0][1] + fe[1][1]) / 2.0, (fe[0][0] + fe[1][0]) / 2.0
    rx, ry = (re[0][1] + re[1][1]) / 2.0, (re[0][0] + re[1][0]) / 2.0
    sole = core.bbox(ref0[..., 3])[1]
    top = int(round(ry - ey))
    f = squeeze_legs(f, sole - top)
    cell = np.zeros((ch, cw, 4), np.uint8)
    out[0] = core.paste(cell, f, int(round(rx - ex)), top)
    body_h = sole - top
    log.append("down: x%.4f by eyes, legs squeezed to %d px (skull top %d, soles %d)" % (k, body_h, top, sole))
    for i in range(1, 8):
        if figs[i] is None:
            continue
        f = core.resize(figs[i], body_h / float(figs[i].shape[0]))
        r_sole = core.bbox(refs[i][..., 3])[1]
        f, x, y, sc = best_place(f, refs[i], r_sole)
        out[i] = core.paste(np.zeros((ch, cw, 4), np.uint8), f, x, y)
        log.append("%s: %d px tall (down %d), top-left %d,%d, fit score %.2f" % (core.DIR8[i], f.shape[0], body_h, x, y, sc))
    return out, refs, b, log


def fill_body_pinholes(cell, top_frac=0.40, edge_px=3, gap_px=20):
    """29/11 (user: sand-coloured scratches on the trousers / shoes / lower jacket): the magenta key of the bald master left the purple
    trousers' crease lines, the arm-body outlines and the shoe soles 15-95 % transparent, long thin runs (fill_pinholes only took
    <= 40 px spots in the top 40 %). Below `top_frac` of the figure (the head / collar stay as fill_pinholes made them, so the faces
    matted on the bodies keep every pixel): every pixel with alpha < 250 made opaque (RGB kept) unless it is within `edge_px` of the
    outside transparency (soft silhouette) or of a real enclosed gap (alpha < 16, > `gap_px` px: arm-body / between-legs gaps)."""
    a = cell[..., 3]
    clear = a < 16
    lab, n = ndimage.label(clear)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    outside = np.isin(lab, border[border > 0])
    sizes = ndimage.sum(clear, lab, range(1, n + 1)) if n else np.zeros(0)
    gaps = np.isin(lab, [i + 1 for i in range(n) if sizes[i] > gap_px]) & ~outside
    keep_soft = ndimage.binary_dilation(outside | gaps, iterations=edge_px)
    cand = (a < 250) & ~keep_soft
    ys = np.where((a > 128).any(1))[0]
    cand[:ys.min() + int(top_frac * (ys.max() - ys.min()))] = False
    out = cell.copy()
    out[..., 3] = np.where(cand, 255, a)
    return out
