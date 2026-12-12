"""Monster idle-down redraw -> `<sheet>-idle.png` for a TEST build copy (12/12/2026, soft-final test; repo sheets never written).

Monster.Visuals uses `<sheet>-idle.png` (4 rows down / up / left / right of 192 px cells, pivot bottom-centre, 260 ms a frame) for standing
monsters when it exists. Row 0 = the keyed + fitted ChatGPT frame; rows 1-3 = the old walk frame 0 of that facing (unchanged look).

usage: python Tools/build-monster-softfinal-idle-sheet.py SHEET SOURCE.png OUT_DIR [--width PX] [--key ff00ff|00ff00]
  scale: the new figure's width = --width (default: the old idle-down width), feet on row 191, centred on the old figure's centre x.
  writes OUT_DIR/<sheet>-idle.png and OUT_DIR/<sheet>-idle-check-x3.png (old | new on tan, cell boxes, foot line).
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import trickster_paperdoll_key as K  # noqa: E402

RES = os.path.join(os.path.dirname(HERE), "Assets/Resources/Sprites/monsters")
CELL, FOOT = 192, 191


def bbox(a, thr=128):
    ys, xs = np.nonzero(a[..., 3] > thr)
    return xs.min(), xs.max(), ys.min(), ys.max()


def keyed(path):
    rgb = np.array(Image.open(path).convert("RGB"))
    alpha, col, _, rep = K.key_layers(rgb)
    rgba, dropped = K.drop_small(K.to_rgba(alpha, col), 60)
    # magenta despill on the rim only (blush is pink INSIDE the body): a rim pixel whose R and B both beat G by a lot -> pull R / B to G-ish
    from scipy import ndimage
    rim = ndimage.binary_dilation(rgba[..., 3] < 128, iterations=2) & (rgba[..., 3] > 0)
    r, g, b = [rgba[..., i].astype(int) for i in range(3)]
    mag = rim & (np.minimum(r, b) > g + 50)
    rgba[..., 0] = np.where(mag, np.minimum(r, g + 50), r)
    rgba[..., 2] = np.where(mag, np.minimum(b, g + 70), b)
    print("key %s: %s, crumbs dropped %d, magenta rim px fixed %d" % (os.path.basename(path), rep, dropped, int(mag.sum())))
    return rgba


def fit(src, old0, width=None, k=None, anchor=None):
    """k: explicit scale (e.g. nose -> paw ratio for the wolf, whose tail / crystals make the bbox a bad reference); anchor = (old cell x,
    new source x) of a body point to align (nose), else the bbox centres."""
    ox0, ox1, oy0, oy1 = bbox(old0)
    nx0, nx1, ny0, ny1 = bbox(src)
    w = width or (ox1 - ox0 + 1)
    k = k or w / float(nx1 - nx0 + 1)
    crop = Image.fromarray(src[ny0:ny1 + 1, nx0:nx1 + 1])
    W, H = max(1, round(crop.width * k)), max(1, round(crop.height * k))
    small = crop.resize((W, H), Image.LANCZOS)
    cell = Image.new("RGBA", (CELL, CELL))
    cx = (ox0 + ox1) / 2.0
    x, y = int(round(cx - (W - 1) / 2.0)), FOOT + 1 - H
    if anchor:
        x = int(round(anchor[0] - (anchor[1] - nx0) * k))
    if y < 0 or x < 0 or x + W > CELL:
        raise SystemExit("does not fit the 192 cell: %dx%d at (%d, %d)" % (W, H, x, y))
    cell.alpha_composite(small, (x, y))
    print("old bbox w %d h %d | new src w %d h %d -> k %.4f -> %dx%d at (%d, %d), top row %d, feet row %d" % (
        ox1 - ox0 + 1, oy1 - oy0 + 1, nx1 - nx0 + 1, ny1 - ny0 + 1, k, W, H, x, y, y, y + H - 1))
    return np.array(cell)


def main():
    sheet, src_path, out = sys.argv[1], sys.argv[2], sys.argv[3]
    width = int(sys.argv[sys.argv.index("--width") + 1]) if "--width" in sys.argv else None
    os.makedirs(out, exist_ok=True)
    walk = np.array(Image.open(os.path.join(RES, sheet + ".png")).convert("RGBA"))
    old = [walk[r * CELL:(r + 1) * CELL, 0:CELL] for r in range(4)]
    k = float(sys.argv[sys.argv.index("--k") + 1]) if "--k" in sys.argv else None
    anchor = None
    if "--anchor-x" in sys.argv:
        i = sys.argv.index("--anchor-x")
        anchor = (float(sys.argv[i + 1]), float(sys.argv[i + 2]))
    new0 = fit(keyed(src_path), old[0], width, k, anchor)
    idle = np.concatenate([new0] + old[1:], 0)
    Image.fromarray(idle).save(os.path.join(out, sheet + "-idle.png"))
    chk = Image.new("RGB", (CELL * 2 * 3, CELL * 3), (214, 196, 160))
    for i, c in enumerate((old[0], new0)):
        im = Image.fromarray(c).resize((CELL * 3, CELL * 3), Image.NEAREST)
        chk.paste(im, (i * CELL * 3, 0), im)
    d = ImageDraw.Draw(chk)
    d.line([(0, FOOT * 3 + 2), (chk.width, FOOT * 3 + 2)], fill=(0, 0, 0))
    for i in range(2):
        d.rectangle([i * CELL * 3, 0, (i + 1) * CELL * 3 - 1, CELL * 3 - 1], outline=(255, 255, 255))
    d.text((6, 6), "OLD idle-down (walk r0 f0)", fill=(0, 0, 0)); d.text((CELL * 3 + 6, 6), "NEW idle-down", fill=(0, 0, 0))
    chk.save(os.path.join(out, sheet + "-idle-check-x3.png"))
    print("wrote", os.path.join(out, sheet + "-idle.png"), idle.shape)


if __name__ == "__main__":
    main()
