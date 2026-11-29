"""Face layer of the Warrior Trickster modular idle (Tools/build-warrior-trickster-modular-skin.py), user 28/11: "chọn khuôn mặt, mỗi kiểu
mặt gồm lông mày, mắt, miệng" -> the bald body keeps a BLANK face (skin, jaw line, ears, nose dot, blush) and every face style is its own layer
(brows + eyes + mouth), on the same head anchor as the hair (FaceAnchor fixed relative to HeadAnchor), only for the dirs that show the face.

  split_face(cell): the fitted bald body (ChatGPT painted it with a face) -> (blank body, face layer, n px). Brows / eyes / mouth are found
      by colour in a box around the blue eyes (not peach skin, or skin darker than the face: the mouth line), then the hole is filled
      with the blurred surrounding skin (normalised convolution). Kept in the body:
      skin, ears, head outline (the box is inset from the head's edge), the nose dot (no dark pixel that small survives the mask opening).
  face style 0 = what was erased (the approved face), face style 1 = ChatGPT's second face drawn on the blank heads (trickster_modular_hair
      matching, here by the blank head itself).
"""
import numpy as np
from PIL import Image
from scipy import ndimage

import trickster_modular_core as core

FACE_DIRS = (0, 1, 2, 6, 7)  # Dir8 rows that show the face (3/4 back and back: none)


def skinish(rgba):
    """Peach skin, its shading and the pink blush (kept in the body)."""
    r, g, b, a = [rgba[..., i].astype(float) for i in range(4)]
    lum = (r + g + b) / 3.0
    return (a > 128) & (r > 190) & (g > 0.58 * r) & (b > 0.48 * r) & (b < 0.92 * r) & (lum > 150)


def eye_box(cell):
    """(eye_y, eye x min, eye x max) of the blue eyes of a painted bald body, or None when no eye is visible."""
    r, g, b, a = [cell[..., i].astype(int) for i in range(4)]
    blue = (b > r + 50) & (b > g + 15) & (a > 200)
    ys0 = np.where((a > 128).any(1))[0]
    top, bottom = ys0.min(), ys0.max()
    blue[top + int((bottom - top) * 0.32):] = False
    lab, n = ndimage.label(blue)
    if n == 0:
        return None
    sizes = ndimage.sum(blue, lab, range(1, n + 1))
    keep = [i + 1 for i in range(n) if sizes[i] >= 0.25 * sizes.max() and sizes[i] >= 25]
    ey, ex = np.where(np.isin(lab, keep))
    return ey.mean(), ex.min(), ex.max()


EDGE_OTHER = 0.22  # a feature blob whose 2 px ring is >= this share opaque NON-skin (collar, ear) is an outline, not a feature


def feature_mask(cell, eb=None, pad=None, outlines=False):
    """Brows + eyes + mouth of a head in a body cell (bool), or None when no eye is visible. eb = eye_box (default: this cell's blue eyes);
    pad = rows above / below the eye line and columns beyond the eyes searched. The nose dot (a speck under the eyes, between them) stays
    on the body (ChatGPT 28/11: "Mui giu tren than troc").
    outlines=False (29/11): a feature must sit INSIDE the face skin. Blobs bordering the collar / ear (chin + jaw line under the mouth,
    cheek-ear outline) are dropped: erasing them cut the chin and painted a skin block with the box's straight edge over the collar
    (hidden under face 1's collar junk, seen with the clean faces 2 / 3). outlines=True = the old behaviour (face 1's ChatGPT head)."""
    eb = eb if eb is not None else eye_box(cell)
    if pad is None:  # 29/11: 39 rows up for the body (a 3 px brow tip sat at -37); the old 36 for outlines=True
        pad = (36 if outlines else 39, 33, 14)
    if eb is None:
        return None
    eye_y, x0, x1 = eb
    r, g, b, a = [cell[..., i].astype(int) for i in range(4)]
    box = np.zeros(a.shape, bool)
    box[int(eye_y - pad[0]):int(eye_y + pad[1]), max(0, int(x0) - pad[2]):int(x1) + pad[2] + 1] = True  # brows .. mouth, not ears / chin
    inner = ndimage.binary_erosion(a > 128, iterations=3)  # never the head outline
    sk = skinish(cell)
    lum = (r + g + b) / 3.0
    ref = np.median(lum[box & inner & sk])
    feat = box & inner & (~sk | (lum < 0.80 * ref))  # also the pink mouth line (skin-coloured but darker; the blush is only ~12 % darker)
    lab, n = ndimage.label(feat)  # no opening: it erased the 1 px mouth line
    keep = []
    for i in range(n):
        m = lab == i + 1
        ys, xs = np.where(m)
        nose = len(ys) < 14 and eye_y + 4 < ys.mean() < eye_y + 22 and x0 + 4 < xs.mean() < x1 - 4
        if nose or len(ys) < (6 if outlines else 2):  # 29/11: 2..5 px lash / brow specks go too (they stayed as dark dots on the blank skin)
            continue
        if not outlines:
            ring = ndimage.binary_dilation(m, iterations=2) & ~feat
            if (ring & (a > 128) & ~sk).sum() >= EDGE_OTHER * max(1, ring.sum()):
                continue
        keep.append(i + 1)
    out = np.isin(lab, keep)
    return out


