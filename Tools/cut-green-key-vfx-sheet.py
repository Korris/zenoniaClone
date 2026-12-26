"""Cut a ChatGPT VFX sprite sheet painted on flat #00FF00 (Battlemage Hybrid VFX V1.0 sheets, 1536x1024) into one transparent PNG per piece.

Pieces are the connected blobs of non-green pixels (small specks merged into the nearest blob), ordered in reading order: rows top -> bottom
(a blob starts a new row when its top is below the current row's bottom), left -> right inside a row. The i-th piece gets the i-th name.
Green is keyed softly (alpha from how much green dominates) and despilled; each piece is trimmed with a small margin.

Usage: python Tools/cut-green-key-vfx-sheet.py <sheet.png> <out_dir> name1 name2 ...
       (prints each piece's box and size; fewer blobs than names = error, extra blobs are listed and skipped)
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage


def key(img):
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    spill = g - np.maximum(r, b)
    alpha = np.clip(1.0 - (spill - 10.0) / 80.0, 0, 1)
    g2 = np.where(spill > 0, np.maximum(r, b), g)          # despill
    return np.dstack([r, g2, b, alpha * 255])


def main():
    src, out, names = sys.argv[1], sys.argv[2], sys.argv[3:]
    grow = 20
    if names and names[0].startswith('--grow='):                  # smaller when two painted pieces sit closer than 2 x 20 px
        grow, names = int(names[0][7:]), names[1:]
    img = np.asarray(Image.open(src).convert('RGB')).astype(np.float32)
    rgba = key(img)
    mask = rgba[..., 3] > 20
    # group by a 20 px dilation: sparkles painted round a piece belong to it (pieces are >= 48 px apart on the sheet); the cut keeps the real mask
    lab, n = ndimage.label(ndimage.binary_dilation(mask, iterations=grow))
    boxes = ndimage.find_objects(lab)
    areas = ndimage.sum(mask, lab, range(1, n + 1))
    big = [i for i in range(n) if areas[i] >= 600]
    small = [i for i in range(n) if areas[i] < 600]
    # merge specks into the nearest big blob (by box centre distance)
    owner = {i: i for i in big}
    for s in small:
        sy, sx = boxes[s]
        cy, cx = (sy.start + sy.stop) / 2, (sx.start + sx.stop) / 2
        best = min(big, key=lambda b: ((boxes[b][0].start + boxes[b][0].stop) / 2 - cy) ** 2 + ((boxes[b][1].start + boxes[b][1].stop) / 2 - cx) ** 2)
        owner[s] = best
    groups = {}
    for i, o in owner.items():
        groups.setdefault(o, []).append(i)
    pieces = []
    for o, members in groups.items():
        y0 = min(boxes[m][0].start for m in members); y1 = max(boxes[m][0].stop for m in members)
        x0 = min(boxes[m][1].start for m in members); x1 = max(boxes[m][1].stop for m in members)
        pieces.append([y0, y1, x0, x1, members])
    pieces.sort(key=lambda p: p[0])
    rows, cur = [], []
    for p in pieces:
        if cur and p[0] > max(q[1] for q in cur) - 0.25 * (p[1] - p[0]):
            rows.append(cur); cur = []
        cur.append(p)
    if cur:
        rows.append(cur)
    ordered = [p for row in rows for p in sorted(row, key=lambda q: q[2])]
    if len(ordered) < len(names):
        raise SystemExit('found %d pieces, need %d: %s' % (len(ordered), len(names), [(p[2], p[0], p[3], p[1]) for p in ordered]))
    os.makedirs(out, exist_ok=True)
    h, w = mask.shape
    for k, p in enumerate(ordered):
        y0, y1, x0, x1, members = p
        if k >= len(names):
            print('extra piece skipped: box', (x0, y0, x1, y1)); continue
        m = 6
        y0, y1, x0, x1 = max(0, y0 - m), min(h, y1 + m), max(0, x0 - m), min(w, x1 + m)
        piece = rgba[y0:y1, x0:x1].copy()
        own = np.isin(lab[y0:y1, x0:x1], [mm + 1 for mm in members])  # the grouping blob (dilated): keeps this piece, drops a neighbour's
        piece[..., 3] *= own
        ys, xs = np.where(piece[..., 3] > 8)                            # trim the dilation margin back to the paint (+6 px)
        piece = piece[max(0, ys.min() - 6):ys.max() + 7, max(0, xs.min() - 6):xs.max() + 7]
        x0, y0 = x0 + max(0, xs.min() - 6), y0 + max(0, ys.min() - 6); x1, y1 = x0 + piece.shape[1], y0 + piece.shape[0]
        Image.fromarray(np.clip(piece, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(out, names[k] + '.png'))
        print(names[k], 'box', (x0, y0, x1, y1), 'size', (x1 - x0, y1 - y0))


if __name__ == '__main__':
    main()
