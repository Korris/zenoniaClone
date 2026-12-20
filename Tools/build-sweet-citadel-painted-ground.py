"""Sweet Citadel map 1 painted ground (map rules 33-35: the ground is ONE ChatGPT painting, repainted window by window).

The curved ground from Tools/build-sweet-citadel-ground.py build is the paint
guide: every road / field / river / border sits on its layout tile there. ChatGPT repaints it in 4 x 5 overlapping windows of 36 x 24 tiles
(2304 x 1536 canvas px; ChatGPT paints 1536 x 1024 = the concept V3.0 scale, hero ~95 px, x1.5 back to 64 px / tile), row-major. Each window
input already carries the REAL painting of the approved neighbours in the overlap (8 tiles across, 6 down), so the new window continues it; the
join is a min-cut seam through the overlap + 6 px feather (method of Tools/build-sunshore-vivid-chunks.py). Each output is ECC-aligned
(affine, bounded) onto its input before stitching.

Files: Assets/ArtLibrary/sweet-citadel/ground-v3-painted/  window-<k>.png (sent to ChatGPT), chunk-<k>-chatgpt-<n>.png (outputs),
       approved.json, joined-7680.png, review/ (stitched preview, seam strips, river check, cache/)
Usage:
  python Tools/build-sweet-citadel-painted-ground.py window <k>          k = r<row>c<col>, row 0-4, col 0-3
  python Tools/build-sweet-citadel-painted-ground.py approve <k> <png>   (png inside the folder above) -> stitch + seam report
  python Tools/build-sweet-citadel-painted-ground.py stitch
  python Tools/build-sweet-citadel-painted-ground.py check             river / border vs rows.txt per tile + flood fill of rows
  python Tools/build-sweet-citadel-painted-ground.py install           joined -> Sprites/village/tiles/sweet-citadel1-ground-r{0-3}c{0-4}.png + minimap
"""
import json, os, sys
from collections import deque
import numpy as np
import cv2
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(REPO, 'Assets/ArtLibrary/sweet-citadel/ground-v3-painted')
REVIEW = os.path.join(DIR, 'review')
APPROVED = os.path.join(DIR, 'approved.json')
JOINED = os.path.join(DIR, 'joined-7680.png')
TILES = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles')
ROWS = os.path.join(REPO, 'Tools/data/sweet-citadel1/rows.txt')
T = 64
CW, CH = 120 * T, 96 * T
WT, HT = 36, 24                     # window in tiles
COLS = [0, 28, 56, 84]              # window x0 in tiles (overlap 8)
RWS = [0, 18, 36, 54, 72]           # window y0 in tiles (overlap 6)
ORDER = ['r%dc%d' % (r, c) for r in range(len(RWS)) for c in range(len(COLS))]
WIN = {'r%dc%d' % (r, c): (COLS[c] * T, RWS[r] * T, (COLS[c] + WT) * T, (RWS[r] + HT) * T) for r in range(len(RWS)) for c in range(len(COLS))}
OVX, OVY = 8 * T, 6 * T
FEATHER = 6
# windows whose ECC locks onto the wrong period of a repeating pattern (checker): keep the painting where ChatGPT put it
NO_ALIGN = set()
LAYOUT = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel/sweet-citadel-1-layout.json')))


def save(a, p, q=None):
    im = Image.fromarray(np.clip(a + 0.5, 0, 255).astype(np.uint8))
    im.save(p, quality=q) if q else im.save(p)


def approved():
    return json.load(open(APPROVED)) if os.path.exists(APPROVED) else {}


def base_canvas():
    c = np.zeros((CH, CW, 3), np.uint8)
    for r in range(4):
        for k in range(5):
            c[r * 1536:(r + 1) * 1536, k * 1536:(k + 1) * 1536] = np.asarray(Image.open(os.path.join(TILES, 'sweet-citadel1-ground-r%dc%d.png' % (r, k))).convert('RGB'))
    return c


