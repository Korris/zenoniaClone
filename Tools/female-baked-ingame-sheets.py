"""Sheets from the in-game captures of Tools/capture-female-baked-ingame.sh (female trickster-baked idle, 01/12/2026).

usage: python Tools/female-baked-ingame-sheets.py <shots dir> <out dir>
Writes <out>/ingame-<class>-8dir-3hair.png (rows = hairstyle 0/1/2, 8 dirs, hero crop 1x) and <out>/ingame-<class>-heads-zoom-2x.png
(head + neck crop, 2x), and <out>/ingame-vs-whole-<class>.png: per dir the approved whole drawing (game cell scale) beside the in-game
hero (hairstyle 0), same height, so the head / body placement can be compared side by side.
"""
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
DIRS = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
HERO = (440, 60, 840, 560)   # crop of the 1280x720 shot around the hero (x0, y0, x1, y1)
HEAD = (520, 90, 760, 330)


def load(d, name):
    p = os.path.join(d, name + "_1.png")
    return Image.open(p).convert("RGB") if os.path.exists(p) else Image.new("RGB", (1280, 720), (60, 60, 60))


def main():
    src, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    import female_baked_figures as F
    for cls in ("wizard", "assassin", "cleric"):
        rows, zrows = [], []
        for s in (0, 1, 2):
            shots = [load(src, "%s-h%d-%s" % (cls, s, d)) for d in DIRS]
            rows.append(np.concatenate([np.array(im.crop(HERO)) for im in shots], 1))
            zrows.append(np.concatenate([np.array(im.crop(HEAD).resize((480, 480), Image.NEAREST)) for im in shots], 1))
        Image.fromarray(np.concatenate(rows, 0)).save(os.path.join(out, "ingame-%s-8dir-3hair.png" % cls))
        Image.fromarray(np.concatenate(zrows, 0)).save(os.path.join(out, "ingame-%s-heads-zoom-2x.png" % cls))
        whole, _ = F.class_cells(cls, "whole")
        pairs = []
        for i, d in enumerate(DIRS):
            g = np.array(load(src, "%s-h0-%s" % (cls, d)).crop(HERO))
            w = Image.new("RGB", (406, 510), (214, 196, 160))
            w.paste(Image.fromarray(whole[i]), (0, 0), Image.fromarray(whole[i]))
            w = w.resize((int(406 * g.shape[0] / 510.0), g.shape[0]))
            pairs.append(np.concatenate([np.array(w), g], 1))
        Image.fromarray(np.concatenate([np.concatenate(pairs[:4], 1), np.concatenate(pairs[4:], 1)], 0)).save(
            os.path.join(out, "ingame-vs-whole-%s.png" % cls))
        print("wrote", cls)


if __name__ == "__main__":
    main()
