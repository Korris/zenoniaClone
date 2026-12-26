"""Move each figure of a ChatGPT skill pose sheet (#00FF00, 4 cols x 3 rows) so its foot centroid and sole sit where the APPROVED
reference sheet has them (scaled to this sheet's size). ChatGPT redraws keep the layout but shift boot lines 10-30 px per cell
(Sổ lỗi 22/12/2026 BM01); Tools/cut-astral-kin-skill-poses.py roots every frame on a fixed point per cell, so a shifted figure would
float / sink. Integer translation of the raw pixels only (no resampling), vacated area filled with #00FF00.

usage: python Tools/align-skill-pose-sheet-to-reference.py <new.png> <reference.png> <out.png>"""
import sys, importlib.util, os
import numpy as np
from PIL import Image

spec = importlib.util.spec_from_file_location("cut", os.path.join(os.path.dirname(os.path.abspath(__file__)), "astral-cat-battlemage-sheet-cut.py"))
cut = importlib.util.module_from_spec(spec); spec.loader.exec_module(cut)

new_rgb = np.asarray(Image.open(sys.argv[1]).convert("RGB")).copy()
ref_rgb = np.asarray(Image.open(sys.argv[2]).convert("RGB"))
H, W = new_rgb.shape[:2]
sx, sy = W / ref_rgb.shape[1], H / ref_rgb.shape[0]
rn = cut.measure(cut.key_green_soft(new_rgb), 3, 4)
rr = cut.measure(cut.key_green_soft(ref_rgb), 3, 4)
out = new_rgb.copy()
green = np.array([0, 255, 0], np.uint8)
moves = []
for (r, c), (box, foot, sole, m) in rn.items():
    _, rfoot, rsole, _ = rr[(r, c)]
    dx, dy = int(round(rfoot * sx - foot)), int(round(rsole * sy - sole))
    moves.append(((r, c), dx, dy))
    if dx == 0 and dy == 0:
        continue
    x0, y0, x1, y1 = box
    patch = new_rgb[y0:y1, x0:x1].copy()
    mask = m[y0:y1, x0:x1]
    # take the figure's own pixels plus a 3 px ring of edge blend, leave other figures' pixels alone
    from scipy import ndimage
    mask = ndimage.binary_dilation(mask, iterations=3)
    region = out[y0:y1, x0:x1]
    region[mask] = green
    tx0, ty0 = x0 + dx, y0 + dy
    for yy, xx in zip(*np.nonzero(mask)):
        Y, X = ty0 + yy, tx0 + xx
        if 0 <= Y < H and 0 <= X < W:
            out[Y, X] = patch[yy, xx]
Image.fromarray(out).save(sys.argv[3])
for k, dx, dy in sorted(moves):
    print("row %d col %d  dx %+d  dy %+d" % (k[0], k[1], dx, dy))
