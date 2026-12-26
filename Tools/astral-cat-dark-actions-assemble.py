"""Assemble the Battlemage cat 4x4 ACTIONS sheet (dark detailed costume, 22/12/2026) from two ChatGPT sheets:

- 3x3 stride sheet (rows down / right / up; cols idle, step A, step B), the one the user picked
  (docs/reference/art-direction/astral-kin-style-bible/battlemage-cat/battlemage-cat-stride-3x3-dark-chatgpt.png),
- 4x4 sheet drawn from it in our layout, used ONLY for the guard column (col 4, rows 1-3) and the cute row (row 4)
  (.../battlemage-cat-actions-4x4-guard-cute-dark-chatgpt.png).

Both are keyed with key_green_soft (Tools/astral-cat-battlemage-sheet-cut.py). The 3x3 figures are scaled to the 4x4 figure scale
(ratio of the two idle-down heights), each figure is placed on the 4x4 row's sole line with its foot x kept relative to its cell
centre. The 4x4 cells come out ~13 deg more magenta than the 3x3 (hue 287 vs 274): their purple pixels are rotated by HUE_FIX so
the whole sheet sits on the approved hue. Writes an RGBA 1254 px sheet (+ optional preview on sand).

usage: python Tools/astral-cat-dark-actions-assemble.py <stride3x3.png> <sheet4x4.png> <out.png> [preview.png]
"""
import sys, importlib.util, colorsys
import numpy as np
from PIL import Image
from scipy import ndimage

spec = importlib.util.spec_from_file_location("cut", __file__.replace("astral-cat-dark-actions-assemble.py", "astral-cat-battlemage-sheet-cut.py"))
cut = importlib.util.module_from_spec(spec); spec.loader.exec_module(cut)
S = 1254
HUE_FIX = None  # degrees for the 4x4-sourced cells; None = pull their median purple hue onto the 3x3 sheet's (dark cartoon set: -13)
CUTE_SCALE = float(__import__("os").environ.get("CUTE_SCALE", "1.0"))  # cute row shown at this x (dark cartoon set 0.92: bigger-headed)


def figure(rgba, res, key, n):
    box, foot, sole, m = res[key]
    crop = rgba[box[1]:box[3], box[0]:box[2]].copy()
    crop[..., 3] = np.where(m[box[1]:box[3], box[0]:box[2]], crop[..., 3], 0)  # only this figure's own pixels
    cw = S / n
    return crop, foot - box[0], sole - box[1], foot - (key[1] + .5) * cw


def hue_shift(rgba, deg):
    hsv = np.asarray(Image.fromarray(np.ascontiguousarray(rgba[..., :3])).convert("HSV")).astype(np.float32)  # PIL: 0-255 per channel
    h = hsv[..., 0] * 360 / 255
    purple = (h > 250) & (h < 345) & (hsv[..., 1] > .18 * 255) & (rgba[..., 3] > 0)
    # fade the shift out towards the edges of the purple band so pinks / golds next to it are untouched
    w = np.clip(np.minimum(h - 250, 345 - h) / 15, 0, 1) * purple
    hsv[..., 0] = ((h + deg * w) % 360) * 255 / 360
    rgb = np.asarray(Image.fromarray(np.clip(hsv + .5, 0, 255).astype(np.uint8), "HSV").convert("RGB"))
    out = rgba.copy()
    out[..., :3] = np.where(purple[..., None], rgb, rgba[..., :3])  # untouched pixels keep their exact colour
    return out


def median_hue(rgba):
    hsv = np.asarray(Image.fromarray(np.ascontiguousarray(rgba[..., :3])).convert("HSV")).astype(np.float32)
    h = hsv[..., 0] * 360 / 255
    m = (rgba[..., 3] > 200) & (h > 250) & (h < 345) & (hsv[..., 1] > 77) & (hsv[..., 2] > 64)
    return float(np.median(h[m]))


def main():
    # NATIVE resolution (22/12/2026, user: the cat looked blurry next to the lion / rabbit): no cell is resized any more. The first
    # version shrank the 3x3 cells to 0.72-0.78 on a 1254 canvas, so the game magnified the cat ~1.4x more than the rabbit. Now the
    # canvas is 4 x the 3x3 cell (1672 px), every figure keeps its ChatGPT pixels, and the size differences between rows / sources
    # are carried by a per-cell display height (printed as C# aHeight: the stand, in sheet px, that the game maps to FigureHeight).
    a3 = cut.key_green_soft(np.asarray(Image.open(sys.argv[1]).convert("RGB")))
    a4 = cut.key_green_soft(np.asarray(Image.open(sys.argv[2]).convert("RGB")))
    fix = HUE_FIX if HUE_FIX is not None else median_hue(a3) - median_hue(a4)
    print("hue fix for the 4x4 cells", round(fix, 1))
    a4 = hue_shift(a4, fix)  # per-pixel colour only, no resampling
    r3, r4 = cut.measure(a3, 3, 3), cut.measure(a4, 4, 4)
    h = lambda res, k: res[k][2] - res[k][0][1] - 4
    cell3 = a3.shape[1] / 3
    S = int(round(cell3 * 4))
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    cw = S / 4
    heights = [[0.0] * 4 for _ in range(4)]
    for r in range(4):
        src_row = r if r < 3 else 0  # the cute row stands on the down row's line
        sole = r * cw + (int(np.median([r3[(src_row, c)][2] for c in range(3)])) - src_row * cell3)
        for c in range(4):
            if r < 3 and c < 3:
                crop, fx, fy, dx = figure(a3, r3, (r, c), 3)
                heights[r][c] = h(r3, (r, 0))  # each row's own idle -> rows show the same size (the 3x3 back row is drawn ~8 % bigger)
            else:
                crop, fx, fy, dx = figure(a4, r4, (r, c), 4)
                # guard: same scale as that facing's 4x4 idle; cute row: drawn ~8 % bigger-headed than the idles -> shown CUTE_SCALE x
                heights[r][c] = h(r4, (r, 0)) if r < 3 else h(r4, (0, 0)) / CUTE_SCALE
            im = Image.fromarray(crop)
            x = (c + .5) * cw + dx - fx
            y = sole - fy
            out.alpha_composite(im, (int(round(x)), int(round(y))))
    out.save(sys.argv[3])
    print("canvas", S)
    print("aHeight: { " + ", ".join("{ " + ", ".join("%.1ff" % v for v in row) + " }" for row in heights) + " }")
    if len(sys.argv) > 4:
        prev = Image.new("RGBA", (S, S), (222, 200, 160, 255))  # S = this sheet's canvas
        prev.alpha_composite(out)
        prev.convert("RGB").save(sys.argv[4])


if __name__ == "__main__":
    main()
