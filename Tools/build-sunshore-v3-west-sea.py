"""Sunshore v3 (13/12/2026): a big sea on the WEST side of the map (user: "giờ tôi muốn bên trái map là một vùng biển lớn", reference
docs/reference/art-direction/vivid-chibi/sunshore-map/v2/beach-scatter-and-sea-reference-user.png), design by ChatGPT
(v2/sunshore-v3-design-chatgpt.txt): west sea ~32 tiles wide, diagonal shore (SHORE below), wreck + bones moved to (26,12), the small west mesa
removed, coral strand kept under water; the centre / east of the v2 painting is kept.

Steps (files in docs/reference/art-direction/vivid-chibi/sunshore-map/v2/):
  guide          v2 stitch (sunshore-v2-joined-5760-stitched-v2.png) + flat layered sea west of the shore + the wreck block moved
                 -> v3-guide-5760.png (a GUIDE only: ChatGPT repaints every changed window at full detail)
  window <k>     crop of the guide (with the already approved v3 chunks pasted) for window k (same 4x4 grid as v2) -> v3-window-<k>.png
  approve <k> <png>  record (v3-approved.json) + stitch
  stitch         v2 stitch + every approved v3 chunk in V3_ORDER, min-cut seams on each side that touches painting already in place
                 (kept v2 chunks or v3 chunks placed before) -> sunshore-v2-joined-5760-stitched.png, then run
                 Tools/patch-sunshore-v2-joined.py and Tools/build-sunshore-beach-ground.py
"""
import importlib.util
import json
import os
import sys
import numpy as np
import cv2
from PIL import Image
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2')
V2 = os.path.join(DIR, 'sunshore-v2-joined-5760-stitched-v2.png')
GUIDE = os.path.join(DIR, 'v3-guide-5760.png')
OUT = os.path.join(DIR, 'sunshore-v2-joined-5760-stitched.png')
APPROVED = os.path.join(DIR, 'v3-approved.json')
REVIEW = os.path.join(DIR, 'review')
PX = 40
SHORE = [(0, 15), (10, 18), (20, 22), (30, 26), (40, 25), (50, 30), (60, 37), (70, 40), (78, 44), (83, 49), (88, 53), (96, 54)]   # (tile y, shore x)
WRECK_BOX = (9 * PX, 7 * PX, 28 * PX, 18 * PX)     # wreck + whale bones block of v2
WRECK_SHIFT = (500, 20)                             # -> wreck centre ~(26,12) (ChatGPT V3)
V3_ORDER = ['r0c0', 'r1c0', 'r2c0', 'r3c0', 'r3c1']   # r2c1 kept: only r2c0's right band changes there (min-cut against the v2 painting)
FEATHER = 6
ALIGN = False   # ECC on the flat sea guide scaled r2c0 by 0.95 and shifted it 54 px: ChatGPT keeps the window composition, so no alignment

spec = importlib.util.spec_from_file_location('vc', os.path.join(REPO, 'Tools/build-sunshore-vivid-chunks.py'))
vc = importlib.util.module_from_spec(spec); spec.loader.exec_module(vc)
WIN = vc.WIN


def load(p):
    return np.asarray(Image.open(p).convert('RGB'), np.float32)


def save(a, p):
    Image.fromarray(np.clip(a + 0.5, 0, 255).astype(np.uint8)).save(p)


def shore_x(ypx):
    ys = np.array([p[0] for p in SHORE], np.float32) * PX; xs = np.array([p[1] for p in SHORE], np.float32) * PX
    return np.interp(ypx, ys, xs)


def hexrgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32)


