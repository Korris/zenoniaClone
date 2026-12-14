"""Sunshore Beach full-map High Resolution Repaint (13/12/2026; user approved the whole map after ChatGPT's temple pilot; art rule = ChatGPT
"Pilot V3 Final Cel Refinement", docs/reference/art-direction/vivid-chibi/sunshore-map/v2/line-weight-verdict-chatgpt.txt).

The game ground goes from 40 px / tile (5760 x 3840, 4 x 4 chunks) to 80 px / tile (11520 x 7680, 8 x 8 chunks of 1440 x 960: every texture <= 2048
for Android). Base = the rolled-back ground (v2/sunshore-v2-joined-5760-thin.png: original lines + round-3 grass tone) upscaled 2x (Lanczos); every
window that holds outlined art (rock, cliff, timber, ruins) is REPAINTED by ChatGPT at 80 px / tile on a 1536 x 1024 guide (19.2 x 12.8 tiles) and
composited in grid order: each window is aligned to its guide (ECC affine, bounded: the layout stays on the geometry picture, so the collision rows
stay valid), its low-frequency colour is pulled to the canvas near its border and it is feathered into the canvas (which already holds the neighbours'
repaints, so overlaps blend repaint -> repaint, never through the soft base).

  python Tools/build-sunshore-hires-ground.py windows            -> v2/hires/guide-r{j}c{i}.png for every window with outlines + v2/hires/windows.json
  python Tools/build-sunshore-hires-ground.py install J I <png>  -> v2/hires/win-r{J}c{I}.png (a ChatGPT repaint of that window)
  python Tools/build-sunshore-hires-ground.py build              -> Assets/Resources/Sprites/village/tiles/sunshore-beach-ground-r{0-7}c{0-7}.png (+ minimap),
                                                                    Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760.png (40 px copy for the
                                                                    preview / prop tools), v2/hires/overview-hires.jpg
Then: python Tools/build-sunshore-beach-occluders.py (cuts from the 80 px chunks).
"""
import json
import os
import sys
import numpy as np
import cv2
from PIL import Image

Image.MAX_IMAGE_PIXELS = None
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
V2 = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2')
HI = os.path.join(V2, 'hires')
BASE40 = os.path.join(V2, 'sunshore-v2-joined-5760-thin.png')
GEOM40 = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760-geometry.png')
JOINED40 = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760.png')
OUT = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach')   # + '1-ground-r{r}c{c}' / '2-ground-...' (13/12 split)
SPLIT_C = 5                    # Beach 1 = master chunk columns 0-4, Beach 2 = 5-7
W40, H40 = 5760, 3840
S = 2                          # 40 -> 80 px / tile
WW, WH = 768, 512              # window in 40 px space (1536 x 1024 at 80 px / tile)
COLS, ROWS = 8, 8              # window grid (overlap ~55 / 37 px at 40 px / tile)
CH_C, CH_R = 8, 8              # game chunks 1440 x 960
INK_MIN = 0.002                # windows with less outline ink than this stay the plain 2x base (sea, open sand)
FEATHER = 36                   # 80 px space
COLOR_BAND = 200
TILES = True                  # piecewise translation snap (tile_refine)
TRUST_LO, TRUST_HI = 0.05, 0.3   # local edge NCC: below LO = the repaint moved / invented things there (not used), above HI = trusted
# extra windows (name, x40, y40): 13/12 start-area pale stones (ChatGPT: repaint opaque, V3 colours, shadow right / 15 deg up #684B58)
EXTRA = [('xstart', 1074, 1730)]
FLOW = False                   # optical-flow snap: tried 13/12, it smeared drifted rocks (r1c3); drifted windows are redrawn instead


def grid():
    xs = [round(i * (W40 - WW) / (COLS - 1)) for i in range(COLS)]
    ys = [round(j * (H40 - WH) / (ROWS - 1)) for j in range(ROWS)]
    return xs, ys


