"""Sweet Citadel V4 painted windows (ground pilot or FULL ART of map 1 / 2): overlapping windows painted by ChatGPT, merged into one canvas (15/12/2026).

The map is 120 x 96 tiles at 64 px = 7680 x 6144 px. Painting grows outwards from the approved pilot R2C2 (x48-71, y32-47):
every new window is 1536 x 1024 and includes a strip (usually 256 px) of the ALREADY PAINTED canvas, so ChatGPT continues the
real painting instead of guessing the neighbour (docs/map-design-rules.md Sổ lỗi 12/12: non-overlapping windows never join).
On accept the result is aligned to the painted strip (ECC translation), cut along a min-cost seam inside the overlap and
feathered 6 px; the painted mask grows.

  First argument may be a canvas key: ground (default) | m1full | m2full, e.g. ... m1full window M1a 1536 1536
  python Tools/sweet-citadel-v4-ground-windows.py seed R2C2 FILE         start the canvas from the approved pilot frame
  python Tools/sweet-citadel-v4-ground-windows.py m2v6style seedall       restyle: canvas = guide, all painted (every window = patch)
  python Tools/sweet-citadel-v4-ground-windows.py window NAME X Y         request image (painted pixels + colour guide) at px X,Y
  python Tools/sweet-citadel-v4-ground-windows.py accept NAME FILE X Y    merge a ChatGPT result painted for that window
  python Tools/sweet-citadel-v4-ground-windows.py next                    suggest the next window (most unpainted px, >= 15 % overlap)
  python Tools/sweet-citadel-v4-ground-windows.py preview                 joined-1920.jpg + coverage
  python Tools/sweet-citadel-v4-ground-windows.py rebuild [NAME ...]      replay windows.json, dropping the named windows

Guide = Tools/data/sweet-citadel-v4/guide-64.png (Tools/build-sweet-citadel-v4-layout.py). Work dir Assets/ArtLibrary/sweet-citadel/ground-v4/.
"""
import json
import os
import sys

import cv2
import numpy as np
from PIL import Image

Image.MAX_IMAGE_PIXELS = None
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WW, WH = 1536, 1024
# Canvases: 'ground' = the old 120 x 96 master at 64 px/tile (ground-only pilot, paused 15/12);
# 'm1full' / 'm2full' = FULL ART (ground + objects + monsters) of Sweet Citadel 1 / 2 at concept scale 42.67 px/tile
# (hero ~94 px; map-design-rules.md rule 36: concept first, then ground-only, then split).
MAPS = {
    'ground': dict(guide='Tools/data/sweet-citadel-v4/guide-64.png', scale=1.0, work='Assets/ArtLibrary/sweet-citadel/ground-v4'),
    'm1full': dict(guide='Tools/data/sweet-citadel-v4/map1/guide-64.png', scale=2/3, work='Assets/ArtLibrary/sweet-citadel/full-map-v4/map1'),
    # ground-only, game scale 64 px/tile, guided by the approved overview (stretched to the map): user 15/12 "làm map 2 trước"
    'm2ground': dict(guide='Assets/ArtLibrary/sweet-citadel/full-map-v4/map2/overview-up-64.png', scale=1.0, work='Assets/ArtLibrary/sweet-citadel/ground-v4/map2'),
    # V5.0 map 2 (96 x 96 tiles) ground-only, guided by the approved overview-4 upscaled to 6144 x 6144 (16/12/2026)
    'm2v5ground': dict(guide='Assets/ArtLibrary/sweet-citadel/full-map-v5/map2/overview-up-64.png', scale=1.0, work='Assets/ArtLibrary/sweet-citadel/ground-v5/map2'),
    # V6 STYLE repaint of map 2 ground (palette V2.0 + approved sample, 16/12/2026): guide = the V5.1 canvas; seed with `seedall` so every
    # window is a PATCH (new painting inside, 192 px fade to the canvas at the edges); layout / collision stay those of V5.1
    'm2v6style': dict(guide='Assets/ArtLibrary/sweet-citadel/ground-v5/map2/canvas.png', scale=1.0, work='Assets/ArtLibrary/sweet-citadel/ground-v6/map2'),
    'm2full': dict(guide='Tools/data/sweet-citadel-v4/map2/guide-64.png', scale=2/3, work='Assets/ArtLibrary/sweet-citadel/full-map-v4/map2'),
}
MAPKEY = sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] in MAPS else 'ground'
CFG = MAPS[MAPKEY]
WORK = os.path.join(REPO, CFG['work'])
GUIDE_SRC = os.path.join(REPO, CFG['guide'])
GUIDE = os.path.join(WORK, 'guide-scaled.png')
CANVAS = os.path.join(WORK, 'canvas.png')
MASK = os.path.join(WORK, 'canvas-painted-mask.png')
LOG = os.path.join(WORK, 'windows.json')
TILE = 64 * CFG['scale']


