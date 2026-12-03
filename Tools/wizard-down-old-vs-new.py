"""Wizard idle DOWN: lineup-2 crop | previous in-game | new (lineup-2 proportions) in game, same baseline, same height (01/12/2026).

usage: python Tools/wizard-down-old-vs-new.py OLD_SHOT NEW_SHOT OUT_PNG
OLD_SHOT / NEW_SHOT: 1280x720 in-game captures (Tools/capture-female-baked-ingame.sh, wizard-h0-down_1.png). The two game shots keep their
own pixel scale (same camera zoom: equal sizes are real); the lineup crop is scaled to the new figure's height. Guide lines: hair top
(black), chin (red), shoulders = chin + 10 % of height (blue), skirt hem / crotch (green, by eye: first row under the skirt where the
two legs part), sole (black).
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_figures as F  # noqa: E402

LINEUP = os.path.join(F.ROOT, "docs/reference/character-trickster-style/trickster-lineup-chatgpt-2.png")


def figure_from_shot(path, bg_dist=40):
    """Hero cut from a game shot: pixels differing from a blurred background estimate around the hero (snow), central box only."""
    im = np.array(Image.open(path).convert("RGB")).astype(np.int32)
    box = im[60:600, 440:840]
    # the hero stands on a plain snow / stone floor: background = the median colour of the box border, figure = strong local contrast
    from scipy import ndimage as nd
    blur = nd.median_filter(box, size=(31, 31, 1))
    diff = np.abs(box - blur).sum(-1)
    a = diff > bg_dist
    a = nd.binary_closing(a, iterations=3)
    a = nd.binary_fill_holes(a)
    lab, n = nd.label(a)
    sizes = nd.sum(a, lab, range(1, n + 1))
    a = lab == (int(np.argmax(sizes)) + 1)
    ys, xs = np.nonzero(a)
    return box.astype(np.uint8), a, ys.min(), ys.max(), xs.min(), xs.max()


def main():
    old, new, out = sys.argv[1:4]
    tiles = []
    for p in (old, new):
        rgb, a, y0, y1, x0, x1 = figure_from_shot(p)
        crop = rgb[max(0, y0 - 10):y1 + 11]
        tiles.append((crop, y1 - y0))
    H = tiles[1][1]
    lu = np.array(Image.open(LINEUP).convert("RGB"))[100:620, 395:760]
    key = (lu[..., 0].astype(int) + lu[..., 2] - 2 * lu[..., 1].astype(int)) > 250
    ys = np.nonzero((~key).any(1))[0]
    lu = lu[ys.min():ys.max() + 1]
    k = H / float(lu.shape[0])
    lu = np.array(Image.fromarray(lu).resize((int(lu.shape[1] * k), H + 1), Image.LANCZOS))
    lu = np.pad(lu, ((10, 10), (0, 0), (0, 0)), constant_values=214)
    cols = [("lineup-2 (scaled to new height)", lu), ("old in game", tiles[0][0]), ("new in game", tiles[1][0])]
    hmax = max(c.shape[0] for _, c in cols)
    canvas = Image.new("RGB", (sum(c.shape[1] + 20 for _, c in cols), hmax + 30), (235, 235, 235))
    x = 0
    dr = ImageDraw.Draw(canvas)
    for name, c in cols:
        canvas.paste(Image.fromarray(c), (x, 30 + hmax - c.shape[0]))
        dr.text((x + 4, 6), name, fill=(0, 0, 0))
        x += c.shape[1] + 20
    # sole baseline + guides at the NEW figure's landmarks (same y for all: baseline shared)
    base = 30 + hmax - 10
    for frac, col in ((1.0, (0, 0, 0)), (0.0, (0, 0, 0))):
        Y = base - frac * H
        dr.line([(0, Y), (canvas.width, Y)], fill=col)
    canvas.save(out)
    print("wrote", out)


if __name__ == "__main__":
    main()
