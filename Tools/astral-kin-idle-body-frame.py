"""Astral Kin Warrior idle-down V2.3: one ChatGPT body key frame (edit of the shared body) into the game idle frame, and its anchors.
16/12/2026 ("Little Hero, Big Sword" idle). The frame is registered on the BOOTS of the approved shared body (feet must not slide), then:
  - feet / boots drift (px) and mean colour difference of the boots, so frames that re-proportion the legs are caught (redraw if > 2 px);
  - neck anchor = where the approved collar / neck-stub patch matches best in this frame (+ the base NECK), for the head layer;
  - hip anchor  = where the approved belt-gem patch matches best (+ the base HIP), for the tail layer;
  - grip        = where the approved right fist (screen-left) matches best (+ the base grip), for the sword layer.
Writes layers/<name>.png (372 x 401) and layers/<name>.json, and a check sheet D:/temp/wl11/<name>-check.png (B0 | frame | overlay).
usage: AK_IDLE_SRC=v23 python Tools/astral-kin-idle-body-frame.py RAW NAME"""
import json
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import astral_kin_idle_v13_frame as F  # noqa: E402

raw, name = sys.argv[1], sys.argv[2]
L = F.V11 + 'layers/'
NECK, HIP, GRIP = (192.0, 166.0), (186.0, 262.0), (135.7, 275.0)
B0 = np.asarray(Image.open(L + 'body-r1.png')).astype(np.float32)
body_raw = F.key(L + 'body-r1-raw.png')
src = F.key(raw)
# boots of the approved body in raw px (feet rows) -> scale + offset of the edit
mv, k, ox, oy = F.register_cv(src, body_raw, (300, 1040, 640, 1210), scales=np.arange(0.80, 1.20, 0.0025))
fr = np.asarray(F.frame_from_src(src, k, ox, oy)).astype(np.float32)


def grey(a):
    al = a[..., 3:4] / 255.0
    return (a[..., :3] * al + 128 * (1 - al)).mean(2).astype(np.float32)


def find(patch_box, search=24):
    """Best position of the B0 patch (x0, y0, x1, y1 frame px) in this frame: returns (dx, dy, score)."""
    x0, y0, x1, y1 = patch_box
    tpl = grey(B0)[y0:y1, x0:x1]
    g = grey(fr)
    sx0, sy0 = max(0, x0 - search), max(0, y0 - search)
    win = g[sy0:min(g.shape[0], y1 + search), sx0:min(g.shape[1], x1 + search)]
    res = cv2.matchTemplate(win, tpl, cv2.TM_CCOEFF_NORMED)
    _, s, _, (mx, my) = cv2.minMaxLoc(res)
    return mx + sx0 - x0, my + sy0 - y0, round(float(s), 3)


boots = find((110, 345, 270, 400), 8)
neck = find((170, 150, 215, 185))
belt = find((165, 240, 210, 280))
fist = find((108, 258, 146, 300), 40)
bm = (B0[345:, ..., 3] > 200) & (fr[345:, ..., 3] > 200)
boot_diff = float(np.abs(B0[345:, ..., :3] - fr[345:, ..., :3]).sum(2)[bm].mean()) if bm.any() else -1
info = dict(raw=os.path.basename(raw), scale=round(float(k), 4), offset=[round(float(ox), 2), round(float(oy), 2)], reg=round(float(mv), 3),
            bootsShift=boots, bootDiff=round(boot_diff, 1),
            neck=[NECK[0] + neck[0], NECK[1] + neck[1]], neckMatch=neck[2],
            hip=[HIP[0] + belt[0], HIP[1] + belt[1]], hipMatch=belt[2],
            grip=[GRIP[0] + fist[0], GRIP[1] + fist[1]], gripMatch=fist[2])
Image.fromarray(fr.astype(np.uint8)).save(L + name + '.png')
json.dump(info, open(L + name + '.json', 'w'), indent=1)
print(json.dumps(info))
# check sheet: B0 | frame | frame over B0 (50 %), 2x, guide lines at the sole / knee / belt rows
W, H = 372, 401
sheet = Image.new('RGBA', (W * 3 + 20, H), (150, 160, 150, 255))
b0 = Image.fromarray(B0.astype(np.uint8)); f = Image.fromarray(fr.astype(np.uint8))
sheet.alpha_composite(b0, (0, 0)); sheet.alpha_composite(f, (W + 10, 0))
ov = Image.new('RGBA', (W, H), (150, 160, 150, 255)); ov.alpha_composite(b0)
f2 = f.copy(); f2.putalpha(f.getchannel('A').point(lambda v: v // 2)); ov.alpha_composite(f2)
sheet.alpha_composite(ov, (2 * W + 20, 0))
d = ImageDraw.Draw(sheet)
for y in (166, 262, 345, 399):
    d.line([(0, y), (sheet.width, y)], fill=(255, 0, 0, 160))
gx, gy = info['grip']; d.ellipse([W + 10 + gx - 3, gy - 3, W + 10 + gx + 3, gy + 3], outline=(0, 0, 255, 255))
nx, ny = info['neck']; d.ellipse([W + 10 + nx - 3, ny - 3, W + 10 + nx + 3, ny + 3], outline=(255, 0, 255, 255))
sheet.resize((sheet.width * 2, H * 2), Image.NEAREST).save('D:/temp/wl11/%s-check.png' % name)