def fill_pinholes(cell, max_px=40):
    """Cell with the see-through pinholes INSIDE the figure made opaque (RGB kept). The magenta key of the bald master made small spots of
    purple / lilac (collar, eye shine, lash tips) 15-95 % transparent; in game they showed the ground through as dark specks on the face
    (29/11). Only small low-alpha blobs not touching the outside transparency (5 px off it) are filled, never gaps between limbs."""
    a = cell[..., 3]
    lab, _ = ndimage.label(a < 16)
    border = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    outside = ndimage.binary_dilation(np.isin(lab, border[border > 0]), iterations=5)  # soft silhouette edges stay soft
    cand = (a < 250) & ~outside
    ys = np.where((a > 128).any(1))[0]
    cand[ys.min() + int(0.40 * (ys.max() - ys.min())):] = False  # head + collar only (the face work); outfit pinholes not touched here
    lab, n = ndimage.label(cand)
    if not n:
        return cell.copy()
    sizes = ndimage.sum(cand, lab, range(1, n + 1))
    small = np.isin(lab, [i + 1 for i in range(n) if sizes[i] <= max_px])
    out = cell.copy()
    out[..., 3] = np.where(small, 255, a)
    return out


def split_face(cell, outlines=False):
    """(blank body cell, face layer cell, feature px). outlines=True = the pre-29/11 erase (chin / jaw line erased too): only used as the
    template face 1 was matched on, so the approved face 1 stays pixel-identical."""
    feat = feature_mask(cell, outlines=outlines)
    if feat is None:
        return cell.copy(), np.zeros_like(cell), 0
    a = cell[..., 3] > 128
    # the anti-aliased rim of each feature goes with it (ChatGPT: no traces left), but never the head silhouette (3 px in from the edge)
    # nor the chin / jaw / ear outlines next to a feature (opaque non-skin pixels that are not part of a feature blob's own rim)
    keep_line = (a & ~skinish(cell)) & ~ndimage.binary_dilation(feat, iterations=1)
    lab, n = ndimage.label(keep_line)
    sizes = ndimage.sum(keep_line, lab, range(1, n + 1)) if n else []
    big = np.isin(lab, [i + 1 for i in range(n) if sizes[i] >= 40])  # outline runs / collar, not a feature's few rim px
    soft = ndimage.binary_dilation(feat, iterations=3) & a & (np.ones_like(big) if outlines else ~big)
    # skin fill by normalised convolution of the surrounding SKIN only (inpainting pulled the dark lash / outline colours into smudges)
    src = skinish(cell) & ~ndimage.binary_dilation(soft, iterations=1)
    rgbf = cell[..., :3].astype(float)
    w = ndimage.gaussian_filter(src.astype(float), 9)
    fill = np.dstack([ndimage.gaussian_filter(rgbf[..., i] * src, 9) for i in range(3)]) / np.maximum(w, 1e-4)[..., None]
    blank = cell.copy()
    blank[..., :3] = np.where(soft[..., None], np.clip(fill, 0, 255).astype(np.uint8), cell[..., :3])
    face = cell.copy()
    face[..., 3] = np.where(soft, cell[..., 3], 0)
    return blank, face, int(feat.sum())


