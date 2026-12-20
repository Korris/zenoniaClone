"""Idle lion (scaled to walk frame height of F-mean) next to each walk frame, sole-aligned, with idle landmark lines."""
import sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, 'D:/zenoniaClone/plans/261214-astral-kin-walk/tools')
from analyze_walk import keyed, frames, SHEET
L = [('top', 226, (0,160,255)), ('eyes', 400, (0,200,0)), ('chin', 452, (255,0,0)), ('star', 485, (255,140,0)), ('belt', 572, (140,0,255)), ('hem', 668, (0,120,120)), ('knee', 705, (120,80,0)), ('sole', 777, (0,0,0))]
path, out = sys.argv[1], sys.argv[2]
s = float(sys.argv[3]) if len(sys.argv) > 3 else None
fr = frames(path)
sole = int(np.median([np.where(m)[0].max() for _, m, _, _ in fr]))
tops = [np.where(m)[0].min() for _, m, _, _ in fr]
if s is None: s = (sole - np.median(tops)) / (777 - 226)
rgb, a = keyed(SHEET)
idle = np.dstack([rgb, (a * 255).astype(np.uint8)])[:, 82:481]
idle = Image.fromarray(idle).resize((round(399 * s), round(1024 * s)), Image.LANCZOS)
cw, ch = fr[0][0].shape[1], fr[0][0].shape[0]
K = 2
W = cw * 9
img = Image.new('RGB', (W, ch), (255, 255, 255))
img.paste(idle, (cw // 2 - round((334.5 - 82) * s), round(sole - 777 * s)), idle)
for i, (c, m, _, _) in enumerate(fr):
    t = Image.fromarray(np.dstack([c, (m * 255).astype(np.uint8)]))
    img.paste(t, ((i + 1) * cw, 0), t)
d = ImageDraw.Draw(img)
for n, v, col in L:
    y = sole - (777 - v) * s
    d.line([(0, y), (W, y)], fill=col, width=1)
img = img.crop((0, 0, W, ch)).resize((W * K // 2, ch * K // 2))
img.save(out); print('scale', round(s, 4), 'sole', sole)
