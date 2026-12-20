"""Astral Kin Warrior idle-down V1.3: one race's head + tail layers into the game idle frame (16/12/2026).
Inputs (Assets/ArtLibrary/classes/warrior/astral-kin-v11/layers/): <race>-headtail-r<N>-raw.png = ChatGPT edit of <race>-whole that
keeps only head (+ears, hair, neck stub) and tail; the whole image is registered onto the shared body (k, ox, oy: src = k*raw + o).
Head = the component(s) above HEAD_MAX_Y (frame rows), tail = the rest. Head is then clipped by the lion body-front mask
(fur collar / stand collar in front of the mane bottom and the neck, Tools/astral-kin-idle-lion-head-clip.py --mask).
Writes <race>-head-r<N>.png, <race>-tail-r<N>.png (frame 372 x 401+HEADROOM, row y at y+HEADROOM).
usage: python Tools/build-astral-kin-idle-race-layers.py RACE N K OX OY"""
import os
import subprocess
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import astral_kin_idle_v13_frame as F  # noqa: E402

HEADROOM = 120
race, n = sys.argv[1], sys.argv[2]
k, ox, oy = (float(v) for v in sys.argv[3:6])
L = F.V11 + 'layers/'
whole = F.key(L + '%s-whole-r%s-raw.png' % (race, n))
ht = F.key(L + '%s-headtail-r%s-raw.png' % (race, n))
# head/tail edit -> whole: ChatGPT sometimes moves / rescales them in the edit, so the head and the tail are registered on their own
# (template matching of the whole's head box / tail box, scale 0.8 - 1.25), in raw-image px of the edit
al_ht = ht[..., 3] > 40
lab, cnt = ndimage.label(al_ht)
sizes = ndimage.sum(al_ht, lab, range(1, cnt + 1))
objs = ndimage.find_objects(lab)
big = [i for i in range(cnt) if sizes[i] > 400]
head_i = min(big, key=lambda i: objs[i][0].start)          # topmost big part = head (ears on top)
head_m = ndimage.binary_dilation(lab == head_i + 1, iterations=2)
tail_m = ndimage.binary_dilation(al_ht & (lab != head_i + 1), iterations=2)
# when ChatGPT draws the tail touching the mane, a polygon (edit raw px) per race / round splits them
TAIL_POLY = {('lion', '1'): [(60, 540), (300, 540), (300, 640), (340, 700), (400, 690), (410, 760), (400, 900), (60, 900)]}
if (race, n) in TAIL_POLY:
    from PIL import ImageDraw
    pm_img = Image.new('L', (ht.shape[1], ht.shape[0]), 0); ImageDraw.Draw(pm_img).polygon(TAIL_POLY[(race, n)], fill=255)
    poly = np.asarray(pm_img) > 0
    tail_m = al_ht & poly; head_m = al_ht & ~poly
head_src = ht.copy(); head_src[..., 3] *= head_m
tail_src = ht.copy(); tail_src[..., 3] *= tail_m
def box_of(a):
    ys, xs = np.where(a[..., 3] > 40); return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
def reg_part(part, whole_box):
    mv, kk, px, py = F.register_cv(part, whole, whole_box, scales=np.arange(0.80, 1.251, 0.01))
    best = (mv, kk, px, py)
    for k2 in np.arange(kk - 0.01, kk + 0.0101, 0.0025):  # refine
        r = F.register_cv(part, whole, whole_box, scales=[k2])
        if r[0] > best[0]: best = r
    return best
hb = box_of(head_src); tb = box_of(tail_src)
print('edit head box', hb, 'tail box', tb)
# the same parts in the whole: search the whole for the head part (template = edit head scaled), so swap roles: register whole onto part
def reg(part):
    x0, y0, x1, y1 = box_of(part)
    mv, kk, px, py = F.register_cv(whole, part, (x0, y0, x1, y1), scales=np.arange(0.60, 1.401, 0.005))
    return mv, kk, px, py   # whole(kk*x + px) ~ part(x)  ->  part = (whole - p)/kk
TAIL_OWN_REG = set()  # 16/12 V2.3: ChatGPT rescales the whole edit, the tail follows the head's transform
# hair that hangs IN FRONT of the fur collar in the approved race design: no body-front clip in these frame columns (fox braid)
FRONT_HAIR_X = {'fox': (196, 372)}
_last = {}
def place_with(part, ref_part):
    mv, kk, px, py = _last[id(ref_part)]
    return np.asarray(F.frame_from_src(part, k / kk, (ox - px) / kk, (oy - py) / kk, HEADROOM)).astype(float)
def place(part):
    mv, kk, px, py = reg(part)
    _last[id(part)] = (mv, kk, px, py)
    print('  match', round(mv, 3), 'k', round(kk, 3), 'off', round(px, 1), round(py, 1))
    # part coords q -> whole coords kk*q + p; whole = k*raw + o  ->  part = (k*raw + o - p)/kk
    return np.asarray(F.frame_from_src(part, k / kk, (ox - px) / kk, (oy - py) / kk, HEADROOM)).astype(float)
H = place(head_src)
# tail: matching the full tail of the edit against the half-hidden tail of the whole is unreliable (fox 16/12: 0.55 at the scale
# limit), and ChatGPT moves head and tail together, so the tail takes the head's transform unless TAIL_OWN_REG
def place_tail(part, ref_part):
    # own position search, scale pinned near the head's (ChatGPT scales the edit uniformly but may move the tail)
    kk_h = _last[id(ref_part)][1]
    x0, y0, x1, y1 = box_of(part)
    mv, kk, px, py = F.register_cv(whole, part, (x0, y0, x1, y1), scales=np.arange(kk_h - 0.02, kk_h + 0.0201, 0.005))
    print('  tail match', round(mv, 3), 'k', round(kk, 3))
    if mv < 0.5:
        return place_with(part, ref_part)
    return np.asarray(F.frame_from_src(part, k / kk, (ox - px) / kk, (oy - py) / kk, HEADROOM)).astype(float)
T = place(tail_src) if race in TAIL_OWN_REG else place_tail(tail_src, head_src)
Image.fromarray(T.astype(np.uint8)).save(L + '%s-tail-r%s.png' % (race, n))
raw_head = L + '%s-head-full-r%s.png' % (race, n)
Image.fromarray(H.astype(np.uint8)).save(raw_head)
# clip with the lion body-front mask (in the 401-row frame) -> pad mask to the headroom frame
if not os.path.exists(L + 'body-front-mask.png'):
    print('no body-front mask yet (lion: run astral-kin-idle-lion-head-clip.py on the head-full layer)'); sys.exit(0)
mask = np.asarray(Image.open(L + 'body-front-mask.png'))
pm = np.zeros((F.FRAME_H + HEADROOM, F.FRAME_W), np.uint8); pm[HEADROOM:] = mask
clipm = pm > 127
if race in FRONT_HAIR_X:
    a0, a1 = FRONT_HAIR_X[race]
    keep = np.zeros_like(clipm); keep[:, a0:a1] = True; keep[:, 172:212] = False  # the neck column stays clipped
    clipm &= ~keep
sm = ndimage.gaussian_filter(clipm.astype(float), 1.2)
H[..., 3] *= np.clip(1 - (sm - 0.3) / 0.4, 0, 1)
Image.fromarray(H.astype(np.uint8)).save(L + '%s-head-r%s.png' % (race, n))
print('wrote', race, n)