def aligned_chunk(k, png, ref):
    x0, y0, x1, y1 = WIN[k]; w, h = x1 - x0, y1 - y0
    a = np.asarray(Image.open(png).convert('RGB').resize((w, h), Image.LANCZOS), np.float32)
    f = 0.25
    g1 = cv2.cvtColor(cv2.resize(ref.astype(np.uint8), None, fx=f, fy=f, interpolation=cv2.INTER_AREA), cv2.COLOR_RGB2GRAY).astype(np.float32)
    g2 = cv2.cvtColor(cv2.resize(np.clip(a, 0, 255).astype(np.uint8), None, fx=f, fy=f, interpolation=cv2.INTER_AREA), cv2.COLOR_RGB2GRAY).astype(np.float32)
    g1 = cv2.GaussianBlur(g1, (0, 0), 3); g2 = cv2.GaussianBlur(g2, (0, 0), 3)
    if k in NO_ALIGN:
        print('  %s: alignment off (NO_ALIGN)' % k); return checker_snap(k, a)
    crit = (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6)
    M2 = np.eye(2, 3, dtype=np.float32); cc = 0
    try:      # translation first (robust on flat grass), then affine from there; out-of-bounds affine falls back to the translation
        cc, Mt = cv2.findTransformECC(g1, g2, np.eye(2, 3, dtype=np.float32), cv2.MOTION_TRANSLATION, crit, None, 5)
        Mt2 = Mt.copy(); Mt2[:, 2] /= f
        if np.abs(Mt2[:, 2]).max() <= 100: M2 = Mt2
        else: print('  translation out of bounds:', np.round(Mt2, 2).tolist()); Mt = np.eye(2, 3, dtype=np.float32)
        cc2, Ma = cv2.findTransformECC(g1, g2, Mt.copy(), cv2.MOTION_AFFINE, crit, None, 5)
        Ma2 = Ma.copy(); Ma2[:, 2] /= f
        if np.abs(Ma2[:, :2] - np.eye(2)).max() <= 0.05 and np.abs(Ma2[:, 2]).max() <= 100: M2, cc = Ma2, cc2
        else: print('  affine out of bounds, translation kept:', np.round(Ma2, 3).tolist())
    except cv2.error as e:
        print('  ECC failed (%s)' % e)
    print('  %s ECC cc %.3f affine %s' % (k, cc, np.round(M2, 3).tolist()))
    if cc < 0.5:      # repeating checker / flat grass: ECC locks onto a wrong period; trust ChatGPT's placement (+ checker snap)
        print('  %s low ECC correlation: identity' % k); M2 = np.eye(2, 3, dtype=np.float32)
    return checker_snap(k, cv2.warpAffine(a, M2, (w, h), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT))


_CHK = []


def checker_mask():
    """Pixels whose layout material is the biscuit checker (Tools/build-sweet-citadel-ground.py material map), eroded 1 tile."""
    if not _CHK:
        import importlib.util
        spec = importlib.util.spec_from_file_location('scg', os.path.join(REPO, 'Tools/build-sweet-citadel-ground.py'))
        mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
        m, _ = mod.material_map()
        for y in range(len(m)):
            x, half = LAYOUT['riverQuarterRows'][4*y+2]
            m[y, :round(x+half)] = 'river'
        t = cv2.erode((m == 'checker').astype(np.uint8), np.ones((3, 3), np.uint8))
        _CHK.append(cv2.resize(t.astype(np.float32), (CW, CH), interpolation=cv2.INTER_NEAREST))
    return _CHK[0]


