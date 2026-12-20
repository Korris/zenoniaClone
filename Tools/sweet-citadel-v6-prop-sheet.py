"""Sweet Citadel V6 prop restyle (palette V2.0 + approved sample sweet-citadel-style-sample-v1.png, 16/12/2026).

Props keep their exact sprite size, pivot and silhouette (placement, sorting and collision unchanged): several prop PNGs are laid out
upscaled on a flat key colour sheet (1536 x 1024) that ChatGPT repaints in place; each slot is cut back, aligned to the original
(ECC translation), scaled to the original size and given the ORIGINAL alpha, with edge pixels tinted by the key colour refilled
from the inside.

  python Tools/sweet-citadel-v6-prop-sheet.py make NAME PROP[:SCALE] ...   -> work/NAME-request.png + NAME-layout.json
  python Tools/sweet-citadel-v6-prop-sheet.py apply NAME RESULT.png         -> work/out/<prop>.png + work/NAME-compare.png
  python Tools/sweet-citadel-v6-prop-sheet.py install PROP ...              -> Resources/Sprites/village/props/<prop>.png
                                                                               (original kept in work/orig/)
Work dir: Assets/ArtLibrary/sweet-citadel/props-v6/
"""
import json
import os
import shutil
import sys

import cv2
import numpy as np
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROPS = os.path.join(REPO, 'Assets/Resources/Sprites/village/props')
WORK = os.path.join(REPO, 'Assets/ArtLibrary/sweet-citadel/props-v6')
SW, SH = 1536, 1024
KEY = (0, 255, 255)          # cyan: no prop of the citadel uses it (blue lollipop: use KEY2)
KEY2 = (255, 0, 255)         # magenta for blue / cyan props
PAD = 40


def orig_path(prop):
    keep = os.path.join(WORK, 'orig', prop + '.png')
    return keep if os.path.exists(keep) else os.path.join(PROPS, prop + '.png')


def make(name, specs):
    os.makedirs(WORK, exist_ok=True)
    items = []
    for s in specs:
        prop, _, sc = s.partition(':')
        im = Image.open(orig_path(prop)).convert('RGBA')
        a = np.asarray(im)[..., 3]
        ys, xs = np.nonzero(a > 20)
        im = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))   # only the opaque box goes on the sheet (apply fits onto that box)
        k = float(sc) if sc else 1.0
        items.append((prop, k, im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)))
    key = KEY2 if any('Blue' in p for p, _, _ in items) else KEY
    sheet = Image.new('RGB', (SW, SH), key)
    x, y, rowh, layout = PAD, PAD, 0, []
    for prop, k, im in items:                       # simple shelf packing, left to right
        if x + im.width + PAD > SW:
            x, y, rowh = PAD, y + rowh + PAD, 0
        if y + im.height + PAD > SH:
            sys.exit('sheet full: use fewer props or smaller scales')
        sheet.paste(im, (x, y), im)
        layout.append({'prop': prop, 'scale': k, 'x': x, 'y': y, 'w': im.width, 'h': im.height})
        x += im.width + PAD
        rowh = max(rowh, im.height)
    sheet.save(os.path.join(WORK, name + '-request.png'))
    json.dump({'key': key, 'items': layout}, open(os.path.join(WORK, name + '-layout.json'), 'w'), indent=1)
    print(os.path.join(WORK, name + '-request.png'), [l['prop'] for l in layout])


