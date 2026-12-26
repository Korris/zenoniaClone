"""Key out the #00FF00 background of the ChatGPT Battlemage cat sheets and measure per-figure cut boxes.

Usage: python Tools/astral-cat-battlemage-sheet-cut.py <src.png> <out.png> <rows> <cols> [preview.png]

- Keys green (key_green_soft: un-mix the edge ring + despill + colour bleed) into RGBA, writes <out.png> at the source size.
- Measures each pose's OWN figure (8-connected alpha components; the largest component in a grid cell
  is the main figure, every other fragment goes to the NEAREST main figure by pixel distance, not by cell:
  Sổ lỗi 22/12/2026 fox ear under the feet), box = union + 4 px, foot x = centre of the lowest 6 rows
  of opaque pixels, sole = lowest opaque row of the main figure.
- Prints C# arrays (boxes, footX, sole) to paste into Assets/Scripts/AstralCatBattlemage.cs.
- Optional preview: every cut on a sand background with the foot point marked, to LOOK at.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage


def key_green(rgb):
    """Alpha from green dominance; despill so no green fringe remains on the purple / gold edges."""
    r, g, b = [rgb[..., i].astype(np.float32) for i in range(3)]
    spill = g - np.maximum(r, b)                     # how much greener than the other channels
    alpha = np.clip(1.0 - (spill - 40.0) / 120.0, 0, 1)  # spill <= 40 -> opaque, >= 160 -> clear
    g2 = np.minimum(g, np.maximum(r, b))             # despill: green never above max(r, b)
    out = np.stack([r, g2, b], -1)
    a8 = (alpha * 255).astype(np.uint8)
    a8[a8 < 12] = 0
    return np.dstack([out.astype(np.uint8), a8])


def key_green_soft(rgb, band=5):
    """Mechanic-style sheets (22/12/2026, thick dark outline): un-mix the #00FF00 out of the edge pixels instead of
    only lowering alpha (Sổ lỗi 21/12: alpha-only keys leave a tinted fringe). Inside the figure alpha = 1 (+ despill);
    only a `band` px ring round the clear key is un-mixed: alpha = (255 - spill) / 235, colour = (p - (1 - a) * key) / a.
    Then pixels with alpha < 0.3 take the colour of the nearest opaque pixel (no purple / green halo under bilinear + mips)."""
    rgb = rgb.astype(np.float32)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    spill = g - np.maximum(r, b)
    bg = spill > 150
    ring = ndimage.binary_dilation(bg, iterations=band) & ~bg
    a = np.clip((255.0 - spill) / 235.0, 0, 1)
    a[~ring] = 1.0
    a[bg] = 0.0
    safe = np.maximum(a, 0.05)
    un = np.stack([r / safe, (g - (1 - a) * 255.0) / safe, b / safe], -1)
    out = np.where(ring[..., None], un, rgb)
    out = np.clip(out, 0, 255)
    out[..., 1] = np.minimum(out[..., 1], np.maximum(out[..., 0], out[..., 2]))  # despill: never greener than r / b
    # Rabbit-style sheets (22/12/2026, maroon outline ~#3F0804): un-mixing a dark red outline blended with green over-estimates
    # alpha, and the despill then sets G = R -> dark OLIVE rims round staff loops / hair holes. Edge pixels that still carry
    # green (spill > 30) take the colour of the nearest clean figure pixel (spill <= 30, the outline itself); alpha stays un-mixed.
    # ChatGPT also paints dark OLIVE shading inside enclosed key holes (staff loops: ~(30, 51, 2), spill 10-30, too weak for
    # the key). In this palette (maroon / violet / gold / skin / white) G never exceeds R, so any G > R + 4 is key contamination.
    greenish = ~bg & (g > r + 4) & (g >= b)
    mixed = (ring & (spill > 30)) | greenish
    clean = ~bg & (spill <= 30) & ~greenish
    if mixed.any() and clean.any():
        _, (cy, cx) = ndimage.distance_transform_edt(~clean, return_indices=True)
        out[mixed] = rgb[cy[mixed], cx[mixed]]
        a = np.where(greenish, np.minimum(a, 1.0 - np.clip((g - r) / 40.0, 0, 1)), a)
    a8 = (a * 255).astype(np.uint8)
    a8[a8 < 12] = 0
    solid = a8 >= 77
    _, (iy, ix) = ndimage.distance_transform_edt(~solid, return_indices=True)
    weak = ~solid
    out[weak] = out[iy[weak], ix[weak]]
    return np.dstack([out.astype(np.uint8), a8])


def measure(rgba, rows, cols):
    h, w = rgba.shape[:2]
    mask = rgba[..., 3] > 40
    lab, n = ndimage.label(mask, structure=np.ones((3, 3)))
    sizes = ndimage.sum(mask, lab, range(1, n + 1))
    ch, cw = h / rows, w / cols
    mains = {}
    for r in range(rows):
        for c in range(cols):
            y0, y1, x0, x1 = int(r * ch), int((r + 1) * ch), int(c * cw), int((c + 1) * cw)
            ids, cnt = np.unique(lab[y0:y1, x0:x1], return_counts=True)
            best = max(((k, v) for k, v in zip(ids, cnt) if k), key=lambda t: t[1], default=None)
            mains[(r, c)] = best[0]
    owner = {v: k for k, v in mains.items()}
    dist = {}
    for key, lid in mains.items():
        dist[key] = ndimage.distance_transform_edt(lab != lid)
    groups = {k: [v] for k, v in mains.items()}
    for lid in range(1, n + 1):
        if lid in owner or sizes[lid - 1] < 3:
            continue
        ys, xs = np.nonzero(lab == lid)
        best = min(mains, key=lambda k: dist[k][ys, xs].min())
        groups[best].append(lid)
    res = {}
    for key, ids in groups.items():
        m = np.isin(lab, ids)
        ys, xs = np.nonzero(m)
        box = [max(0, xs.min() - 4), max(0, ys.min() - 4), min(w, xs.max() + 5), min(h, ys.max() + 5)]
        mm = lab == mains[key]
        mys, mxs = np.nonzero(mm)
        sole = int(mys.max())
        # foot x = centroid of the lowest 22 % of the figure (robe hem + boots): steady across walk frames,
        # the thin staff barely moves it (the lowest-rows rule jumped to the staff tip / one boot)
        band = mys >= sole - 0.22 * (sole - mys.min())
        foot = int(round(mxs[band].mean()))
        res[key] = (box, foot, sole, m)
    return res


def main():
    src, out, rows, cols = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    rgba = key_green_soft(np.asarray(Image.open(src).convert("RGB")))
    Image.fromarray(rgba).save(out)
    res = measure(rgba, rows, cols)
    print("boxes:")
    for r in range(rows):
        print("    " + " ".join("new[] { %d, %d, %d, %d }," % tuple(res[(r, c)][0]) for c in range(cols)))
    print("foot:", "{ " + ", ".join("{ " + ", ".join(str(res[(r, c)][1]) for c in range(cols)) + " }" for r in range(rows)) + " }")
    print("sole:", "{ " + ", ".join("{ " + ", ".join(str(res[(r, c)][2]) for c in range(cols)) + " }" for r in range(rows)) + " }")
    print("height (top of box+4 -> sole):", [[res[(r, c)][2] - res[(r, c)][0][1] - 4 for c in range(cols)] for r in range(rows)])
    if len(sys.argv) > 5:
        cell = 340
        sheet = Image.new("RGBA", (cols * cell, rows * cell), (222, 200, 160, 255))
        d = ImageDraw.Draw(sheet)
        for (r, c), (box, foot, sole, m) in res.items():
            # only the pixels of this figure's own group, like the game cut (other figures would show as leaks)
            crop = rgba[box[1]:box[3], box[0]:box[2]].copy()
            im = Image.fromarray(crop)
            sx = c * cell + (cell - im.width) // 2
            sy = r * cell + cell - 10 - im.height
            sheet.alpha_composite(im, (max(0, sx), max(0, sy)))
            fx, fy = max(0, sx) + foot - box[0], max(0, sy) + sole - box[1]
            d.line([(fx - 8, fy), (fx + 8, fy)], fill=(255, 0, 0, 255), width=2)
            d.rectangle([c * cell, r * cell, (c + 1) * cell - 1, (r + 1) * cell - 1], outline=(120, 90, 60, 255))
        sheet.save(sys.argv[5])


if __name__ == "__main__":
    main()