def windows():
    a = np.asarray(Image.open(GEOM40).convert('RGB'), np.float32) / 255
    ink = (a.max(axis=2) < 0.27) & (a[..., 0] >= a[..., 1] - 0.01)
    base = Image.open(BASE40).convert('RGB')
    xs, ys = grid()
    os.makedirs(HI, exist_ok=True)
    out = []
    for j, y in enumerate(ys):
        for i, x in enumerate(xs):
            f = float(ink[y:y + WH, x:x + WW].mean())
            if f < INK_MIN: continue
            base.crop((x, y, x + WW, y + WH)).resize((WW * S, WH * S), Image.LANCZOS).save(os.path.join(HI, 'guide-r%dc%d.png' % (j, i)))
            out.append({'r': j, 'c': i, 'x40': x, 'y40': y, 'ink': round(f, 4)})
    json.dump(out, open(os.path.join(HI, 'windows.json'), 'w'), indent=1)
    print(len(out), 'windows ->', HI)


def guide_extra(name):
    base = Image.open(BASE40).convert('RGB')
    for n, x, y in EXTRA:
        if n == name: base.crop((x, y, x + WW, y + WH)).resize((WW * S, WH * S), Image.LANCZOS).save(os.path.join(HI, 'guide-%s.png' % n)); print('guide', n)


def install(j, i, png):
    im = Image.open(png).convert('RGB')
    if im.size != (WW * S, WH * S): im = im.resize((WW * S, WH * S), Image.LANCZOS)
    im.save(os.path.join(HI, 'win-r%dc%d.png' % (j, i)))
    print('installed window r%dc%d' % (j, i))


def align(patch, src):
    f = 0.25
    gray = lambda a: cv2.GaussianBlur(cv2.cvtColor(cv2.resize(a, None, fx=f, fy=f, interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32), (0, 0), 2)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        cc, M = cv2.findTransformECC(gray(src), gray(patch), M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), None, 5)
    except cv2.error:
        cc = 0
    M[:, 2] /= f
    if np.abs(M[:, :2] - np.eye(2)).max() > 0.16 or np.abs(M[:, 2]).max() > 220:   # loose: a repaint drawn a little zoomed / shifted is warped back; the outline-overlap check decides
        print('   ECC out of bounds -> identity', np.round(M, 3).tolist()); M = np.eye(2, 3, dtype=np.float32); cc = -1
    out = cv2.warpAffine(patch, M, (src.shape[1], src.shape[0]), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    out = tile_refine(out, src) if TILES else out
    return (flow_refine(out, src) if FLOW else out), cc


def tile_refine(patch, src, nx=4, ny=3, maxd=70):
    """Piecewise snap after the global affine: translation-only ECC per tile (nx x ny, bounded to maxd px), the tile shifts interpolated
    bilinearly between tile centres into a smooth displacement field, then remap. Corrects ChatGPT's uneven drift (one part of a window
    shifted more than another) without the texture-chasing smear of dense optical flow."""
    h, w = src.shape[:2]
    gs = lambda a: cv2.GaussianBlur(cv2.cvtColor(a.astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32), (0, 0), 3)
    G, P = gs(src), gs(patch)
    tw, th = w / nx, h / ny
    D = np.zeros((ny, nx, 2), np.float32)
    for j in range(ny):
        for i in range(nx):
            x0, y0 = int(i * tw), int(j * th); x1, y1 = int((i + 1) * tw), int((j + 1) * th)
            M = np.eye(2, 3, dtype=np.float32)
            try:
                _, M = cv2.findTransformECC(G[y0:y1, x0:x1], P[y0:y1, x0:x1], M, cv2.MOTION_TRANSLATION, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), None, 5)
            except cv2.error:
                pass
            d = M[:, 2]
            D[j, i] = d if np.abs(d).max() <= maxd else 0
    field = cv2.resize(D, (w, h), interpolation=cv2.INTER_LINEAR)       # tile centres -> per-pixel shift (edges clamp)
    gx, gy = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32))
    return cv2.remap(patch, gx + field[..., 0], gy + field[..., 1], cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT)


