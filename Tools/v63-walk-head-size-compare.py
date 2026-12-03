"""Approved idle (no weapon) beside the walk frames of a ChatGPT picture scaled to the same chin->sole; red = idle hair top, purple = chin: usage PIC ROWS ROW DIR OUT.png [class]. 03/12/2026."""
# idle (no weapon) vs walk frames scaled to the same chin->sole, lines at idle hair top / chin / sole
import os, sys
sys.path.insert(0, "D:/zenoniaClone/Tools")
import numpy as np
from PIL import Image, ImageDraw
import female_v62_motion as M
import female_baked_write as FW
import warrior_v6_layered_cells as C
pic, rows, row, d, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
cls = sys.argv[6] if len(sys.argv) > 6 else "wizard"
FW.place = lambda *a, **k: None
idle = FW.compose(cls, d, 0)
ys = np.nonzero((idle[..., 3] > 128).any(1))[0]; xs = np.nonzero((idle[..., 3] > 128).any(0))[0]
ic, itop, isole = C.chin(idle), ys.min(), ys.max()
cells = [idle[itop - 10:isole + 6, xs.min() - 10:xs.max() + 10]]
for f in M.frames_of(pic, rows)[row]:
    k = (isole - ic) / float(f.shape[0] - C.chin(f))
    r = C.resize(f, k)
    pad = np.zeros((isole - itop + 16, r.shape[1] + 20, 4), np.uint8)
    y0 = pad.shape[0] - 6 - r.shape[0]
    if y0 < 0:
        r = r[-y0:]; y0 = 0
    pad[y0:y0 + r.shape[0], 10:10 + r.shape[1]] = r
    cells.append(pad)
H = max(c.shape[0] for c in cells); Wt = sum(c.shape[1] for c in cells)
im = Image.new("RGBA", (Wt, H), (214, 196, 160, 255)); x = 0
for c in cells:
    im.alpha_composite(Image.fromarray(c), (x, H - c.shape[0])); x += c.shape[1]
dr = ImageDraw.Draw(im)
for y, col in ((H - 6 - (isole - itop), (255, 0, 0)), (H - 6 - (isole - ic), (200, 0, 200)), (H - 6, (0, 0, 0))):
    dr.line([(0, y), (Wt, y)], fill=col, width=2)
dr.text((4, 4), "IDLE (approved)", fill=(0, 0, 0))
im.convert("RGB").save(out); print("wrote", out)
