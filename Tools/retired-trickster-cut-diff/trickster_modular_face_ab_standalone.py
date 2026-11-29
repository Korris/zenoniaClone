"""Method A of the clean-face test (29/11/2026, trickster_modular_face_ab): ChatGPT's STANDALONE face sprite (only brows + eyes + mouth on
flat #00FF00, same canvas / layout as our head ref) -> head-anchor cells. Soft green key (no skin filter: the warm eye whites and the pink
mouth inside read as skin by colour), premultiplied downscale, then each dir moved + scaled onto face 0's landmarks (eye centre, eye-to-mouth
span): ChatGPT placed the features by eye (down: mouth on the chin, eyes ~20 % too wide).
"""
import os

import numpy as np
from scipy import ndimage

import trickster_modular_core as core
from trickster_modular_face_ab import DIRS, SRC_A, TILE_H, TILE_W, UP, _to_sheet, clean_alpha, down_to_cell, tile_box


def landmarks(cell, eye_y=None):
    """(eye centre x, eye centre y, mouth centre y) of a face cell: eyes = the red / blue iris blobs, mouth = the lowest opaque piece."""
    r, g, b, a = [cell[..., i].astype(int) for i in range(4)]
    op = a > 128
    lab, n = ndimage.label(op)
    if not n:
        return None
    cents = ndimage.center_of_mass(op, lab, range(1, n + 1))
    sizes = ndimage.sum(op, lab, range(1, n + 1))
    iris = op & (((r > g + 70) & (r > b + 50)) | (b > r + 50))
    ys, xs = np.where(iris)
    if eye_y is None:
        eye_y = ys.mean() if len(ys) else None
        if eye_y is None:
            return None
    low = [c for c, sz in zip(cents, sizes) if c[0] > eye_y + 12 and sz >= 8]
    if not low:
        return None
    sel = ys < eye_y + 12
    return xs[sel].mean() if sel.any() else None, eye_y, max(low)[0]


def align_to(cell, target):
    """Move + scale a face cell so its eye centre / eye-to-mouth span match target = (eye x, eye y, mouth y) (face 0's landmarks)."""
    src = landmarks(cell)
    if src is None or target is None or src[0] is None or target[0] is None:
        return cell, 1.0
    k = float(np.clip((target[2] - target[1]) / max(1.0, src[2] - src[1]), 0.8, 1.15))
    big = core.resize(cell, k)
    out = np.zeros_like(cell)
    return core.paste(out, big, round(target[0] - src[0] * k), round(target[1] - src[1] * k)), k


def method_a(bodies, anchors, eye_boxes, cell_around, targets=None):
    """3 head-anchor cells (dirs down, down-right, right) from ChatGPT's standalone face sprite on #00FF00, or None while missing."""
    if not os.path.exists(SRC_A):
        return None
    O = _to_sheet(SRC_A)
    key = O[..., 1] - np.maximum(O[..., 0], O[..., 2])  # green excess
    alpha = 1.0 - np.clip((key - 25.0) / 90.0, 0, 1)
    O[..., 1] = np.minimum(O[..., 1], np.maximum(O[..., 0], O[..., 2]) + 10)  # despill the green rim
    # no skin filter: the eye whites (warm off-white) and the pink mouth inside read as "skin" by colour; the green key alone is clean
    cells = []
    for j, d in enumerate(DIRS):
        x, y = tile_box(j)
        t = np.dstack([O[y:y + TILE_H * UP, x:x + TILE_W * UP], alpha[y:y + TILE_H * UP, x:x + TILE_W * UP, None] * 255.0])
        t[..., 3] = clean_alpha(t[..., 3] / 255.0, 12 * UP * UP) * 255.0
        c = down_to_cell(t.astype(np.uint8), anchors[d], cell_around)
        c, k = align_to(c, targets[j] if targets else None)  # ChatGPT placed the features by eye (down: mouth on the chin, eyes too wide)
        cells.append(c)
        print("face A dir %d: scale %.2f, %d px" % (d, k, int((c[..., 3] > 128).sum())))
    return cells