def flow_refine(patch, src):
    """Non-rigid snap of the repaint onto the guide (ChatGPT sometimes drifts objects by 20-60 px inside a window): dense DIS optical flow guide ->
    repaint at half size, heavily smoothed (only smooth, large-scale drift is corrected; the painted shapes themselves are kept), then remap."""
    h, w = src.shape[:2]
    g = lambda a: cv2.cvtColor(cv2.resize(a, (w // 2, h // 2), interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY)
    dis = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
    fl = dis.calc(g(src), g(patch), None)
    fl = np.stack([cv2.GaussianBlur(fl[..., k], (0, 0), 24) for k in range(2)], axis=2)
    fl = cv2.resize(fl, (w, h)) * 2
    gx, gy = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32))
    return cv2.remap(patch, gx + fl[..., 0], gy + fl[..., 1], cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT)


def trust(patch, guide):
    """Per-pixel trust of an aligned repaint: local normalised correlation of the edge maps (Sobel magnitude, window sigma 18) between the
    repaint and its guide, mapped 0.25 -> 0 ... 0.6 -> 1. Where ChatGPT moved, added or dropped something the repaint is not used (the canvas,
    i.e. the 2x base or a neighbour's repaint, stays), so drifted corners never land as doubled or smeared rocks."""
    def edges(a):
        g = cv2.cvtColor(a.astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
        return cv2.magnitude(cv2.Sobel(g, cv2.CV_32F, 1, 0, ksize=3), cv2.Sobel(g, cv2.CV_32F, 0, 1, ksize=3))
    a, b = edges(patch), edges(guide)
    bl = lambda x: cv2.GaussianBlur(x, (0, 0), 18)
    ma, mb = bl(a), bl(b)
    cov = bl(a * b) - ma * mb
    va, vb = bl(a * a) - ma * ma, bl(b * b) - mb * mb
    ncc = cov / np.sqrt(np.maximum(va * vb, 1e-3))
    flat = (vb < 30) & (va < 30)                     # plain sand / water on both sides: nothing to disagree about
    t = np.clip((ncc - TRUST_LO) / (TRUST_HI - TRUST_LO), 0, 1)
    t[flat] = 1
    return cv2.GaussianBlur(t, (0, 0), 8)


def check(j, i):
    """Layout check of a repaint against its guide: ECC correlation after alignment + overlap of the dark outline masks (dilated 6 px). A repaint
    that redrew the layout (ChatGPT once painted the pilot composition instead of the window) shows cc < 0.9 or a low outline overlap."""
    guide = np.asarray(Image.open(os.path.join(HI, 'guide-r%dc%d.png' % (j, i))).convert('RGB'), np.float32)
    raw = np.asarray(Image.open(os.path.join(HI, 'win-r%dc%d.png' % (j, i))).convert('RGB'), np.float32)
    patch, cc = align(raw, guide)
    ink = lambda a: cv2.dilate(((a.max(axis=2) < 90)).astype(np.uint8), np.ones((13, 13), np.uint8)) > 0
    gi, pi = ink(guide), (patch.max(axis=2) < 110)
    cover = (gi & pi).sum() / max(1, pi.sum())          # share of the repaint's dark lines that lie on the guide's (dilated) outlines
    tr = float(trust(patch, guide).mean())
    ok = cover >= 0.75 and tr >= 0.4 and cc >= 0.8   # trust-weighted compositing keeps the canvas where the repaint drifted   # parts with low trust (moved / dropped objects) keep the canvas in build()
    print('r%dc%d  ECC %.3f  outline overlap %.2f  trust %.2f  %s' % (j, i, cc, cover, tr, 'OK' if ok else 'CHECK / REJECT'))
    return cc, cover


def build():
    base = Image.open(BASE40).convert('RGB')
    canvas = np.asarray(base.resize((W40 * S, H40 * S), Image.LANCZOS), np.float32)
    xs, ys = grid()
    h, w = WH * S, WW * S
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)).astype(np.float32)
    band = np.clip(1 - d / COLOR_BAND, 0, 1)[..., None]
    m = np.zeros((h, w), np.float32); m[FEATHER:h - FEATHER, FEATHER:w - FEATHER] = 1
    m = cv2.GaussianBlur(m, (0, 0), FEATHER / 2.5)[..., None]
    n = 0
    for j, y in enumerate(ys):
        for i, x in enumerate(xs):
            p = os.path.join(HI, 'win-r%dc%d.png' % (j, i))
            if not os.path.exists(p): continue
            X, Y = x * S, y * S
            ref = canvas[Y:Y + h, X:X + w].copy()
            guide = np.asarray(base.crop((x, y, x + WW, y + WH)).resize((w, h), Image.LANCZOS), np.float32)
            patch, cc = align(np.asarray(Image.open(p).convert('RGB'), np.float32), guide)
            patch = patch + (cv2.GaussianBlur(ref, (0, 0), 40) - cv2.GaussianBlur(patch, (0, 0), 40)) * band
            mm = m * trust(patch, guide)[..., None]
            canvas[Y:Y + h, X:X + w] = patch * mm + ref * (1 - mm)
            n += 1
            print('window r%dc%d  ECC %.3f' % (j, i, cc))
    # extra fix windows (EXTRA, composited last, same alignment / trust rules): ChatGPT-requested local repaints off the grid
    for name, x, y in EXTRA:
        p = os.path.join(HI, 'win-%s.png' % name)
        if not os.path.exists(p): continue
        X, Y = x * S, y * S
        ref = canvas[Y:Y + h, X:X + w].copy()
        guide = np.asarray(base.crop((x, y, x + WW, y + WH)).resize((w, h), Image.LANCZOS), np.float32)
        patch, cc = align(np.asarray(Image.open(p).convert('RGB'), np.float32), guide)
        patch = patch + (cv2.GaussianBlur(ref, (0, 0), 40) - cv2.GaussianBlur(patch, (0, 0), 40)) * band
        mm = m * trust(patch, guide)[..., None]
        canvas[Y:Y + h, X:X + w] = patch * mm + ref * (1 - mm)
        print('extra %s  ECC %.3f' % (name, cc))
    img = Image.fromarray(np.clip(canvas + 0.5, 0, 255).astype(np.uint8))
    cw, chh = img.width // CH_C, img.height // CH_R
    for r in range(CH_R):
        for c in range(CH_C):
            # 13/12 split: chunk columns 0-4 (tiles 0-89) = Beach 1, 5-7 (tiles 90-143) = Beach 2 (Tools/split-sunshore-beach.py)
            n, cc = (1, c) if c < SPLIT_C else (2, c - SPLIT_C + 3)   # Beach 2 c0-c2 = the west extension (Tools/build-sunshore-beach2-west.py)
            img.crop((c * cw, r * chh, (c + 1) * cw, (r + 1) * chh)).save('%s%d-ground-r%dc%d.png' % (OUT, n, r, cc), optimize=True)
    sx = SPLIT_C * cw
    img.crop((0, 0, sx, img.height)).resize((540, 576), Image.LANCZOS).save(OUT + '1-ground-minimap.png', optimize=True)
    # Beach 2 minimap: Tools/build-sunshore-beach2-west.py minimap (it also holds the west extension)
    img.resize((W40, H40), Image.LANCZOS).save(JOINED40)
    img.resize((2880, 1920), Image.LANCZOS).save(os.path.join(HI, 'overview-hires.jpg'), quality=88)
    print('%d repainted windows; chunks %d x %d of %d x %d' % (n, CH_C, CH_R, cw, chh))


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else ''
    if cmd == 'windows': windows()
    elif cmd == 'install': install(int(sys.argv[2]), int(sys.argv[3]), sys.argv[4])
    elif cmd == 'build': build()
    elif cmd == 'guide-extra': guide_extra(sys.argv[2])
    elif cmd == 'check': check(int(sys.argv[2]), int(sys.argv[3]))
    else: print(__doc__)