def apply(name, result):
    lay = json.load(open(os.path.join(WORK, name + '-layout.json')))
    key = np.array(lay['key'], np.float32)
    res = np.asarray(Image.open(result).convert('RGB').resize((SW, SH), Image.LANCZOS)).astype(np.float32)
    os.makedirs(os.path.join(WORK, 'out'), exist_ok=True)
    # ChatGPT often rescales / shifts the objects on the sheet: find each object's own blob and fit its box onto the original's box
    fg = (np.linalg.norm(res - key, axis=2) > 70).astype(np.uint8)
    fg = cv2.morphologyEx(fg, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    n, lab, stats, cent = cv2.connectedComponentsWithStats(fg, 8)
    tiles = []
    for it in lay['items']:
        o = Image.open(orig_path(it['prop'])).convert('RGBA')
        alpha = np.asarray(o)[..., 3]
        ys, xs = np.nonzero(alpha > 20)
        ob = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)                  # original opaque box (sprite px)
        cx, cy = it['x'] + it['w'] / 2, it['y'] + it['h'] / 2
        ex, ey = it['w'] * 0.75, it['h'] * 0.75
        pick = [i for i in range(1, n) if stats[i, cv2.CC_STAT_AREA] > 400 and abs(cent[i][0] - cx) < ex and abs(cent[i][1] - cy) < ey]
        if not pick:
            print(it['prop'], 'NOT FOUND'); continue
        x0 = min(stats[i, 0] for i in pick); y0 = min(stats[i, 1] for i in pick)
        x1 = max(stats[i, 0] + stats[i, 2] for i in pick); y1 = max(stats[i, 1] + stats[i, 3] for i in pick)
        crop = res[y0:y1, x0:x1]
        bw, bh = ob[2] - ob[0], ob[3] - ob[1]
        fit = cv2.resize(crop, (bw, bh), interpolation=cv2.INTER_AREA)
        new = np.zeros((o.height, o.width, 3), np.float32) + key
        new[ob[1]:ob[3], ob[0]:ob[2]] = fit
        sx, sy = (x1 - x0) / (bw * it['scale']), (y1 - y0) / (bh * it['scale'])
        # key-tinted pixels (ChatGPT's anti-aliasing against the background, or a slightly thinner shape) -> refill from the clean inside
        dist = np.linalg.norm(new - key, axis=2)
        bad = ((dist < 80) & (alpha > 0)).astype(np.uint8)
        bad |= ((alpha > 0) & (cv2.erode((alpha > 200).astype(np.uint8), np.ones((3, 3), np.uint8)) == 0)
                & (dist < 150)).astype(np.uint8)
        # key fringe on the rim (4 px inside the silhouette): cyan key -> G,B well above R; magenta key -> R,B well above G
        rim = (alpha > 0) & (cv2.erode((alpha > 20).astype(np.uint8), np.ones((13, 13), np.uint8)) == 0)
        R, G, B = new[..., 0], new[..., 1], new[..., 2]
        tint = ((G + B) / 2 - R > 25) if key[0] < 128 else ((R + B) / 2 - G > 70)
        bad |= (rim & tint).astype(np.uint8)
        # cyan / magenta wash further inside (ChatGPT's object a little thinner than the original silhouette)
        orgb = np.asarray(o)[..., :3].astype(np.float32)
        wash = np.linalg.norm(new - key, axis=2) < 1.2 * np.linalg.norm(new - orgb, axis=2)   # looks more like the key than like the old object
        bad |= ((alpha > 0) & wash).astype(np.uint8)
        rgb = cv2.inpaint(np.clip(new, 0, 255).astype(np.uint8), bad, 4, cv2.INPAINT_TELEA)
        out = np.dstack([rgb, alpha])
        Image.fromarray(out, 'RGBA').save(os.path.join(WORK, 'out', it['prop'] + '.png'))
        tiles.append((o, Image.fromarray(out, 'RGBA')))
        print('%s ChatGPT scale %.2f x %.2f, key-edge px %d (%.1f %% of opaque)' % (it['prop'], sx, sy, int(bad.sum()), 100 * bad.sum() / max(1, (alpha > 0).sum())))
    # compare sheet: old | new on a grass-coloured ground
    W = sum(max(o.width, 1) * 2 + 30 for o, _ in tiles) + 20
    H = max(o.height for o, _ in tiles) + 20
    cmp_ = Image.new('RGB', (W, H), (145, 174, 112))
    x = 10
    for o, n in tiles:
        cmp_.paste(o, (x, 10), o)
        cmp_.paste(n, (x + o.width + 10, 10), n)
        x += o.width * 2 + 30
    cmp_.save(os.path.join(WORK, name + '-compare.png'))


def despill(props):
    """Key spill left on the rim (cyan: G and B pushed up; magenta: R and B pushed up compared with the original pixel): those rim pixels take the
    ORIGINAL pixel recoloured by the object's mean new/old colour ratio, so the edge keeps the restyle tone without the key tint."""
    for p in props:
        out_p = os.path.join(WORK, 'out', p + '.png')
        new = np.asarray(Image.open(out_p).convert('RGBA')).astype(np.float32)
        old = np.asarray(Image.open(orig_path(p)).convert('RGBA')).astype(np.float32)
        a = new[..., 3]
        inner = cv2.erode((a > 200).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
        ratio = (new[inner][:, :3].mean(0) + 1) / (old[inner][:, :3].mean(0) + 1)
        rim = (a > 0) & ~inner
        R, G, B = new[..., 0], new[..., 1], new[..., 2]
        oR, oG, oB = old[..., 0], old[..., 1], old[..., 2]
        cyan = (B - R > 5) & ((G - oG > 18) | (B - oB > 18)) & (G - R > 5)
        mag = (R - G > 30) & (B - G > 30) & (B - oB > 25)
        bad = rim & (cyan | mag)
        fix = np.clip(old[..., :3] * ratio, 0, 255)
        new[..., :3][bad] = fix[bad]
        Image.fromarray(new.astype(np.uint8), 'RGBA').save(out_p)
        print('%s despill %d rim px (ratio %s)' % (p, int(bad.sum()), np.round(ratio, 2)))


def install(props):
    os.makedirs(os.path.join(WORK, 'orig'), exist_ok=True)
    for p in props:
        src = os.path.join(WORK, 'out', p + '.png')
        dst = os.path.join(PROPS, p + '.png')
        keep = os.path.join(WORK, 'orig', p + '.png')
        if not os.path.exists(keep):
            shutil.copy2(dst, keep)
        shutil.copy2(src, dst)
        print('installed', p)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'make':
        make(sys.argv[2], sys.argv[3:])
    elif cmd == 'apply':
        apply(sys.argv[2], sys.argv[3])
    elif cmd == 'despill':
        despill(sys.argv[2:])
    elif cmd == 'install':
        install(sys.argv[2:])