def _ensure_guide():
    os.makedirs(WORK, exist_ok=True)
    if not os.path.exists(GUIDE) or os.path.getmtime(GUIDE) < os.path.getmtime(GUIDE_SRC):
        g = Image.open(GUIDE_SRC).convert('RGB')
        if CFG['scale'] != 1.0:
            g = g.resize((round(g.width*CFG['scale']), round(g.height*CFG['scale'])), Image.LANCZOS)
        g.save(GUIDE)


_ensure_guide()
W, H = Image.open(GUIDE).size
FRAMES = {'R%dC%d' % (r, c): (c*1536, r*1024) for r in range(6) for c in range(5)}   # 'ground' canvas only


def load():
    canvas = np.asarray(Image.open(CANVAS).convert('RGB')).copy() if os.path.exists(CANVAS) else \
        np.asarray(Image.open(GUIDE).convert('RGB')).copy()
    mask = np.asarray(Image.open(MASK)).copy() > 127 if os.path.exists(MASK) else np.zeros((H, W), bool)
    return canvas, mask


def save(canvas, mask, entry=None):
    Image.fromarray(canvas).save(CANVAS)
    Image.fromarray((mask*255).astype(np.uint8)).save(MASK)
    if entry:
        log = json.load(open(LOG)) if os.path.exists(LOG) else []
        log.append(entry)
        json.dump(log, open(LOG, 'w'), indent=1)


def clamp_xy(x, y):
    return max(0, min(W-WW, int(x))), max(0, min(H-WH, int(y)))


def seed(name, path, x=None, y=None):
    canvas, mask = load()
    if x is None:
        x, y = FRAMES[name]
    im = np.asarray(Image.open(path).convert('RGB').resize((WW, WH), Image.LANCZOS))
    canvas[y:y+WH, x:x+WW] = im
    mask[y:y+WH, x:x+WW] = True
    save(canvas, mask, {'window': name, 'file': os.path.relpath(path, REPO), 'x': x, 'y': y, 'seed': True})
    print('seeded', name, 'painted %.1f %%' % (100*mask.mean()))


def seedall():
    """Start a restyle canvas: canvas = guide (the approved older painting), everything marked painted, so each window merges in patch mode."""
    canvas = np.asarray(Image.open(GUIDE).convert('RGB')).copy()
    save(canvas, np.ones((H, W), bool))
    print('seeded %s from %s (all painted: patch windows)' % (CANVAS, GUIDE_SRC))


def window(name, x, y):
    canvas, mask = load()
    x, y = clamp_xy(x, y)
    guide = np.asarray(Image.open(GUIDE).convert('RGB'))
    out = np.where(mask[..., None], canvas, guide)[y:y+WH, x:x+WW]
    os.makedirs(os.path.join(WORK, 'requests'), exist_ok=True)
    p = os.path.join(WORK, 'requests', '%s.png' % name)
    Image.fromarray(out).save(p)
    # outpaint variant (map-design-rules.md "vẽ nối tiếp"): unpainted part flat grey, the colour guide goes as a 2nd image
    grey = np.where(mask[..., None], canvas, np.uint8(128))[y:y+WH, x:x+WW]
    Image.fromarray(grey).save(os.path.join(WORK, 'requests', '%s-outpaint.png' % name))
    Image.fromarray(guide[y:y+WH, x:x+WW]).save(os.path.join(WORK, 'requests', '%s-layout.png' % name))
    m = mask[y:y+WH, x:x+WW]
    # describe the painted part for the prompt
    rows, cols = np.nonzero(m)
    desc = 'none' if len(rows) == 0 else 'painted px x%d-%d y%d-%d (%.0f %% of the window)' % (
        cols.min(), cols.max(), rows.min(), rows.max(), 100*m.mean())
    print(p)
    print('window at x=%d y=%d (tiles x%.1f-%.1f y%.1f-%.1f); %s' % (x, y, x/TILE, (x+WW)/TILE, y/TILE, (y+WH)/TILE, desc))


