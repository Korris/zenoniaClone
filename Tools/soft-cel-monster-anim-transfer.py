"""Soft Cel V2.0 for every frame of a Beach 1 monster (14/12/2026): the colour language of ChatGPT's approved idle-DOWN repaint
(SoftCel/.../<id>-idle.png row 0) is learned as a smooth per-colour shift and applied to every cell of the live sheets (walk, idle, attack,
blink). Alpha, outline, silhouette and pixel positions are the live ones, so feet line, size, pivots and timing cannot change and the same
colour always maps to the same new colour in every frame (no flicker). Used by Tools/build-soft-cel-demo.py `monster-anims`.
"""
import os
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

N = 33                       # LUT nodes per channel
SIGMA = 0.075                # kernel width in RGB (0-1) for the colour-shift regression
SHEETS = ('%s.png', '%s-idle.png', '%s-attack.png', '%s-idle-blink.png')


def _blur(rgb, r):
    return np.asarray(Image.fromarray((np.clip(rgb, 0, 1) * 255 + .5).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32) / 255


def _pairs(live_row, soft_row, C=384):
    """(live colour, soft colour) samples from the idle-down cells: interior, low-detail pixels only (the repaint is fitted, not pixel-exact)."""
    src, dst = [], []
    for i in range(4):
        a = live_row[:, i * C:(i + 1) * C]
        b = soft_row[:, i * C:(i + 1) * C]
        ok = (a[..., 3] > .99) & (b[..., 3] > .99)
        ok = ndimage.binary_erosion(ok, iterations=6)
        la, lb = _blur(a[..., :3], 2.0), _blur(b[..., :3], 2.0)
        g = np.abs(np.gradient(la.mean(-1))[0]) + np.abs(np.gradient(la.mean(-1))[1])
        ok &= g < 0.03
        src.append(la[ok]); dst.append(lb[ok])
    return np.concatenate(src), np.concatenate(dst)


def build_lut(src, dst):
    """Delta LUT (N^3 x 3): Gaussian kernel regression of (soft - live) over the binned samples, so unseen colours get the shift of their
    nearest seen colours and similar colours shift alike."""
    q = np.clip((src * 15 + .5).astype(int), 0, 15)
    key = q[:, 0] * 256 + q[:, 1] * 16 + q[:, 2]
    cnt = np.bincount(key, minlength=4096).astype(np.float64)
    cen = np.stack([np.bincount(key, src[:, c], 4096) for c in range(3)], -1)
    dlt = np.stack([np.bincount(key, (dst - src)[:, c], 4096) for c in range(3)], -1)
    used = cnt > 3
    cen, dlt, cnt = cen[used] / cnt[used, None], dlt[used] / cnt[used, None], np.sqrt(cnt[used])
    g = np.linspace(0, 1, N)
    nodes = np.stack(np.meshgrid(g, g, g, indexing='ij'), -1).reshape(-1, 3)
    out = np.zeros_like(nodes)
    for s in range(0, len(nodes), 4096):
        d2 = ((nodes[s:s + 4096, None, :] - cen[None]) ** 2).sum(-1)
        w = np.exp(-d2 / (2 * SIGMA ** 2)) * cnt[None]
        ws = w.sum(1, keepdims=True)
        # far from every sample: fade the shift to the global mean shift instead of a random neighbour's
        glob = (dlt * cnt[:, None]).sum(0) / cnt.sum()
        out[s:s + 4096] = (w @ dlt + glob * 1e-3) / (ws + 1e-3)
    return out.reshape(N, N, N, 3)


def apply_lut(rgba, lut, strength=1.0):
    rgb = rgba[..., :3]
    co = (rgb * (N - 1)).reshape(-1, 3).T
    d = np.stack([ndimage.map_coordinates(lut[..., c], co, order=1, mode='nearest') for c in range(3)], -1).reshape(rgb.shape)
    out = rgba.copy()
    out[..., :3] = np.clip(rgb + d * strength, 0, 1)
    return out


def _interior_blur(rgb, mask, r):
    """Blur inside the mask only (normalised), so the outline / background never bleeds into a flat area."""
    m = mask.astype(np.float32)
    num = np.stack([ndimage.gaussian_filter(rgb[..., c] * m, r) for c in range(3)], -1)
    den = ndimage.gaussian_filter(m, r)[..., None]
    return num / np.maximum(den, 1e-4)


# "Monster Soft Cel 65% — Grade Plus V2.0" (ChatGPT 14/12, docs/reference/art-direction/soft-cel-demo/monster-anims-path-verdict-chatgpt.txt):
# fixed per monster, applied on the graded colours, same for every anim / frame. shade = inner shading contrast cut, hi = white highlight cut,
# line = inner line contrast cut, lift = deep shadow lift, sat = saturation x. Specials: Puffle sand grain -30 % / crystal highlight only -10 %;
# Jelly tentacle bands -20 % / dome highlight only -15 %.
GRADE_PLUS = {
    'sunSandyPuffle': dict(shade=.12, hi=.25, line=.12, lift=.06, sat=1.00, grain=.30, crystal_hi=.10),
    # V2.1 (ChatGPT B review: Hermit soft 8.9): highlight -8 % more, shading -6 %, inner lines -5 %; claws / legs (red): highlight -10 % more,
    # deep red +3 %, red saturation -3 % more
    'sunHermitBouncer': dict(shade=.24, hi=.48, line=.23, lift=.09, sat=.98, red_hi=.58, red_lift=.12, red_sat=.95),
    'sunCoralHopper': dict(shade=.08, hi=.18, line=.08, lift=.04, sat=1.00),
    'sunTideJelly': dict(shade=.12, hi=.30, line=.12, lift=.06, sat=1.00, tent_shade=.20, dome_hi=.15),
}


def _cell_yfrac(a, C):
    """Per pixel: 0 at the top of its cell's figure, 1 at its bottom (for the Jelly dome / tentacle split)."""
    yf = np.zeros(a.shape, np.float32)
    for r in range(a.shape[0] // C):
        for c in range(a.shape[1] // C):
            m = a[r * C:(r + 1) * C, c * C:(c + 1) * C] > .5
            ys = np.nonzero(m.any(1))[0]
            if len(ys):
                yy = (np.arange(C, dtype=np.float32) - ys[0]) / max(1, ys[-1] - ys[0])
                yf[r * C:(r + 1) * C, c * C:(c + 1) * C] = np.clip(yy, 0, 1)[:, None]
    return yf


def soften(rgba, p, C=384):
    """Structure pass: inside the figure, pull colours towards an interior-only blurred base (shading / line contrast, highlights),
    lift the deepest shadows. Outer outline (2 px soft rim), black lines, pupils and the pixels around them (eyes, mouth) are kept."""
    if not p:
        return rgba
    rgb, a = rgba[..., :3], rgba[..., 3]
    lum = rgb @ np.array([.299, .587, .114], np.float32)
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
    h = np.zeros_like(lum)
    d = np.maximum(mx - mn, 1e-6)
    r_, g_, b_ = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h = np.where(mx == r_, ((g_ - b_) / d) % 6, np.where(mx == g_, (b_ - r_) / d + 2, (r_ - g_) / d + 4)) * 60
    black = lum < .16
    keep = ndimage.binary_dilation(black, iterations=3) | ~ndimage.binary_erosion(a > .99, iterations=2)
    w = ndimage.gaussian_filter((~keep).astype(np.float32), 1.0) * (~keep)
    base = _interior_blur(rgb, ~keep, 6)
    yf = _cell_yfrac(a, C)
    shade = np.full(lum.shape, p['shade'], np.float32)
    hi = np.full(lum.shape, p['hi'], np.float32)
    if 'tent_shade' in p:   # Jelly: lower part of the figure = tentacles
        t = np.clip((yf - .45) / .15, 0, 1)
        shade = shade * (1 - t) + p['tent_shade'] * t
        hi = p['dome_hi'] * (1 - t) + p['hi'] * t
    if 'crystal_hi' in p:   # Puffle: saturated orange / red facets = crystal
        cr = ((h < 35) | (h > 345)) & (sat > .6)
        hi = np.where(cr, p['crystal_hi'], hi)
        shade = np.where(cr, p['shade'] * .5, shade)
    red = np.zeros(lum.shape, bool)
    lift = np.full(lum.shape, p['lift'], np.float32)
    satm = np.full(lum.shape, p['sat'], np.float32)
    hbase = base
    if 'red_hi' in p:       # Hermit claws / legs
        # gloss blobs are wider than the 6 px base: pull them to the body colour around them (blur that skips bright, pale pixels)
        pale = (lum > .62) & (sat < .45)
        hbase = _interior_blur(rgb, ~keep & ~pale, 12)
        bmx, bmn = hbase.max(-1), hbase.min(-1)
        bsat = (bmx - bmn) / np.maximum(bmx, 1e-4)
        red = (hbase[..., 0] > hbase[..., 1] * 1.6) & (hbase[..., 0] > hbase[..., 2] * 1.6) & (bsat > .45) & ~keep
        hi = np.where(red, p['red_hi'], hi)
        lift = np.where(red, p['red_lift'], lift)
        satm = np.where(red, p['red_sat'], satm)
    out = rgb + (base - rgb) * (shade * w)[..., None]
    spec = np.clip((lum - .80) / .12, 0, 1) * np.clip(1 - sat / .3, 0, 1)
    spec = np.where(red, np.clip((lum - .55) / .15, 0, 1), spec)   # claw gloss: pinkish-white streaks on red
    out = out + (hbase - out) * (hi * spec * w)[..., None]
    line = np.clip((.42 - lum) / .2, 0, 1) * ~black
    out = out + (base - out) * (p['line'] * line * w)[..., None]
    if p.get('grain'):      # Puffle: fine sand speckle (radius ~1.5) on the sandy body
        fine = _interior_blur(out, ~keep, 1.6)
        sand = ((h > 30) & (h < 58) & (sat > .15) & (sat < .75) & (lum > .55)).astype(np.float32)
        out = out + (fine - out) * (p['grain'] * sand * w)[..., None]
    dark = 1 - np.clip((lum - .15) / .3, 0, 1)
    out = out + (1 - out) * (lift * dark * w)[..., None]
    l2 = out @ np.array([.299, .587, .114], np.float32)
    out = l2[..., None] + (out - l2[..., None]) * (1 + (satm - 1) * w)[..., None]
    res = rgba.copy()
    res[..., :3] = np.clip(out, 0, 1)
    return res


_LINES = []


def _lines():
    if not _LINES:
        import importlib.util
        spec = importlib.util.spec_from_file_location('softlinemonster', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'soft-line-art-monster-pass.py'))
        mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
        _LINES.append(mod)
    return _LINES[0]


def transfer(res, mid, out_root, strength=1.0, soft='auto', ref=None):
    base = 'Sprites/monsters/sunshore/%s/' % mid
    live_idle = np.asarray(Image.open(os.path.join(res, base + mid + '-idle.png')).convert('RGBA'), np.float32) / 255
    ref = ref or os.path.join(res, 'SoftCel', base + mid + '-idle.png')   # ChatGPT's approved idle-down repaint (row 0)
    soft_idle = np.asarray(Image.open(ref).convert('RGBA'), np.float32) / 255
    src, dst = _pairs(live_idle[:384], soft_idle[:384])
    lut = build_lut(src, dst)
    print('%s: %d samples, mean shift %s' % (mid, len(src), np.round((dst - src).mean(0) * 255, 1)))
    if soft == 'auto':
        soft = GRADE_PLUS.get(mid)
    written = []
    for pat in SHEETS:
        rel = base + pat % mid
        p = os.path.join(res, rel)
        if not os.path.exists(p):
            continue
        rgba = np.asarray(Image.open(p).convert('RGBA'), np.float32) / 255
        new = soften(apply_lut(rgba, lut, strength), soft, rgba.shape[1] // 4)
        new = _lines().line_pass(new, _lines().LINE.get(mid))       # Soft Line Art V2.0 (only monsters listed there)
        new[..., 3] = rgba[..., 3]
        dstp = os.path.join(out_root, rel)
        os.makedirs(os.path.dirname(dstp), exist_ok=True)
        Image.fromarray((new * 255 + .5).astype(np.uint8), 'RGBA').save(dstp, optimize=True)
        written.append(dstp)
    return written
