"""Battlemage cat ATTACK sheet (dark detailed costume, 22/12/2026): key the ChatGPT #00FF00 3x3 sheet, pull its purple back to the
approved hue (the stride sheet the user picked sits at ~274 deg; ChatGPT's attack came out ~282), write RGBA, print the C# cut arrays.
usage: python Tools/astral-cat-dark-attack-prepare.py <attack3x3.png> <out.png> [target_hue=274] [preview.png]"""
import sys, importlib.util
import numpy as np
from PIL import Image

here = __file__.replace("astral-cat-dark-attack-prepare.py", "")
def load(name, file):
    spec = importlib.util.spec_from_file_location(name, here + file)
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m
cut = load("cut", "astral-cat-battlemage-sheet-cut.py")
asm = load("asm", "astral-cat-dark-actions-assemble.py")


def median_hue(rgba):
    hsv = np.asarray(Image.fromarray(np.ascontiguousarray(rgba[..., :3])).convert("HSV")).astype(np.float32)
    h = hsv[..., 0] * 360 / 255
    m = (rgba[..., 3] > 200) & (h > 250) & (h < 345) & (hsv[..., 1] > 77) & (hsv[..., 2] > 64)
    return float(np.median(h[m]))


def main():
    rgba = cut.key_green_soft(np.asarray(Image.open(sys.argv[1]).convert("RGB")))
    target = float(sys.argv[3]) if len(sys.argv) > 3 else 274.0
    before = median_hue(rgba)
    rgba = asm.hue_shift(rgba, target - before)
    print("hue", round(before, 1), "->", round(median_hue(rgba), 1))
    Image.fromarray(rgba).save(sys.argv[2])
    sys.argv = [sys.argv[0], sys.argv[2], "3", "3"] + ([sys.argv[4]] if len(sys.argv) > 4 else [])
    load("meas", "astral-cat-measure-rgba-sheet.py")  # prints boxes / foot / sole / height


if __name__ == "__main__":
    main()
