"""Head size of the v6 Warrior per Dir8 dir (01/12/2026; user: is the head bigger in one dir than another?).
Per head (layered head cell, or the head part of a whole idle cell):
  eye_h   iris height (blue blob, tallest one), px
  eye_chin  iris centre row -> chin (lowest face-skin row), px
  face_w  face-skin width at the iris centre row, px
  head_w / head_h  bounding box of the opaque head (hair spikes included), px  (back views: the only measures)
"""
import numpy as np
from scipy import ndimage

import warrior_v6_layered_cells as C


def iris(cell):
    rgb = cell[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return (cell[..., 3] > 128) & (b > 0.45) & (b > r + 0.2) & (b > g + 0.05) & ((mx - mn) > 0.3)


def measure(cell, head_rows=None):
    a = cell[..., 3] > 128
    if head_rows is not None:
        a = a.copy()
        a[head_rows:] = False
    ys = np.nonzero(a.any(1))[0]
    xs = np.nonzero(a.any(0))[0]
    out = {"head_w": int(xs.max() - xs.min() + 1), "head_h": int(ys.max() - ys.min() + 1)}
    ir = iris(cell) & a
    lab, n = ndimage.label(ir)
    sizes = ndimage.sum(ir, lab, range(1, n + 1)) if n else []
    blobs = [i + 1 for i in range(n) if sizes[i] >= 30]
    if not blobs:
        return out
    hs = [np.ptp(np.nonzero((lab == i).any(1))[0]) + 1 for i in blobs]
    out["eye_h"] = int(max(hs))
    ey = int(np.mean([ndimage.center_of_mass(lab == i)[0] for i in blobs]))
    sk = C.skin(cell) & a
    sl, sn = ndimage.label(sk)
    if sn:
        big = np.argmax(ndimage.sum(sk, sl, range(1, sn + 1))) + 1
        face = sl == big
        out["eye_chin"] = int(np.nonzero(face.any(1))[0].max() - ey)
        row = np.nonzero(ndimage.binary_fill_holes(face)[ey])[0]
        if row.size:
            out["face_w"] = int(row.max() - row.min() + 1)
    return out
