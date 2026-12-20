"""Lion idle-down head layer V1.3 (16/12/2026): ChatGPT's whole lion head (+ hidden mane bottom it painted) clipped to where the
approved V1.3 figure shows the HEAD in front of the shared body (fur collar / stand collar stay in front of the mane bottom and the neck),
so tail + body + head re-composes the approved still. Mask: per-pixel which layer the approved pixel matches (3x3 mean colour), median 7,
open 2 / close 3 / fill, + the neck column below the body's stand-collar top (row 167). Contour smoothed (gaussian 1.2, ramp 0.3-0.7): a plain soft clip left faint hair outlines, a binary one stair steps.
usage: python Tools/astral-kin-idle-lion-head-clip.py HEAD_IN BODY OUT             (lion: builds the mask, saves it as MASK)
       python Tools/astral-kin-idle-lion-head-clip.py HEAD_IN BODY OUT --mask   (rabbit / fox: reuse the saved lion body-front mask)"""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage
import os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import astral_kin_idle_v13_frame as F  # noqa: E402  (AK_IDLE_SRC=v23 -> V2.3 sources)
APPROVED = F.APPROVED
head_in, body_in, out = sys.argv[1:4]
MASK = F.V11 + 'layers/body-front-mask.png'
reuse = '--mask' in sys.argv
ap = np.asarray(Image.open(APPROVED)).astype(float)
bo = np.asarray(Image.open(body_in)).astype(float)
he = np.asarray(Image.open(head_in)).astype(float)
blur = lambda x: np.dstack([ndimage.uniform_filter(x[..., i], 3) for i in range(3)])
db = np.abs(blur(ap) - blur(bo)).sum(2); dh = np.abs(blur(ap) - blur(he)).sum(2)
over = (he[..., 3] > 10) & (bo[..., 3] > 200)
front = over & (db + 30 < dh); front[:160] = 0; front[245:] = 0
front = ndimage.median_filter(front.astype(np.uint8), 7).astype(bool)
front = ndimage.binary_opening(front, iterations=2); front = ndimage.binary_closing(front, iterations=3); front = ndimage.binary_fill_holes(front)
neck = np.zeros_like(front); neck[167:, 172:212] = True
clip = (front | neck) & (bo[..., 3] > 200)
if reuse:
    clip = np.asarray(Image.open(MASK)) > 127
else:
    Image.fromarray((clip * 255).astype(np.uint8)).save(MASK)
sm = ndimage.gaussian_filter(clip.astype(float), 1.2)  # smooth the cut contour (no stair steps), ~1 px feather
hv = he.copy(); hv[..., 3] = he[..., 3] * np.clip(1 - (sm - 0.3) / 0.4, 0, 1)
# drop head crumbs left inside the clipped zone
a = hv[..., 3] > 0; lab, n = ndimage.label(a); sz = ndimage.sum(a, lab, range(1, n + 1))
hv[..., 3] *= np.isin(lab, [i + 1 for i in range(n) if sz[i] >= 30])
Image.fromarray(hv.astype(np.uint8)).save(out)