def min_cut_mask(diff, overlap):
    """Boolean 'take new' mask inside the window. diff: per-pixel cost (H x W); overlap: painted pixels.
    Seams run through the overlap: for each side that has an overlap band, a DP seam; new content is on the far side."""
    h, w = diff.shape
    take = np.ones((h, w), bool)
    covered = np.zeros((h, w), bool)
    if not overlap.any():
        return take
    big = 1e9
    for side in ('left', 'right', 'top', 'bottom'):
        if side == 'left':
            band = overlap[:, :w//2].mean(0) > .95
            if not band.any():
                continue
            x1 = int(np.nonzero(band)[0].max()) + 1
            cost = diff[:, :x1]
        elif side == 'right':
            band = overlap[:, w//2:].mean(0) > .95
            if not band.any():
                continue
            x0 = w//2 + int(np.nonzero(band)[0].min())
            cost = diff[:, x0:][:, ::-1]
        elif side == 'top':
            band = overlap[:h//2, :].mean(1) > .95
            if not band.any():
                continue
            y1 = int(np.nonzero(band)[0].max()) + 1
            cost = diff[:y1, :].T
        else:
            band = overlap[h//2:, :].mean(1) > .95
            if not band.any():
                continue
            y0 = h//2 + int(np.nonzero(band)[0].min())
            cost = diff[y0:, :].T[:, ::-1]
        n, m = cost.shape
        acc = cost.astype(np.float64).copy()
        acc[:, :min(8, m)] += big                # seam stays away from the outer edge of the painted strip
        acc[:, max(0, m-8):] += big / 10         # and a little away from the inner edge
        for i in range(1, n):
            prev = acc[i-1]
            acc[i] += np.minimum(prev, np.minimum(np.r_[big, prev[:-1]], np.r_[prev[1:], big]))
        seam = np.zeros(n, int)
        seam[-1] = int(np.argmin(acc[-1]))
        for i in range(n-2, -1, -1):
            j = seam[i+1]
            lo, hi = max(0, j-1), min(m, j+2)
            seam[i] = lo + int(np.argmin(acc[i, lo:hi]))
        keep_old = np.arange(m)[None, :] < seam[:, None]      # n x m, True = old side of the seam
        if side == 'left':
            take[:, :x1] &= ~keep_old; covered[:, :x1] = True
        elif side == 'right':
            take[:, x0:] &= ~keep_old[:, ::-1]; covered[:, x0:] = True
        elif side == 'top':
            take[:y1, :] &= ~keep_old.T; covered[:y1, :] = True
        else:
            take[y0:, :] &= ~keep_old.T[::-1, :]; covered[y0:, :] = True
    take[overlap & ~covered] = False             # painted pixels outside any seam band stay
    return take
    big = 1e9
    # vertical seam (overlap on the left / right): DP top->bottom over columns inside the overlap band
    for side in ('left', 'right', 'top', 'bottom'):
        if side == 'left':
            band = overlap[:, :w//2].all(0) if False else overlap[:, :w//2].mean(0) > .95
            if not band.any():
                continue
            x1 = int(np.nonzero(band)[0].max()) + 1
            cost = diff[:, :x1]
        elif side == 'right':
            band = overlap[:, w//2:].mean(0) > .95
            if not band.any():
                continue
            x0 = w//2 + int(np.nonzero(band)[0].min())
            cost = diff[:, x0:][:, ::-1]
        elif side == 'top':
            band = overlap[:h//2, :].mean(1) > .95
            if not band.any():
                continue
            y1 = int(np.nonzero(band)[0].max()) + 1
            cost = diff[:y1, :].T
        else:
            band = overlap[h//2:, :].mean(1) > .95
            if not band.any():
                continue
            y0 = h//2 + int(np.nonzero(band)[0].min())
            cost = diff[y0:, :].T[:, ::-1]
        n, m = cost.shape
        acc = cost.copy()
        acc[:, :4] += big                       # keep away from the outer edge of the band
        for i in range(1, n):
            prev = acc[i-1]
            best = np.minimum(prev, np.minimum(np.r_[big, prev[:-1]], np.r_[prev[1:], big]))
            acc[i] += best
        seam = np.zeros(n, int)
        seam[-1] = int(np.argmin(acc[-1]))
        for i in range(n-2, -1, -1):
            j = seam[i+1]
            lo, hi = max(0, j-1), min(m, j+2)
            seam[i] = lo + int(np.argmin(acc[i, lo:hi]))
        keep_old = np.zeros((n, m), bool)
        for i in range(n):
            keep_old[i, :seam[i]] = True
        if side == 'left':
            take[:, :x1] &= ~keep_old
            take[:, :x1] |= ~keep_old & True
            take[:, :x1] = ~keep_old
        elif side == 'right':
            take[:, x0:] = ~keep_old[:, ::-1]
        elif side == 'top':
            take[:y1, :] &= ~keep_old.T
        else:
            take[y0:, :] &= ~keep_old.T[::-1, :]
    return take


STEP_SMOOTH, STEP_SPREAD = 97, 320


def _box1d(v, k):
    pad = k // 2
    vp = np.pad(v, ((pad, pad), (0, 0)), mode='edge')
    c = np.cumsum(np.vstack([np.zeros((1, v.shape[1])), vp]), axis=0)
    return (c[k:] - c[:-k]) / k


def fix_inner_step(newf, ov):
    """ChatGPT copies the painted strip but its own painting starts with a colour step at the strip edge. Measure that
    step (low-passed along the edge) and fade a correction into the newly painted side over STEP_SPREAD px."""
    h, w = ov.shape
    out = newf.copy()
    ramp = np.clip(1 - np.arange(STEP_SPREAD) / STEP_SPREAD, 0, 1)
    if ov[:, :w//2].mean(0).max() > .95:                          # strip on the left
        e = int(np.nonzero(ov[:, :w//2].mean(0) > .95)[0].max()) + 1
        n = min(STEP_SPREAD, w - e)
        step = _box1d(newf[:, e-6:e-1].mean(1) - newf[:, e+1:e+6].mean(1), STEP_SMOOTH)   # old side - new side
        out[:, e:e+n] += step[:, None, :] * ramp[None, :n, None]
    if ov[:, w//2:].mean(0).max() > .95:                          # strip on the right
        e = w//2 + int(np.nonzero(ov[:, w//2:].mean(0) > .95)[0].min())
        n = min(STEP_SPREAD, e)
        step = _box1d(newf[:, e+1:e+6].mean(1) - newf[:, e-6:e-1].mean(1), STEP_SMOOTH)
        out[:, e-n:e] += step[:, None, :] * ramp[None, :n, None][:, ::-1]
    if ov[:h//2, :].mean(1).max() > .95:                          # strip on top
        e = int(np.nonzero(ov[:h//2, :].mean(1) > .95)[0].max()) + 1
        n = min(STEP_SPREAD, h - e)
        step = _box1d(newf[e-6:e-1, :].mean(0) - newf[e+1:e+6, :].mean(0), STEP_SMOOTH)
        out[e:e+n, :] += ramp[:n, None, None] * step[None, :, :]
    if ov[h//2:, :].mean(1).max() > .95:                          # strip at the bottom
        e = h//2 + int(np.nonzero(ov[h//2:, :].mean(1) > .95)[0].min())
        n = min(STEP_SPREAD, e)
        step = _box1d(newf[e+1:e+6, :].mean(0) - newf[e-6:e-1, :].mean(0), STEP_SMOOTH)
        out[e-n:e, :] += ramp[:n, None, None][::-1] * step[None, :, :]
    return np.clip(out, 0, 255)


FLOW_TAPER = 360


def tapered_flow_align(newf, old, ov):
    """Dense optical flow (DIS) old->new inside the painted overlap; the warp is full strength inside the overlap and
    fades to 0 over FLOW_TAPER px into the newly painted part, so the redrawn strip lands on the real painting and the
    new content bends gently (organic art: grass, river, paths) instead of breaking at the seam."""
    g_old = cv2.cvtColor(old.astype(np.uint8), cv2.COLOR_RGB2GRAY)
    g_new = cv2.cvtColor(newf.astype(np.uint8), cv2.COLOR_RGB2GRAY)
    dis = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
    flow = dis.calc(g_old, g_new, None)                     # old(x) ~ new(x + flow)
    flow = cv2.GaussianBlur(flow, (0, 0), 12)
    d = cv2.distanceTransform((~ov).astype(np.uint8), cv2.DIST_L2, 5)   # distance into the new part
    # inside the overlap use the flow measured there; outside extend the nearest overlap flow, tapered
    w = np.clip(1 - d / FLOW_TAPER, 0, 1).astype(np.float32)
    ovf = ov.astype(np.float32)
    fx = cv2.GaussianBlur(flow[..., 0]*ovf, (0, 0), 40) / np.maximum(cv2.GaussianBlur(ovf, (0, 0), 40), 1e-3)
    fy = cv2.GaussianBlur(flow[..., 1]*ovf, (0, 0), 40) / np.maximum(cv2.GaussianBlur(ovf, (0, 0), 40), 1e-3)
    fxx = np.where(ov, flow[..., 0], fx * w)
    fyy = np.where(ov, flow[..., 1], fy * w)
    h, wd = ov.shape
    gx, gy = np.meshgrid(np.arange(wd, dtype=np.float32), np.arange(h, dtype=np.float32))
    out = cv2.remap(newf, gx + fxx.astype(np.float32), gy + fyy.astype(np.float32), cv2.INTER_LINEAR,
                    borderMode=cv2.BORDER_REFLECT)
    print('flow align: median |flow| in overlap %.1f px' % float(np.median(np.hypot(flow[..., 0], flow[..., 1])[ov])))
    return out


def accept(name, path, x, y):
    canvas, mask = load()
    x, y = clamp_xy(x, y)
    new = np.asarray(Image.open(path).convert('RGB'))
    if new.shape[:2] != (WH, WW):
        new = np.asarray(Image.fromarray(new).resize((WW, WH), Image.LANCZOS))
    old = canvas[y:y+WH, x:x+WW].astype(np.float32)
    ov = mask[y:y+WH, x:x+WW]
    dx = dy = 0.0
    cc = None
    if ov.mean() > .05:                          # align to the painted strip (translation only)
        g_old = cv2.cvtColor(old.astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
        g_new = cv2.cvtColor(new, cv2.COLOR_RGB2GRAY).astype(np.float32)
        warp = np.eye(2, 3, dtype=np.float32)
        try:
            cc, warp = cv2.findTransformECC(g_old, g_new, warp, cv2.MOTION_TRANSLATION,
                                            (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5),
                                            ov.astype(np.uint8)*255, 5)
            dx, dy = float(warp[0, 2]), float(warp[1, 2])
            if abs(dx) > 60 or abs(dy) > 60 or cc < .3:
                print('ECC rejected (cc %.2f, shift %.1f, %.1f): kept unaligned' % (cc, dx, dy))
                dx = dy = 0.0
            else:
                new = cv2.warpAffine(new, warp, (WW, WH), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP,
                                     borderMode=cv2.BORDER_REFLECT)
        except cv2.error as e:
            print('ECC failed:', e)
    newf = new.astype(np.float32)
    patch = ov.mean() > .98                      # fully painted PATCH window: no flow / step fix (they smear changed shapes)
    if ov.mean() > .05 and (cc is None or cc < .9) and not patch:
        newf = tapered_flow_align(newf, old, ov)    # ChatGPT redrew the painted strip: pull it onto the old one
        cc = .9                                       # treat as preserved -> cross-fade below
    if ov.mean() > .05 and not patch:
        newf = fix_inner_step(newf, ov)
    diff = np.linalg.norm(newf - old, axis=2)
    diff = cv2.GaussianBlur(diff, (0, 0), 3)
    diff[~ov] = 0
    if cc is not None and cc >= .9:
        # ChatGPT kept the painted strip (nearly) as is: cross-fade over the band (distance from the unpainted part),
        # old painting untouched beyond FADE px, so phase-matched patterns blend without a visible cut line
        FADE = 192
        d = cv2.distanceTransform(ov.astype(np.uint8), cv2.DIST_L2, 5)
        alpha = np.clip(1 - d / FADE, 0, 1).astype(np.float32)
        take = alpha > .5
    else:
        take = min_cut_mask(diff, ov)
        alpha = cv2.GaussianBlur(take.astype(np.float32), (0, 0), 3)
    if patch:
        # PATCH window (fully painted, e.g. M2G-fix1 15/12): take the new painting inside, fade to the old canvas
        # over FADE px at the four window edges (otherwise a fully painted window would change nothing)
        FADE = 192
        yy, xx = np.mgrid[0:WH, 0:WW]
        big = 10**6                                # no fade on window edges that lie on the map border
        edge = np.minimum(np.minimum(xx if x > 0 else big, WW-1-xx if x+WW < W else big),
                          np.minimum(yy if y > 0 else big, WH-1-yy if y+WH < H else big)).astype(np.float32)
        alpha = np.clip(edge / FADE, 0, 1)
        alpha = alpha*alpha*(3 - 2*alpha)          # smoothstep
    alpha[~ov] = 1.0                             # unpainted pixels always take the new painting
    merged = old*(1-alpha[..., None]) + newf*alpha[..., None]
    seam_err = float(diff[(alpha > .2) & (alpha < .8) & ov].mean()) if ((alpha > .2) & (alpha < .8) & ov).any() else 0.0
    canvas[y:y+WH, x:x+WW] = np.clip(merged, 0, 255).astype(np.uint8)
    mask[y:y+WH, x:x+WW] = True
    os.makedirs(os.path.join(WORK, 'review'), exist_ok=True)
    Image.fromarray(canvas[y:y+WH, x:x+WW]).save(os.path.join(WORK, 'review', '%s-merged.jpg' % name), quality=90)
    save(canvas, mask, {'window': name, 'file': os.path.relpath(path, REPO), 'x': x, 'y': y, 'ecc': cc,
                        'shift': [round(dx, 1), round(dy, 1)], 'seamColourError': round(seam_err, 1)})
    print('%s merged at %d,%d; ECC cc %s shift %.1f,%.1f; seam colour error %.1f; painted %.1f %%' % (
        name, x, y, 'n/a' if cc is None else '%.3f' % cc, dx, dy, seam_err, 100*mask.mean()))


def nxt():
    _, mask = load()
    best = None
    for y in range(0, H-WH+1, 128):
        for x in range(0, W-WW+1, 128):
            m = mask[y:y+WH, x:x+WW]
            ov = m.mean()
            if .12 <= ov <= .30:
                score = (1-ov)
                if best is None or score > best[0]:
                    best = (score, x, y, ov)
    print('suggest x=%d y=%d overlap %.0f %%' % (best[1], best[2], 100*best[3]) if best else 'none')


def preview():
    canvas, mask = load()
    Image.fromarray(canvas).resize((W//2, H//2), Image.LANCZOS).save(os.path.join(WORK, 'joined-half.jpg'), quality=90)
    print('painted %.1f %%' % (100*mask.mean()))


if __name__ == '__main__':
    if sys.argv[1] in MAPS:
        sys.argv.pop(1)
    cmd = sys.argv[1]
    if cmd == 'seedall':
        seedall()
    elif cmd == 'seed':
        seed(sys.argv[2], sys.argv[3], *(int(v) for v in sys.argv[4:6]))
    elif cmd == 'window':
        window(sys.argv[2], int(sys.argv[3]), int(sys.argv[4]))
    elif cmd == 'accept':
        accept(sys.argv[2], sys.argv[3], int(sys.argv[4]), int(sys.argv[5]))
    elif cmd == 'next':
        nxt()
    elif cmd == 'preview':
        preview()
    elif cmd == 'rebuild':                       # replay windows.json, optionally dropping entries: rebuild [name ...]
        drop = set(sys.argv[2:])
        log = json.load(open(LOG))
        for f in (CANVAS, MASK, LOG):
            if os.path.exists(f):
                os.remove(f)
        for e in log:
            if e['window'] in drop:
                print('dropped', e['window'])
                continue
            path = os.path.join(REPO, e['file'])
            if e.get('seed'):
                seed(e['window'], path, e['x'], e['y'])
            else:
                accept(e['window'], path, e['x'], e['y'])