def cmd_guide():
    a = load(V2); H, W = a.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    sx = shore_x(yy[:, 0]); d = (xx - sx[:, None]) / PX            # tiles east of the shore (negative = sea)
    r, g, b = a[..., 0] / 255, a[..., 1] / 255, a[..., 2] / 255
    old_water = (b > r + 0.16) & (b >= g - 0.02)
    sea = d < 0
    bands = [(-1e9, -10, '#098AC9'), (-10, -4, '#19C1E8'), (-4, -1.2, '#6CE6EE'), (-1.2, -0.25, '#D7FFF5'), (-0.25, 0, '#FFFFFF'),
             (0, 0.8, '#E8B16B'), (0.8, 6, '#F8D38D')]
    out = a.copy()
    paint = (sea & ~old_water) | ((d >= 0) & (d < 6) & ~old_water)  # new sea where v2 had land; a clean 6-tile sand beach east of the shore (never on the old south sea)
    for lo, hi, hx in bands:
        m = paint & (d >= lo) & (d < hi)
        out[m] = hexrgb(hx)
    # sand band blends into the kept v2 painting over 2 tiles
    blend = (d >= 6) & (d < 8) & ~old_water
    t = ((d - 6) / 2)[..., None]
    out = np.where(blend[..., None], hexrgb('#F8D38D') * (1 - t) + a * t, out)
    x0, y0, x1, y1 = WRECK_BOX; dx, dy = WRECK_SHIFT
    block = a[y0:y1, x0:x1]
    sub = block.astype(np.float32) / 255
    keep = ~((sub[..., 2] > sub[..., 0] + 0.16) & (sub[..., 2] >= sub[..., 1] - 0.02))   # no sea pixels from the old cove
    tgt = out[y0 + dy:y1 + dy, x0 + dx:x1 + dx]
    tgt[keep] = block[keep]
    save(out, GUIDE)
    small = Image.open(GUIDE).resize((1440, 960), Image.LANCZOS); small.save(os.path.join(DIR, 'v3-guide-preview.jpg'), quality=88)
    print('guide ->', GUIDE)


def approved():
    return json.load(open(APPROVED)) if os.path.exists(APPROVED) else {}


def aligned(k, png, ref):
    x0, y0, x1, y1 = WIN[k]
    a = np.asarray(Image.open(png).convert('RGB').resize((x1 - x0, y1 - y0), Image.LANCZOS), np.float32)
    f = 0.25
    gr = lambda im: cv2.GaussianBlur(cv2.cvtColor(cv2.resize(im, None, fx=f, fy=f, interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32), (0, 0), 2)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        cc, M = cv2.findTransformECC(gr(ref), gr(a), M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), None, 5)
    except cv2.error:
        cc = 0
    M[:, 2] /= f
    if np.abs(M[:, :2] - np.eye(2)).max() > 0.08 or np.abs(M[:, 2]).max() > 90:
        print('  ECC out of bounds, identity'); M = np.eye(2, 3, dtype=np.float32)
    print('  %s ECC cc %.3f %s' % (k, cc, np.round(M, 3).tolist()))
    return cv2.warpAffine(a, M, (x1 - x0, y1 - y0), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)


def neighbours(k):
    r, c = int(k[1]), int(k[3])
    return {'left': 'r%dc%d' % (r, c - 1) if c > 0 else None, 'right': 'r%dc%d' % (r, c + 1) if c < vc.NC - 1 else None,
            'top': 'r%dc%d' % (r - 1, c) if r > 0 else None, 'bottom': 'r%dc%d' % (r + 1, c) if r < vc.NR - 1 else None}


