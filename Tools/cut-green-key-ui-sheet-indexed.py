"""Cut every piece of a flat #00FF00 ChatGPT UI sheet into numbered transparent PNGs + an index image (piece numbers drawn on the sheet).

Pieces = connected non-green blobs grouped by a small dilation (`--grow`, default 10 px), specks (< 400 px) merged into the nearest piece,
numbered in reading order (rows top -> bottom, left -> right). Keying = the green unmix of cut-green-key-vfx-sheet-by-boxes.py
(alpha from g - r, paint colour divided back out), so navy / gold / cream edges come out without a green or teal halo.

Usage: python Tools/cut-green-key-ui-sheet-indexed.py <sheet.png> <out_dir> <prefix> [--grow=N]
       -> <out_dir>/<prefix>-NN.png for every piece, <out_dir>/_index-<prefix>.jpg, and prints NN box size
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage


def unmix(img):
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    spill = g - r
    edge = spill > 0
    a = np.clip(1.0 - spill / 160.0, 0.0, 1.0)
    pure = (g > 200) & (r < 60) & (b < 60)                 # the flat key itself
    a = np.where(pure, 0.0, a)
    inv = 1.0 / np.maximum(a, 0.05)
    out = np.dstack([r, g, b, np.full(r.shape, 255.0)])
    out[..., 0] = np.where(edge, np.minimum(255, r * inv), r)
    out[..., 2] = np.where(edge, np.minimum(255, b * inv), b)
    out[..., 1] = np.where(edge, np.minimum(255, np.minimum(r, b) * inv), g)
    out[..., 3] = np.where(edge | pure, a * 255, 255)
    return out


def key_classic(img):
    """Alpha for the OUTPUT: green counts as key only where it beats BOTH red and blue (spill = g - max(r, b)), so blue / teal paint
    (MP bar, gems, blue buttons) stays opaque. (unmix() measures g - r: fine to find the pieces, but it ate blue fills: Sổ lỗi 23/12.)"""
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    spill = g - np.maximum(r, b)
    a = np.clip(1.0 - (spill - 6.0) / 90.0, 0.0, 1.0)
    pure = (g > 200) & (r < 60) & (b < 60)
    a = np.where(pure, 0.0, a)
    edge = spill > 0
    inv = 1.0 / np.maximum(a, 0.05)
    out = np.dstack([r, g, b, a * 255])
    out[..., 1] = np.where(edge, np.minimum(255, np.maximum(r, b) * np.minimum(inv, 1.6)), g)   # despill the green edge
    return out


def key_magenta(img):
    """#FF00FF sheets (23/12/2026: teal / green paint can't sit on a green key). Key strength = min(r, b) - g; the edge is despilled by
    pulling r and b down towards the pixel's green level."""
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    spill = np.minimum(r, b) - g
    a = np.clip(1.0 - (spill - 30.0) / 120.0, 0.0, 1.0)
    pure = (r > 200) & (b > 200) & (g < 70)
    a = np.where(pure, 0.0, a)
    edge = spill > 30
    out = np.dstack([r, g, b, a * 255])
    lim = g + 0.35 * np.abs(r - b) + 40.0
    out[..., 0] = np.where(edge, np.minimum(r, lim), r)
    out[..., 2] = np.where(edge, np.minimum(b, lim), b)
    return out


def main():
    src, out, prefix = sys.argv[1], sys.argv[2], sys.argv[3]
    grow, key = 10, 'green'
    for a in sys.argv[4:]:
        if a.startswith('--grow='): grow = int(a[7:])
        if a.startswith('--key='): key = a[6:]
    img = np.asarray(Image.open(src).convert('RGB')).astype(np.float32)
    if key == 'magenta':
        rgba = key_magenta(img)
        mask = rgba[..., 3] > 24
    else:
        mask = unmix(img)[..., 3] > 24      # piece finding / numbering (kept as it was, so piece ids stay stable)
        rgba = key_classic(img)              # output pixels
    lab, n = ndimage.label(ndimage.binary_dilation(mask, iterations=grow))
    boxes = ndimage.find_objects(lab)
    areas = ndimage.sum(mask, lab, range(1, n + 1))
    big = [i for i in range(n) if areas[i] >= 400]
    owner = {i: i for i in big}
    for s in (i for i in range(n) if areas[i] < 400):
        sy, sx = boxes[s]; cy, cx = (sy.start + sy.stop) / 2, (sx.start + sx.stop) / 2
        owner[s] = min(big, key=lambda q: ((boxes[q][0].start + boxes[q][0].stop) / 2 - cy) ** 2 + ((boxes[q][1].start + boxes[q][1].stop) / 2 - cx) ** 2)
    groups = {}
    for i, o in owner.items(): groups.setdefault(o, []).append(i)
    pieces = []
    for o, mem in groups.items():
        pieces.append([min(boxes[m][0].start for m in mem), max(boxes[m][0].stop for m in mem),
                       min(boxes[m][1].start for m in mem), max(boxes[m][1].stop for m in mem), mem])
    # icons painted touching each other come out as one wide blob: split it at the thin columns (alpha coverage < 12 % of the busiest one)
    split = []
    for p in pieces:
        y0, y1, x0, x1, mem = p
        if (x1 - x0) < 1.6 * (y1 - y0):
            split.append(p); continue
        col = mask[y0:y1, x0:x1].sum(axis=0).astype(float)
        thin = col < 0.12 * col.max()
        cuts, x = [], 0
        while x < len(col):
            if thin[x]:
                s = x
                while x < len(col) and thin[x]: x += 1
                c = (s + x) // 2
                if c > 0.4 * (y1 - y0) and len(col) - c > 0.4 * (y1 - y0) and (not cuts or c - cuts[-1] > 0.4 * (y1 - y0)): cuts.append(c)
            x += 1
        edges = [0] + cuts + [len(col)]
        for a, b in zip(edges[:-1], edges[1:]):
            split.append([y0, y1, x0 + a, x0 + b, mem])
    pieces = split
    pieces.sort(key=lambda p: p[0])
    rows, cur = [], []
    for p in pieces:
        if cur and p[0] > max(q[1] for q in cur) - 0.25 * (p[1] - p[0]):
            rows.append(cur); cur = []
        cur.append(p)
    if cur: rows.append(cur)
    ordered = [p for row in rows for p in sorted(row, key=lambda q: q[2])]
    os.makedirs(out, exist_ok=True)
    h, w = mask.shape
    index = Image.open(src).convert('RGB'); dr = ImageDraw.Draw(index)
    for k, (y0, y1, x0, x1, mem) in enumerate(ordered):
        m = 4
        y0, y1, x0, x1 = max(0, y0 - m), min(h, y1 + m), max(0, x0 - m), min(w, x1 + m)
        piece = rgba[y0:y1, x0:x1].copy()
        piece[..., 3] *= np.isin(lab[y0:y1, x0:x1], [q + 1 for q in mem])
        ys, xs = np.where(piece[..., 3] > 8)
        piece = piece[max(0, ys.min() - 3):ys.max() + 4, max(0, xs.min() - 3):xs.max() + 4]
        name = '%s-%02d' % (prefix, k)
        Image.fromarray(np.clip(piece, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(out, name + '.png'))
        dr.rectangle([x0, y0, x0 + 34, y0 + 22], fill='black'); dr.text((x0 + 3, y0 + 4), '%02d' % k, fill='yellow')
        print('%02d' % k, (x0, y0, x1, y1), piece.shape[1], piece.shape[0])
    index.save(os.path.join(out, '_index-%s.jpg' % prefix), quality=85)


if __name__ == '__main__':
    main()