def checker_snap(k, a):
    """The biscuit checker (1-tile squares) must sit on the global tile grid with one parity ((tx + ty) even = light) and the same square
    size in every window, or two windows' checkers meet half a square apart / with different squares. On the layout's checker zones: search
    a scale (0.80-1.25, ChatGPT paints the squares 1-20 % off) and fold the high-passed luminance onto the 2-tile period, circularly
    correlate with an ideal checker; apply the best scale (about the window centre) + shift. Skipped without a clear checker signal."""
    x0, y0, _, _ = WIN[k]; h, w = a.shape[:2]
    mask = checker_mask()[y0:y0 + h, x0:x0 + w]
    if mask.mean() < 0.08: return a
    lum = cv2.cvtColor(np.clip(a, 0, 255).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
    hp = lum - cv2.GaussianBlur(lum, (0, 0), 48)
    f = 0.5; T2 = int(T * f); P2 = 2 * T2
    hp2 = cv2.resize(hp, None, fx=f, fy=f, interpolation=cv2.INTER_AREA); m2 = cv2.resize(mask, None, fx=f, fy=f, interpolation=cv2.INTER_NEAREST)
    h2, w2 = hp2.shape; cx, cy = w2 / 2, h2 / 2
    yy, xx = np.mgrid[0:h2, 0:w2]; iy = (yy + int(y0 * f)) % P2; ix = (xx + int(x0 * f)) % P2
    u = np.arange(P2)
    tmpl = np.where(((u[:, None] // T2) + (u[None, :] // T2)) % 2 == 0, 1.0, -1.0).astype(np.float32)   # light where (tx + ty) even
    Ft = np.conj(np.fft.fft2(tmpl))
    best = None
    for sc_ in np.arange(0.78, 1.251, 0.01):
        M = np.float32([[sc_, 0, (1 - sc_) * cx], [0, sc_, (1 - sc_) * cy]])
        wv = cv2.warpAffine(hp2, M, (w2, h2), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT) * m2
        acc = np.zeros((P2, P2), np.float32); np.add.at(acc, (iy, ix), wv)
        sc = np.real(np.fft.ifft2(np.fft.fft2(acc) * Ft))
        if best is None or sc.max() > best[0]:
            dy, dx = np.unravel_index(np.argmax(sc), sc.shape)
            best = (sc.max(), sc_, dx, dy, sc.max() / (np.abs(sc).mean() + 1e-6))
    _, s_, dx, dy, strength = best
    dy = dy - P2 if dy > P2 // 2 else dy; dx = dx - P2 if dx > P2 // 2 else dx
    dx, dy = dx / f, dy / f
    if strength < 2.2:
        print('  %s checker snap skipped (strength %.2f, scale %.2f)' % (k, strength, s_)); return a
    print('  %s checker snap: scale %.2f shift %d,%d px (strength %.2f)' % (k, s_, -dx, -dy, strength))
    CX, CY = w / 2, h / 2
    M = np.float32([[s_, 0, (1 - s_) * CX - dx], [0, s_, (1 - s_) * CY - dy]])
    snap = cv2.warpAffine(a, M, (w, h), flags=cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT)
    # Only the CHECKER pixels take the snapped version; roads, clearings, grass and river stay exactly where ChatGPT painted them
    # (snapping the whole chunk moved roads 1-2 tiles off their layout tiles). Checker = local agreement with the global checker template
    # in the snapped image AND (mapped back) in the original, so a road edge never receives snapped checker or vice versa.
    sl = cv2.cvtColor(np.clip(snap, 0, 255).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
    shp = sl - cv2.GaussianBlur(sl, (0, 0), 48)
    gy, gx = np.mgrid[0:h, 0:w]
    tg = np.where((((gy + y0) // T) + ((gx + x0) // T)) % 2 == 0, 1.0, -1.0).astype(np.float32)
    corr = cv2.GaussianBlur(shp * tg, (0, 0), 28)
    ms = np.clip((corr - 4.0) / 6.0, 0, 1)
    mo = cv2.warpAffine(ms, M, (w, h), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    m = cv2.GaussianBlur(np.minimum(ms, mo), (0, 0), 3)
    # Keep both the caramel edge and the chocolate out of the alignment warp.
    centres, widths = np.array(LAYOUT['riverQuarterRows']).T
    east = np.interp((y0 + np.arange(h)) * 4/T, np.arange(len(centres)), centres + widths + 1)
    m *= x0 + np.arange(w) >= east[:, None] * T
    print('  %s snapped checker covers %.0f %% of the window' % (k, 100 * (m > 0.5).mean()))
    m = m[..., None]
    return snap * m + a * (1 - m)


def min_cut(cost, axis):
    c = cost if axis == 0 else cost.T
    n, m = c.shape
    acc = c.copy(); back = np.zeros((n, m), np.int32)
    for i in range(1, n):
        prev = acc[i - 1]
        l = np.r_[np.inf, prev[:-1]]; r = np.r_[prev[1:], np.inf]
        st = np.vstack([l, prev, r]); j = st.argmin(axis=0)
        acc[i] += st[j, np.arange(m)]; back[i] = np.arange(m) + j - 1
    path = np.zeros(n, np.int32); path[-1] = int(acc[-1].argmin())
    for i in range(n - 1, 0, -1): path[i - 1] = back[i, path[i]]
    return path


def compose(chunks):
    canvas = base_canvas(); painted = np.zeros((CH, CW), bool); seams = []
    for k in ORDER:
        if k not in chunks: continue
        x0, y0, x1, y1 = WIN[k]; new = chunks[k]; old = canvas[y0:y1, x0:x1].astype(np.float32); pw = painted[y0:y1, x0:x1]
        h, w = pw.shape
        if pw.mean() > 0.05:     # tone-match the new window to the painting it overlaps (ChatGPT drifts in saturation / value per window)
            o = old[pw]; nn = new[pw]
            g = np.ones(3); b = np.clip(o.mean(0) - nn.mean(0), -12, 12)   # offset only: a gain compounds window after window
            new = new * g + b
            print('  %s tone match gain %s offset %s' % (k, np.round(g, 2).tolist(), np.round(b, 1).tolist()))
        take = np.ones((h, w), bool)
        if pw[:, 0].any() and x0 > 0:
            band = OVX
            cost = cv2.GaussianBlur(np.abs(new[:, :band] - old[:, :band]).sum(2), (0, 0), 1.5)
            cost += np.abs(np.linspace(-1, 1, band))[None, :] ** 4 * 60
            path = min_cut(cost, 0); take &= np.arange(w)[None, :] >= path[:, None]; seams.append((k, 'v', (x0, y0), path))
        if pw[0, :].any() and y0 > 0:
            band = OVY
            cost = cv2.GaussianBlur(np.abs(new[:band] - old[:band]).sum(2), (0, 0), 1.5)
            cost += np.abs(np.linspace(-1, 1, band))[:, None] ** 4 * 60
            path = min_cut(cost, 1); take &= np.arange(h)[:, None] >= path[None, :]; seams.append((k, 'h', (x0, y0), path))
        take |= ~pw
        alpha = cv2.GaussianBlur(take.astype(np.float32), (0, 0), FEATHER / 2.0)
        alpha = np.where(pw, alpha, 1.0)[..., None]
        canvas[y0:y1, x0:x1] = np.clip(new * alpha + old * (1 - alpha) + 0.5, 0, 255).astype(np.uint8)
        painted[y0:y1, x0:x1] = True
    return canvas, painted, seams


def load_chunks(upto=None):
    ap = approved(); out = {}
    cache = os.path.join(REVIEW, 'cache'); os.makedirs(cache, exist_ok=True)
    for k in ORDER:
        if k == upto: break
        if k not in ap: continue
        cp = os.path.join(cache, '%s-%s' % (k, ap[k]))
        if os.path.exists(cp):
            out[k] = np.asarray(Image.open(cp).convert('RGB'), np.float32); continue
        canvas, _, _ = compose(out)
        x0, y0, x1, y1 = WIN[k]
        out[k] = aligned_chunk(k, os.path.join(DIR, ap[k]), canvas[y0:y1, x0:x1].astype(np.float32))
        save(out[k], cp)
    return out


def seam_report(canvas, seams):
    os.makedirs(REVIEW, exist_ok=True)
    cf = canvas
    for k, axis, (x0, y0), path in seams:
        steps, base = [], []
        for i, p in enumerate(path):
            if axis == 'v':
                y, x = y0 + i, x0 + p
                if 3 <= x < CW - 45:
                    steps.append(np.abs(cf[y, x - 3].astype(float) - cf[y, x + 3]).mean()); base.append(np.abs(cf[y, x + 37].astype(float) - cf[y, x + 43]).mean())
            else:
                x, y = x0 + i, y0 + p
                if 3 <= y < CH - 45:
                    steps.append(np.abs(cf[y - 3, x].astype(float) - cf[y + 3, x]).mean()); base.append(np.abs(cf[y + 37, x].astype(float) - cf[y + 43, x]).mean())
        print('  %s %s seam: step %.1f vs baseline %.1f (ratio %.2f)' % (k, axis, np.mean(steps), np.mean(base), np.mean(steps) / max(np.mean(base), 1e-3)))
        # strip of the seam (natural orientation, 300 px across, 1:1)
        if axis == 'v':
            c = int(np.median(path)); xa = int(np.clip(x0 + c - 150, 0, CW - 300))
            strip = canvas[y0:y0 + len(path), xa:xa + 300]
        else:
            c = int(np.median(path)); ya = int(np.clip(y0 + c - 150, 0, CH - 300))
            strip = canvas[ya:ya + 300, x0:x0 + len(path)]
        Image.fromarray(strip).save(os.path.join(REVIEW, 'seam-%s-%s.jpg' % (k, axis)), quality=88)


def cmd_window(k):
    chunks = load_chunks(upto=k)
    canvas, painted, _ = compose(chunks)
    x0, y0, x1, y1 = WIN[k]
    win = canvas[y0:y1, x0:x1].copy()
    # the not-yet-painted part is only a colour layout: blur away the code textures (giant cobbles, 2-tile checker) so ChatGPT paints
    # its own detail at the approved scale instead of copying them (r0c2 / r1c0 / r1c1 copied the guide texture scale)
    pw = painted[y0:y1, x0:x1]
    if (~pw).any():
        blur = cv2.GaussianBlur(win, (0, 0), 26)
        m = cv2.GaussianBlur((~pw).astype(np.float32), (0, 0), 6)[..., None]
        win = np.clip(win * (1 - m) + blur * m + 0.5, 0, 255).astype(np.uint8)
    Image.fromarray(win).resize((1536, 1024), Image.LANCZOS).save(os.path.join(DIR, 'window-%s.png' % k))
    print('window', k, 'tiles x %d-%d y %d-%d, painted part %.0f %%' % (x0 // T, x1 // T - 1, y0 // T, y1 // T - 1, 100 * painted[y0:y1, x0:x1].mean()))


def grade_checker(canvas):
    """ChatGPT painted the biscuit checker far more saturated / orange than concept V3.0 (concept dark (212,167,102), light (252,201,156)).
    On the layout's checker zones and checker-coloured pixels only (orange / cream, not the pink-peach roads, not grass): measure our dark /
    light square colours, then shift every pixel by the concept-minus-ours difference interpolated on its luminance (texture kept)."""
    cd = np.array([212, 167, 102], np.float32); cl = np.array([252, 201, 156], np.float32)
    zone = cv2.GaussianBlur(cv2.dilate(checker_mask(), np.ones((129, 129), np.uint8)), (0, 0), 16)   # whole zone incl. the 1-tile rim the snap mask erodes
    a = canvas.astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    col = np.clip((175 - b) / 35, 0, 1) * np.clip((r - g - 8) / 20, 0, 1)
    w = zone * col
    sel = w > 0.8
    lum = a.mean(2)
    px = a[sel]; lm = lum[sel]; med = np.median(lm)
    od = px[lm < med].mean(0); ol = px[lm >= med].mean(0)
    ld, ll = od.mean(), ol.mean()
    t = np.clip((lum - ld) / max(ll - ld, 1), 0, 1)[..., None]
    shift = (cd - od) + t * ((cl - ol) - (cd - od))
    print('  checker grade: ours dark %s light %s -> concept' % (od.round().tolist(), ol.round().tolist()))
    return np.clip(a + 0.65 * shift * w[..., None] + 0.5, 0, 255).astype(np.uint8)


def cmd_stitch():
    chunks = load_chunks()
    canvas, painted, seams = compose(chunks)
    canvas = grade_checker(canvas)
    Image.fromarray(canvas).save(JOINED)
    os.makedirs(REVIEW, exist_ok=True)
    Image.fromarray(canvas).resize((1920, 1536), Image.LANCZOS).save(os.path.join(REVIEW, 'stitched-preview.jpg'), quality=88)
    print('joined', JOINED, 'painted %.0f %%' % (100 * painted.mean()))
    seam_report(canvas, seams)


def rows():
    return [l.strip() for l in open(ROWS) if l.strip()]


def cmd_check():
    """Chocolate (dark brown) fraction per tile vs the rows: water tiles must read as chocolate, walkable tiles must not. Also flood fill."""
    R = rows(); H, W = len(R), len(R[0])
    a = np.asarray(Image.open(JOINED).convert('RGB')).astype(np.int16)
    hsv = cv2.cvtColor(a.astype(np.uint8), cv2.COLOR_RGB2HSV)
    choc = (hsv[..., 2] < 120) & (hsv[..., 0] < 25) & (hsv[..., 1] > 70)
    frac = choc.reshape(H, T, W, T).mean(axis=(1, 3))
    bad_w, bad_g = [], []
    decks = {(x,y) for a,b,c,d in LAYOUT['bridges'] for y in range(b,d+1) for x in range(a,c+1)}
    for y in range(H):
        for x in range(W):
            if R[y][x] == 'w' and frac[y, x] < 0.35: bad_w.append((x, y, round(float(frac[y, x]), 2)))
            if R[y][x] == 'g' and (x,y) not in decks and frac[y, x] > 0.30: bad_g.append((x, y, round(float(frac[y, x]), 2)))
    print('water tiles not chocolate (<35 %%): %d %s' % (len(bad_w), bad_w[:20]))
    print('walkable tiles reading as chocolate (>30 %%): %d %s' % (len(bad_g), bad_g[:40]))
    # flood fill of the rows from the spawn
    seen = {tuple(LAYOUT['spawn'])}; q = deque(seen)
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < W and 0 <= ny < H and R[ny][nx] == 'g' and (nx, ny) not in seen: seen.add((nx, ny)); q.append((nx, ny))
    walk = sum(r.count('g') for r in R)
    print('flood fill: walkable %d, reachable %d, unreachable %d' % (walk, len(seen), walk - len(seen)))
    # overlay: rows blocked = red tint, water = blue outline, bad tiles = yellow
    ov = a.astype(np.float32).copy()
    for y in range(H):
        for x in range(W):
            if R[y][x] == 'R': ov[y * T:(y + 1) * T, x * T:(x + 1) * T] = ov[y * T:(y + 1) * T, x * T:(x + 1) * T] * 0.6 + np.array([255, 0, 0]) * 0.4
            elif R[y][x] == 'w': ov[y * T:(y + 1) * T, x * T:(x + 1) * T] = ov[y * T:(y + 1) * T, x * T:(x + 1) * T] * 0.75 + np.array([0, 80, 255]) * 0.25
    for x, y, _ in bad_w + bad_g: cv2.rectangle(ov, (x * T + 3, y * T + 3), (x * T + T - 4, y * T + T - 4), (255, 255, 0), 6)
    Image.fromarray(np.clip(ov, 0, 255).astype(np.uint8)).resize((1920, 1536), Image.LANCZOS).save(os.path.join(REVIEW, 'rows-overlay.jpg'), quality=85)
    print('overlay ->', os.path.join(REVIEW, 'rows-overlay.jpg'))


def cmd_install():
    img = Image.open(JOINED).convert('RGB')
    assert img.size == (CW, CH)
    for r in range(4):
        for c in range(5):
            img.crop((c * 1536, r * 1536, (c + 1) * 1536, (r + 1) * 1536)).save(os.path.join(TILES, 'sweet-citadel1-ground-r%dc%d.png' % (r, c)), optimize=True)
    img.resize((600, 480), Image.LANCZOS).save(os.path.join(TILES, 'sweet-citadel1-ground-minimap.png'))
    print('installed ->', TILES)


def main():
    cmd = sys.argv[1]
    os.makedirs(REVIEW, exist_ok=True)
    if cmd == 'window': cmd_window(sys.argv[2])
    elif cmd == 'approve':
        ap = approved(); ap[sys.argv[2]] = os.path.basename(sys.argv[3]); json.dump(ap, open(APPROVED, 'w'), indent=1); cmd_stitch()
    elif cmd == 'stitch': cmd_stitch()
    elif cmd == 'check': cmd_check()
    elif cmd == 'install': cmd_install()
    else: raise SystemExit(__doc__)


if __name__ == '__main__':
    main()