def compose(chunks, base):
    """base = v2 stitch (kept chunks in place). A v3 chunk owns its window except, on each side whose neighbour is already painting
    (a kept v2 chunk, or a v3 chunk placed before it), the min-cut path inside the overlap band."""
    canvas = base.copy(); placed = set(); seams = []
    for k in V3_ORDER:
        if k not in chunks: continue
        x0, y0, x1, y1 = WIN[k]; new = chunks[k]; old = canvas[y0:y1, x0:x1]; h, w = new.shape[:2]
        take = np.ones((h, w), bool)
        for side, nb in neighbours(k).items():
            if nb is None or (nb in V3_ORDER and nb not in placed): continue     # a later v3 chunk seams against this one
            band = vc.OVX if side in ('left', 'right') else vc.OVY
            if side == 'left':
                cost = vc.seam_cost(new[:, :band], old[:, :band]) + np.abs(np.linspace(-1, 1, band))[None, :] ** 4 * 60
                p = vc.min_cut(cost, 0); take &= np.arange(w)[None, :] >= p[:, None]; seams.append((k, 'v', (x0, y0), p))
            elif side == 'right':
                cost = vc.seam_cost(new[:, w - band:], old[:, w - band:]) + np.abs(np.linspace(-1, 1, band))[None, :] ** 4 * 60
                p = vc.min_cut(cost, 0) + (w - band); take &= np.arange(w)[None, :] <= p[:, None]; seams.append((k, 'v', (x0, y0), p))
            elif side == 'top':
                cost = vc.seam_cost(new[:band], old[:band]) + np.abs(np.linspace(-1, 1, band))[:, None] ** 4 * 60
                p = vc.min_cut(cost, 1); take &= np.arange(h)[:, None] >= p[None, :]; seams.append((k, 'h', (x0, y0), p))
            else:
                cost = vc.seam_cost(new[h - band:], old[h - band:]) + np.abs(np.linspace(-1, 1, band))[:, None] ** 4 * 60
                p = vc.min_cut(cost, 1) + (h - band); take &= np.arange(h)[:, None] <= p[None, :]; seams.append((k, 'h', (x0, y0), p))
        alpha = cv2.GaussianBlur(take.astype(np.float32), (0, 0), FEATHER / 2.0)[..., None]
        canvas[y0:y1, x0:x1] = new * alpha + old * (1 - alpha)
        placed.add(k)
    return canvas, seams


def load_chunks(upto=None):
    ap = approved(); out = {}; base = load(V2); guide = load(GUIDE)
    for k in V3_ORDER:
        if k == upto or k not in ap: continue          # every other approved chunk (a window must show its painted neighbours on all sides)
        x0, y0, x1, y1 = WIN[k]
        ref = np.where(np.zeros(1, bool), 0, guide[y0:y1, x0:x1])          # align on the guide crop (the window it was painted from)
        out[k] = aligned(k, os.path.join(DIR, ap[k]), ref) if ALIGN else np.asarray(Image.open(os.path.join(DIR, ap[k])).convert('RGB').resize((x1 - x0, y1 - y0), Image.LANCZOS), np.float32)
    return out, base


def cmd_window(k):
    chunks, base = load_chunks(upto=k)
    guide = load(GUIDE)
    cur, _ = compose(chunks, guide)                 # guide everywhere + v3 chunks already approved
    x0, y0, x1, y1 = WIN[k]
    Image.fromarray(np.clip(cur[y0:y1, x0:x1] + 0.5, 0, 255).astype(np.uint8)).resize((1536, 1024), Image.LANCZOS).save(os.path.join(DIR, 'v3-window-%s.png' % k))
    print('window', k)


def cmd_stitch():
    chunks, base = load_chunks()
    canvas, seams = compose(chunks, base)
    save(canvas, OUT)
    Image.fromarray(np.clip(canvas + 0.5, 0, 255).astype(np.uint8)).resize((1440, 960), Image.LANCZOS).save(os.path.join(REVIEW, 'v3-stitched-preview.jpg'), quality=88)
    vc.REVIEW = REVIEW
    print('stitched', OUT, sorted(chunks))
    vc.seam_report(canvas, [(('v3-' + k), ax, o, p) for k, ax, o, p in seams])


def main():
    c = sys.argv[1]
    if c == 'guide': cmd_guide()
    elif c == 'window': cmd_window(sys.argv[2])
    elif c == 'approve':
        ap = approved(); ap[sys.argv[2]] = os.path.basename(sys.argv[3]); json.dump(ap, open(APPROVED, 'w'), indent=1); cmd_stitch()
    elif c == 'stitch': cmd_stitch()
    else: raise SystemExit(__doc__)


if __name__ == '__main__':
    main()
