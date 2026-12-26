"""Pull the purple of a raw ChatGPT sheet on #00FF00 onto a target hue (per-pixel colour change only, no resampling).
Uses hue_shift / median_hue from astral-cat-dark-actions-assemble.py; the green background (hue 120) is outside the purple band.
usage: python Tools/hue-fix-green-sheet.py <in.png> <out.png> [target=274]"""
import sys, os, importlib.util
import numpy as np
from PIL import Image

here = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("asm", os.path.join(here, "astral-cat-dark-actions-assemble.py"))
asm = importlib.util.module_from_spec(spec); spec.loader.exec_module(asm)
rgb = np.asarray(Image.open(sys.argv[1]).convert("RGB"))
rgba = np.dstack([rgb, np.full(rgb.shape[:2], 255, np.uint8)])
target = float(sys.argv[3]) if len(sys.argv) > 3 else 274.0
before = asm.median_hue(rgba)
out = asm.hue_shift(rgba, target - before)
print("hue", round(before, 1), "->", round(asm.median_hue(out), 1))
Image.fromarray(out[..., :3]).save(sys.argv[2])
