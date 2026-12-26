"""BM01 Arcane Cleave "cách 3" textures: cut the ChatGPT sheets (docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/sprites/
bm01-mesh-strips-chatgpt.png, bm01-mesh-star-glow-chatgpt.png; painted on pure black) into the textures BattlemageArcaneCleaveMeshFx loads
from Assets/Resources/Sprites/classes/wizard/skills/astral-kin/arcane-cleave/mesh/:
  strips sheet (1536x1024, 3 bands): t01-energy-flow (top band, made seamless along x by a cross-fade of its two ends),
                                      t02-edge-mask (middle band), t06-energy-wisp (bottom band)
  star / glow sheet (1024x1024):      t04-celestial-star (left half), t05-soft-glow (right half), each trimmed to a square round its content
Bands are found automatically: rows whose brightest pixel passes a threshold, grouped with small gaps closed.
  T01 R3 (flow-r3, bm01-t01-energy-flow-r3-chatgpt.png): replaces t01-energy-flow (one band, seamless, 1536x256)
  T08 BodyClean (bodyclean, bm01-t08-body-clean-chatgpt.png): plan C body, keyed + placed on A's canvas -> vfx-crescent-body-clean.png
Usage: python Tools/cut-battlemage-arcane-cleave-mesh-textures.py strips|starglow|flow-r3|bodyclean <sheet.png>
"""
import os, sys
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Resources', 'Sprites', 'classes', 'wizard', 'skills', 'astral-kin', 'arcane-cleave', 'mesh')


def bands(lum, thr=12, gap=40):
    rows = np.where(lum.max(axis=1) > thr)[0]
    out, start, last = [], rows[0], rows[0]
    for r in rows[1:]:
        if r - last > gap:
            out.append((start, last + 1)); start = r
        last = r
    out.append((start, last + 1))
    return out


def save(a, name):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'))
    print(name, a.shape)


def strips(path):
    img = np.asarray(Image.open(path).convert('RGB')).astype(np.float32)
    lum = img.max(axis=2)
    b = sorted(bands(lum), key=lambda t: t[0])
    b = [t for t in b if t[1] - t[0] > 20]
    if len(b) < 3:
        raise SystemExit('expected 3 bands, found %s' % b)
    top, mid, bot = b[0], b[1], b[-1]
    pad = 6
    flow = img[max(0, top[0] - pad):top[1] + pad]
    # seamless along x: blend the last `k` columns into the first k, then drop them
    k = 160
    w = flow.shape[1]
    t = np.linspace(0, 1, k)[None, :, None]
    head = flow[:, :k] * t + flow[:, w - k:] * (1 - t)
    flow = np.concatenate([head, flow[:, k:w - k]], axis=1)
    save(flow, 't01-energy-flow')
    save(img[max(0, mid[0] - pad):mid[1] + pad], 't02-edge-mask')
    save(img[max(0, b[2][0] - pad) if len(b) == 3 else max(0, b[2][0] - pad):bot[1] + pad], 't06-energy-wisp')


def flow_r3(path):
    """T01 R3 (pham tan, bm01-t01-energy-flow-r3-chatgpt.png): one band on black -> band rows, seam cross-faded, 1536x256."""
    img = np.asarray(Image.open(path).convert('RGB')).astype(np.float32)
    b = max(bands(img.max(axis=2), thr=30), key=lambda t: t[1] - t[0])
    flow = img[b[0] + 3:b[1] - 3]
    k = 200
    w = flow.shape[1]
    t = np.linspace(0, 1, k)[None, :, None]
    flow = np.concatenate([flow[:, :k] * t + flow[:, w - k:] * (1 - t), flow[:, k:w - k]], axis=1)
    save(np.asarray(Image.fromarray(flow.astype(np.uint8)).resize((1536, 256), Image.LANCZOS)).astype(np.float32), 't01-energy-flow')