def second_face(blanks, anchors, src_path, cell_around, eye_boxes):
    """Face style 1 (8 Dir8 cells; back dirs empty) from ChatGPT's faces drawn on the blank heads we sent,
    or None while the image is missing: each head located by template matching against the blank head (skull, ears, hoodie), then the face =
    feature_mask of the placed head (its own eyes / brows / mouth)."""
    import os
    if not os.path.exists(src_path):
        return None
    import cv2
    from trickster_modular_hair import on_magenta
    figs = core.skins.figures(src_path, "magenta", 3)
    cells = []
    k_front = None
    for j, d in enumerate((0, 1, 2)):
        body = blanks[d]
        cx, cy = anchors[d]
        x0, y0, cw, ch = int(cx - 90), int(cy - 90), 180, 175
        tpl = body[y0:y0 + ch, x0:x0 + cw]
        mask = (tpl[..., 3] > 128).astype(np.uint8)
        T = on_magenta(tpl)
        best = None
        k0 = 170.0 / figs[j].shape[1]  # we sent 170 px wide head tiles (ref/blank-face-heads-3dir.png); ChatGPT keeps the tile roughly
        for k in (k0 * np.arange(0.85, 1.151, 0.01) if k_front is None else k_front * np.arange(0.94, 1.061, 0.01)):
            f = core.resize(figs[j], k)
            F = on_magenta(np.pad(f, ((40, 40), (40, 40), (0, 0))))
            if F.shape[0] < ch or F.shape[1] < cw:
                continue
            res = cv2.matchTemplate(F, T, cv2.TM_CCORR_NORMED, mask=mask)
            _, mv, _, ml = cv2.minMaxLoc(res)
            if best is None or mv > best[0]:
                best = (mv, k, ml)
        _, k, (mx, my) = best
        if k_front is None:
            k_front = k
        f = core.resize(figs[j], k)
        full = core.paste(np.zeros_like(body), f, x0 - (mx - 40), y0 - (my - 40))
        feat = feature_mask(full, eye_boxes[d], pad=(40, 40, 8), outlines=True)  # face 1 has red eyes: search where face 0's eyes are
        soft = ndimage.binary_dilation(feat, iterations=2) & (full[..., 3] > 128) if feat is not None else np.zeros(full.shape[:2], bool)
        cells.append(cell_around(full, soft, anchors[d]))
        print("face 1 dir %d: scale %.2f, match %.3f, %d px" % (d, k, best[0], int(soft.sum())))
    return mirror_left(cells, anchors, eye_boxes)


def mirror_left(cells, anchors, eye_boxes):
    """8 Dir8 face cells from the 3 painted ones (down, down-right, right); back dirs empty. The left dirs are the right cells mirrored about
    the anchor, then shifted so the eyes sit where face 0's eyes are on that dir's own body (the painted left heads are not exact mirrors:
    a plain mirror put down-left's far eye on the hair, 28/11)."""
    empty = np.zeros_like(cells[0])

    def rel(d):
        ey, x0, x1 = eye_boxes[d]
        return (x0 + x1) / 2.0 - anchors[d][0], ey - anchors[d][1]
    out = list(cells) + [empty, empty, empty]
    from trickster_modular_hair import HAX
    for d, src in ((6, 2), (7, 1)):
        m = cells[src][:, ::-1].copy()
        if 2 * HAX != m.shape[1]:
            m = np.roll(m, 2 * HAX - m.shape[1], axis=1)  # mirror about the anchor column, not the cell centre
        sx, sy = rel(src)
        tx, ty = rel(d)
        m = np.roll(np.roll(m, int(round(ty - sy)), axis=0), int(round(tx - (-sx))), axis=1)
        out.append(m)
    return out
