"""Turn a ChatGPT "pixel art" image (fake pixels: blurred, uneven 7-9 px blocks on a flat #00FF00 key) into TRUE pixel art.

Each figure of the strip is split off by key-colour column gaps, its grid cell = figure height / --height (the sprite height in art pixels that
ChatGPT chose, 72 for the Trickster Warrior), each cell takes the median colour of its centre half, and the result is quantized:
  --colors N            : N colours (PIL MAXCOVERAGE, keeps small accents such as blue eyes), or
  --palette strip.png   : nearest colour of an existing pixel strip (extra views share the first strip's palette).
Output: 1x strip on #00FF00 (figures bottom-aligned, 10 px apart) + <out>-x4.png nearest preview. Used for
Assets/ArtLibrary/classes/warrior/trickster-test/pixel-5dir.png (--colors 40) and pixel-right-3dir.png (--palette pixel-5dir.png),
then Tools/build-warrior-trickster-test-skins.py. Sprite rules: docs/sprite-rules.md, Sổ lỗi 2026-11-28.

usage: python Tools/snap-chatgpt-fake-pixel-art-to-grid.py in.png out.png --figures 5 --height 72 (--colors 40 | --palette p.png)
"""
import argparse

import numpy as np
from PIL import Image


def is_key(im):
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    # flat green plus the green-tinted anti-alias fringe ChatGPT leaves around hair tips
    return ((g > 150) & (r < 140) & (b < 140)) | ((g > r + 40) & (g > b + 60))


def figure_runs(key, count):
    cols = (~key).sum(0) > 3
    runs, start = [], None
    for x, on in enumerate(list(cols) + [False]):
        if on and start is None:
            start = x
        elif not on and start is not None:
            runs.append((start, x))
            start = None
    runs = sorted(sorted(runs, key=lambda r: r[1] - r[0], reverse=True)[:count])
    if len(runs) != count:
        raise SystemExit("found %d figures, want %d" % (len(runs), count))
    return runs


def snap(im, key, x0, x1, height):
    ys = np.where((~key[:, x0:x1]).any(1))[0]
    y0, y1 = ys.min(), ys.max() + 1
    cell = (y1 - y0) / float(height)
    w = int(round((x1 - x0) / cell))
    out = np.zeros((height, w, 4), np.uint8)
    for j in range(height):
        for i in range(w):
            ya = int(y0 + j * cell + cell * 0.25); yb = max(ya + 1, int(y0 + (j + 1) * cell - cell * 0.25))
            xa = int(x0 + i * cell + cell * 0.25); xb = max(xa + 1, int(x0 + (i + 1) * cell - cell * 0.25))
            blk = im[ya:yb, xa:xb].reshape(-1, 3); k = key[ya:yb, xa:xb].reshape(-1)
            if k.mean() > 0.5:
                continue
            out[j, i, :3] = np.median(blk[~k], axis=0); out[j, i, 3] = 255
    print("figure x %d-%d: cell %.2f px -> %dx%d" % (x0, x1, cell, w, height))
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("out")
    ap.add_argument("--figures", type=int, required=True); ap.add_argument("--height", type=int, required=True)
    ap.add_argument("--colors", type=int, default=0); ap.add_argument("--palette", default="")
    a = ap.parse_args()
    im = np.array(Image.open(a.src).convert("RGB")).astype(int)
    key = is_key(im)
    figs = [snap(im, key, x0, x1, a.height) for x0, x1 in figure_runs(key, a.figures)]
    width = sum(f.shape[1] for f in figs) + 10 * (len(figs) + 1)
    strip = np.zeros((a.height, width, 4), np.uint8)
    x = 10
    for f in figs:
        strip[:, x:x + f.shape[1]] = f
        x += f.shape[1] + 10
    rgb, alpha = strip[..., :3], strip[..., 3] > 0
    if a.palette:
        pal = np.array([c for _, c in Image.open(a.palette).convert("RGB").getcolors(1 << 16) if c != (0, 255, 0)]).astype(int)
        flat = rgb.reshape(-1, 3).astype(int)
        q = pal[((flat[:, None, :] - pal[None]) ** 2).sum(2).argmin(1)].reshape(rgb.shape)
    else:
        q = np.array(Image.fromarray(rgb).quantize(colors=a.colors or 40, method=Image.Quantize.MAXCOVERAGE).convert("RGB")).astype(int)
    res = np.zeros_like(rgb); res[:] = (0, 255, 0); res[alpha] = q[alpha]
    out = Image.fromarray(res.astype(np.uint8))
    out.save(a.out)
    out.resize((out.width * 4, out.height * 4), Image.NEAREST).save(a.out.replace(".png", "-x4.png"))
    print("colours", len({tuple(c) for c in res[alpha]}))


if __name__ == "__main__":
    main()
