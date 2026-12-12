"""Export a monster's CURRENT idle-down look for a ChatGPT redraw (12/12/2026, soft-monster test).

Monsters without a `<sheet>-idle.png` stand on walk row 0 (down) frame 0 (Monster.Visuals.Render: still => walkRow[0]); walk sheet = 4 x 4
cells of 192 px (rows down / up / left / right, 4 frames each), pivot bottom-centre (feet on the cell's bottom edge).

usage: python Tools/export-monster-idle-down-reference.py SHEET [SHEET...] OUT_DIR
  writes <sheet>-idle-down-current-key-<hex>.png (the idle frame(s), 192 px cells side by side), <sheet>-idle-down-current-x4-key-<hex>.png,
  <sheet>-walk-down-current-strip-key-<hex>.png (context: the 4 walk-down frames), and prints bbox / foot row / key-colour counts.
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw

RES = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/Resources/Sprites/monsters")
CELL = 192
KEYS = {"00ff00": (0, 255, 0), "ff00ff": (255, 0, 255)}


def key_for(a):
    """The flat key whose hue family is absent from the art (#00FF00 unless the art has green, then #FF00FF)."""
    rgb, op = a[..., :3].astype(int), a[..., 3] > 8
    green = (op & (rgb[..., 1] > rgb[..., 0] + 40) & (rgb[..., 1] > rgb[..., 2] + 40)).sum()
    mag = (op & (rgb[..., 0] > rgb[..., 1] + 60) & (rgb[..., 2] > rgb[..., 1] + 60)).sum()
    return ("00ff00" if green <= mag else "ff00ff"), int(green), int(mag)


def strip(cells, key, scale=1, guides=False):
    out = Image.new("RGB", (CELL * len(cells) * scale, CELL * scale), KEYS[key])
    for i, c in enumerate(cells):
        im = Image.fromarray(c)
        if scale > 1:
            im = im.resize((CELL * scale, CELL * scale), Image.NEAREST)
        out.paste(im, (i * CELL * scale, 0), im)
    if guides:
        d = ImageDraw.Draw(out)
        for i in range(len(cells)):
            d.rectangle([i * CELL * scale, 0, (i + 1) * CELL * scale - 1, CELL * scale - 1], outline=(255, 255, 255))
    return out


def main():
    sheets, out = sys.argv[1:-1], sys.argv[-1]
    os.makedirs(out, exist_ok=True)
    for name in sheets:
        a = np.array(Image.open(os.path.join(RES, name + ".png")).convert("RGBA"))
        walk = [a[0:CELL, i * CELL:(i + 1) * CELL] for i in range(a.shape[1] // CELL)]
        has_idle = os.path.exists(os.path.join(RES, name + "-idle.png"))
        idle = [walk[0]]
        key, g, m = key_for(a)
        ys, xs = np.nonzero(idle[0][..., 3] > 128)
        print("%s: sheet %dx%d, own idle sheet: %s, idle-down = walk r0 f0; bbox x %d-%d y %d-%d (w %d h %d), foot row %d of %d, "
              "key #%s (green px %d, magenta px %d)" % (name, a.shape[1], a.shape[0], has_idle, xs.min(), xs.max(), ys.min(), ys.max(),
                                                         xs.max() - xs.min() + 1, ys.max() - ys.min() + 1, ys.max(), CELL - 1, key, g, m))
        strip(idle, key).save(os.path.join(out, "%s-idle-down-current-key-%s.png" % (name, key)))
        strip(idle, key, 4, True).save(os.path.join(out, "%s-idle-down-current-x4-key-%s.png" % (name, key)))
        strip(walk, key, 2, True).save(os.path.join(out, "%s-walk-down-current-strip-x2-key-%s.png" % (name, key)))


if __name__ == "__main__":
    main()