def bodyclean(path):
    """T08 BodyClean (pham tan, bm01-t08-body-clean-chatgpt.png, #00FF00 bg): key green out (soft, despilled), then place it on A's
    canvas (vfx-crescent-blade.png scaled to the sheet's height) so its alpha bounding box matches A's: the sprite swipe keeps A's pivot /
    arc numbers. Writes Assets/Resources/.../arcane-cleave/vfx-crescent-body-clean.png (RGBA)."""
    src = np.asarray(Image.open(path).convert('RGB')).astype(np.float32)
    r, g, b = src[..., 0], src[..., 1], src[..., 2]
    spill = g - np.maximum(r, b)                       # > 0 on the green background
    alpha = np.clip(1.0 - spill / 90.0, 0, 1)
    g2 = np.minimum(g, np.maximum(r, b))               # despill the soft edge
    rgba = np.dstack([r, g2, b, alpha * 255])
    art_dir = os.path.join(OUT, '..')
    a_img = Image.open(os.path.join(art_dir, 'vfx-crescent-blade.png')).convert('RGBA')
    k = src.shape[0] / a_img.height
    W, H = round(a_img.width * k), src.shape[0]
    a_al = np.asarray(a_img.resize((W, H), Image.LANCZOS))[..., 3]
    def bbox(al):
        ys, xs = np.where(al > 40)
        return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    ax0, ay0, ax1, ay1 = bbox(a_al)
    cx0, cy0, cx1, cy1 = bbox(alpha * 255)
    piece = Image.fromarray(rgba[cy0:cy1, cx0:cx1].astype(np.uint8), 'RGBA').resize((ax1 - ax0, ay1 - ay0), Image.LANCZOS)
    canvas = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    canvas.paste(piece, (ax0, ay0))
    out = os.path.join(art_dir, 'vfx-crescent-body-clean.png')
    canvas.save(out)
    print('vfx-crescent-body-clean', canvas.size, 'A bbox', (ax0, ay0, ax1, ay1), 'clean bbox', (cx0, cy0, cx1, cy1))


def star_c2(path):
    """T04 C2 (pham tan, bm01-t04-star-c2-chatgpt.png: two framed cells on black, left = main star, right = hit-burst star): each cell
    (white frame lines cut off) trimmed to its star (square, 4 % margin), 256x256 -> t04-celestial-star, t04b-burst-star."""
    full = np.asarray(Image.open(path).convert('RGB')).astype(np.float32)
    h, w, _ = full.shape
    for name, cell in (('t04-celestial-star', full[10:h - 10, 10:w // 2 - 10]), ('t04b-burst-star', full[10:h - 10, w // 2 + 12:w - 10])):
        star_cell(cell, name)


def star_cell(img, name):
    lum = img.max(axis=2)
    ys, xs = np.where(lum > 24)
    cy, cx = (ys.min() + ys.max()) // 2, (xs.min() + xs.max()) // 2
    half = int(max(ys.max() - ys.min(), xs.max() - xs.min()) / 2 * 1.04) + 2
    h, w = lum.shape
    crop = np.zeros((2 * half, 2 * half, 3), np.float32)
    y0, x0 = cy - half, cx - half
    sy0, sx0, sy1, sx1 = max(0, y0), max(0, x0), min(h, cy + half), min(w, cx + half)
    crop[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = img[sy0:sy1, sx0:sx1]
    save(np.asarray(Image.fromarray(crop.astype(np.uint8)).resize((256, 256), Image.LANCZOS)).astype(np.float32), name)


def starglow(path):
    img = np.asarray(Image.open(path).convert('RGB')).astype(np.float32)
    h, w, _ = img.shape
    for name, half in (('t04-celestial-star', img[:, :w // 2]), ('t05-soft-glow', img[:, w // 2:])):
        lum = half.max(axis=2)
        ys, xs = np.where(lum > 10)
        cy, cx = (ys.min() + ys.max()) // 2, (xs.min() + xs.max()) // 2
        r = max(ys.max() - ys.min(), xs.max() - xs.min()) // 2 + 8
        crop = np.zeros((2 * r, 2 * r, 3), np.float32)
        y0, x0 = cy - r, cx - r
        sy0, sx0, sy1, sx1 = max(0, y0), max(0, x0), min(h, cy + r), min(half.shape[1], cx + r)
        crop[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = half[sy0:sy1, sx0:sx1]
        # fade the square's border to black so no hard edge shows on the particle quad
        yy, xx = np.mgrid[0:2 * r, 0:2 * r]
        d = np.sqrt((yy - r + 0.5) ** 2 + (xx - r + 0.5) ** 2) / r
        crop *= np.clip((1.0 - d) / 0.12, 0, 1)[..., None]
        save(np.asarray(Image.fromarray(crop.astype(np.uint8)).resize((256, 256), Image.LANCZOS)).astype(np.float32), name)


if __name__ == '__main__':
    {'strips': strips, 'starglow': starglow, 'flow-r3': flow_r3, 'bodyclean': bodyclean, 'star-c2': star_c2}[sys.argv[1]](sys.argv[2])
