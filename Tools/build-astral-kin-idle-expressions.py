"""Astral Kin Warrior idle-down V2.3: per-race expression heads (E1 smile, E2 surprised, E3 sniff, E4 achoo) from one ChatGPT sheet
(4 heads in a row, copies of the race's approved head with only the face changed), 16/12/2026 "Little Hero, Big Sword" idle.
Each head is matched (scale + position) onto the race's full head layer in the game frame, then clipped by the same body-front mask
as the base head, so a variant swaps in place with no jump. Writes layers/<race>-head-<E>.png (same frame as the base head layer).
usage: AK_IDLE_SRC=v23 python Tools/build-astral-kin-idle-expressions.py RACE SHEET_RAW [NAMES, default E1,E2,E3,E4]"""
import os
import sys

import cv2
import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import astral_kin_idle_v13_frame as F  # noqa: E402

race, sheet = sys.argv[1], sys.argv[2]
names = sys.argv[3].split(',') if len(sys.argv) > 3 else ['E1', 'E2', 'E3', 'E4']  # e.g. 'blink' for a one-head sheet
L = F.V11 + 'layers/'
FULL = {'lion': 'lion-head-full-r1-401.png', 'rabbit': 'rabbit-head-full-r1.png', 'fox': 'fox-head-full-r1.png'}[race]
HEADROOM = 0 if race == 'lion' else 120
base = np.asarray(Image.open(L + FULL)).astype(np.float32)
H, W = base.shape[:2]
src = F.key(sheet)
al = src[..., 3] > 40
lab, n = ndimage.label(ndimage.binary_closing(al, iterations=3))
sizes = ndimage.sum(al, lab, range(1, n + 1))
objs = ndimage.find_objects(lab)
heads = sorted([i for i in np.argsort(sizes)[::-1][:len(names)]], key=lambda i: objs[i][1].start)


def grey(a):
    a = a.astype(np.float32); m = a[..., 3:4] / 255.0
    return (a[..., :3] * m + 128 * (1 - m)).mean(2).astype(np.float32)


ys, xs = np.where(base[..., 3] > 40)
bx0, by0, bx1, by1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
# template = upper 70 % of the base head (hair + ears + eyes area; the face changes, the hair does not)
tpl = grey(base)[by0:by0 + int((by1 - by0) * 0.55), bx0:bx1]
mask = np.asarray(Image.open(L + 'body-front-mask.png')) > 127
pm = np.zeros((H, W), bool); pm[H - mask.shape[0]:] = mask
if race == 'fox':
    keep = np.zeros_like(pm); keep[:, 196:] = True; keep[:, 172:212] = False; pm &= ~keep
sm = ndimage.gaussian_filter(pm.astype(float), 1.2)
clipa = np.clip(1 - (sm - 0.3) / 0.4, 0, 1)
for name, i in zip(names, heads):
    sl = objs[i]
    comp = src.copy(); comp[..., 3] *= (lab == i + 1)
    crop = comp[sl[0].start:sl[0].stop, sl[1].start:sl[1].stop]
    best = None
    for k in np.arange(0.15, 1.50, 0.004):  # frame px per sheet px
        cw, ch = int(round(crop.shape[1] * k)), int(round(crop.shape[0] * k))
        if cw < tpl.shape[1] or ch < tpl.shape[0]:
            continue
        img = Image.fromarray(crop.astype(np.uint8), 'RGBA').resize((cw, ch), Image.LANCZOS)
        g = grey(np.asarray(img))
        res = cv2.matchTemplate(g, tpl, cv2.TM_CCOEFF_NORMED)
        _, mv, _, ml = cv2.minMaxLoc(res)
        if best is None or mv > best[0]:
            best = (mv, k, ml, img)
    mv, k, (mx, my), img = best
    out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    out.alpha_composite(img, (int(bx0 - mx), int(by0 - my)))
    a = np.asarray(out).astype(np.float32)
    a[..., 3] *= clipa
    Image.fromarray(a.astype(np.uint8)).save(L + '%s-head-%s.png' % (race, name))
    print(race, name, 'match %.3f scale %.3f' % (mv, k))
