"""Shared helpers for the Astral Kin Warrior idle-down V1.3 layers (16/12/2026).
Key a ChatGPT #00FF00 image, and map any ChatGPT edit of the approved V1.3 raw image into the game idle frame (372 x 401, feet centre
x 186, sole row 400 = Sprites/astral-kin/warrior-lion.png frame) with the SAME transform that made warrior-lion-idle-v11.png from the raw.
Edits that ChatGPT re-frames are registered back onto the raw first (translation + scale search on a region the edit kept)."""
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = 'D:/zenoniaClone/'
V11 = ROOT + 'Assets/ArtLibrary/classes/warrior/astral-kin-v11/'
RAW = V11 + 'warrior-lion-idle-v11-raw.png'
FRAME_W, FRAME_H = 372, 401
# the approved whole figure the layers are cut for, and its fit into the game frame (world-integration-hero-redraw-key-fit.py result)
FIT = dict(w=297, h=400, x=2)


def use_version(raw_path, w, h, x):
    """Switch the approved source (e.g. V2.3: raw-v23, 298 x 400 at x 2)."""
    global RAW
    RAW = raw_path
    FIT.update(w=w, h=h, x=x)
    _cache.clear()


_cache = {}


def key(path, thr=60):
    """RGBA float image from a #00FF00 key image: border-connected green -> transparent, 2 px soft rim, green despill."""
    im = np.asarray(Image.open(path).convert('RGB')).astype(float)
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    gd = g - np.maximum(r, b)
    lab, _ = ndimage.label(gd > thr)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))
    # enclosed green pockets (between arm and body) are key too when they are pure key colour
    bg |= (gd > 150)
    alpha = np.where(bg, 0.0, 1.0)
    rim = ndimage.binary_dilation(bg, iterations=2) & ~bg
    alpha[rim] = np.minimum(alpha[rim], np.clip(1 - (gd[rim] - 15) / 120.0, 0, 1))
    rgb = im.copy()
    sp = (alpha > 0) & (gd > 0)
    rgb[..., 1][sp] = np.maximum(r, b)[sp]
    return np.dstack([rgb, alpha * 255]).clip(0, 255)


def raw_transform():
    """(bbox in raw px, scale, paste x, paste y) of the approved V1.3 raw -> game frame, as world-integration-hero-redraw-key-fit made it."""
    if RAW in _cache:
        return _cache[RAW]
    a = key(RAW)
    m = a[..., 3] > 40
    ys, xs = np.where(m)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    w, h = FIT['w'], FIT['h']
    _cache[RAW] = (box, (w / (box[2] - box[0]), h / (box[3] - box[1])), FIT['x'], FRAME_H - h)
    return _cache[RAW]


def to_frame(rgba, box=None, shift=(0.0, 0.0), scale=1.0):
    """Map a keyed image in RAW pixel space (after optional registration shift / scale about the raw origin) into the game frame."""
    rbox, (sx, sy), px, py = raw_transform()
    img = Image.fromarray(rgba.astype(np.uint8), 'RGBA')
    if scale != 1.0 or shift != (0.0, 0.0):
        # inverse affine: raw = (src - shift) / scale  ->  src = raw*scale + shift
        img = img.transform(img.size, Image.AFFINE, (scale, 0, shift[0], 0, scale, shift[1]), resample=Image.BICUBIC)
    crop = img.crop(rbox)
    W, H = round(crop.width * sx), round(crop.height * sy)
    crop = crop.resize((W, H), Image.LANCZOS)
    out = Image.new('RGBA', (FRAME_W, FRAME_H), (0, 0, 0, 0))
    out.alpha_composite(crop, (px, py))
    return out


def register(src_rgba, ref_rgba, region, search=12, scales=(0.98, 0.99, 1.0, 1.01, 1.02)):
    """Find (dx, dy, scale) so that src(raw*scale + d) matches ref(raw) on region (x0, y0, x1, y1) in raw px (opaque pixels only)."""
    x0, y0, x1, y1 = region
    ref = ref_rgba[y0:y1, x0:x1]
    rm = ref[..., 3] > 200
    best = None
    src_img = Image.fromarray(src_rgba.astype(np.uint8), 'RGBA')
    for s in scales:
        for dy in range(-search, search + 1, 2):
            for dx in range(-search, search + 1, 2):
                t = np.asarray(src_img.transform(src_img.size, Image.AFFINE, (s, 0, dx, 0, s, dy))).astype(float)[y0:y1, x0:x1]
                m = rm & (t[..., 3] > 200)
                if m.sum() < 0.6 * rm.sum():
                    continue
                d = np.abs(t[..., :3] - ref[..., :3]).sum(2)[m].mean()
                if best is None or d < best[0]:
                    best = (d, dx, dy, s)
    d, bx, by, bs = best
    for dy in range(by - 2, by + 3):  # 1 px refine
        for dx in range(bx - 2, bx + 3):
            t = np.asarray(src_img.transform(src_img.size, Image.AFFINE, (bs, 0, dx, 0, bs, dy))).astype(float)[y0:y1, x0:x1]
            m = rm & (t[..., 3] > 200)
            if m.sum() < 0.6 * rm.sum():
                continue
            e = np.abs(t[..., :3] - ref[..., :3]).sum(2)[m].mean()
            if e < best[0]:
                best = (e, dx, dy, bs)
    return best


def register_cv(src_rgba, ref_rgba, region, scales=None):
    """Coarse-to-fine registration for an edit ChatGPT returned at another canvas size: finds k, (ox, oy) with
    ref(x, y) ~ src(k * x + ox, k * y + oy) on region (ref px) by normalised template matching of the composited-on-grey images."""
    import cv2
    def grey(a):
        al = a[..., 3:4] / 255.0
        return (a[..., :3] * al + 128 * (1 - al)).mean(2).astype(np.float32)
    x0, y0, x1, y1 = region
    tpl = grey(ref_rgba)[y0:y1, x0:x1]
    g = grey(src_rgba)
    best = None
    for k in (scales if scales is not None else np.arange(0.80, 1.201, 0.005)):
        # src scaled by 1/k is in ref scale
        h, w = int(round(g.shape[0] / k)), int(round(g.shape[1] / k))
        gs = cv2.resize(g, (w, h), interpolation=cv2.INTER_AREA)
        if gs.shape[0] < tpl.shape[0] or gs.shape[1] < tpl.shape[1]:
            continue
        res = cv2.matchTemplate(gs, tpl, cv2.TM_CCOEFF_NORMED)
        _, mv, _, ml = cv2.minMaxLoc(res)
        if best is None or mv > best[0]:
            best = (mv, k, ml)
    mv, k, (mx, my) = best
    # template top-left (x0, y0) in ref sits at (mx, my) in src/k  ->  src = k * (ref - (x0, y0) + (mx, my))
    return mv, k, k * (mx - x0), k * (my - y0)


def warp_to(src_rgba, k, ox, oy, size):
    """Resample src into ref space: out(x, y) = src(k*x + ox, k*y + oy)."""
    img = Image.fromarray(src_rgba.astype(np.uint8), 'RGBA')
    return np.asarray(img.transform(size, Image.AFFINE, (k, 0, ox, 0, k, oy), resample=Image.BICUBIC)).astype(float)


def frame_from_src(src_rgba, k=1.0, ox=0.0, oy=0.0, headroom=0):
    """Game idle frame (372 x 401 + headroom rows on top; frame row y sits at y + headroom) from an image in 'src' space where
    src = k * raw + (ox, oy) (raw = the approved V1.3 raw). LANCZOS downscale first, then a sub-pixel bicubic shift."""
    box, (sx, sy), px, py = raw_transform()
    s = sx / k                                     # src px -> frame px (sx ~ sy)
    img = Image.fromarray(src_rgba.astype(np.uint8), 'RGBA')
    small = img.resize((round(img.width * s), round(img.height * sy / k)), Image.LANCZOS)
    rs_x, rs_y = small.width / img.width, small.height / img.height
    # frame fx <- raw rx = box0 + (fx - px)/sx <- src = k*rx + ox <- small = src*rs
    a = k / sx * rs_x; c = (k * (box[0] - px / sx) + ox) * rs_x
    e = k / sy * rs_y; f = (k * (box[1] - (py + headroom) / sy) + oy) * rs_y
    return small.transform((FRAME_W, FRAME_H + headroom), Image.AFFINE, (a, 0, c, 0, e, f), resample=Image.BICUBIC)


# Style V2.3 (16/12/2026, user: reference game style instead of tong-mau): set AK_IDLE_SRC=v23 to cut layers for the approved V2.3
import os as _os
if _os.environ.get('AK_IDLE_SRC') == 'v23':
    V11 = ROOT + 'Assets/ArtLibrary/classes/warrior/astral-kin-v20/'
    use_version(V11 + 'warrior-lion-idle-v23-r1-raw.png', 298, 400, 2)
APPROVED = (V11 + 'warrior-lion-idle-v23-r1.png') if _os.environ.get('AK_IDLE_SRC') == 'v23' else (V11 + 'warrior-lion-idle-v11.png')
