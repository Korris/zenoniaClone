"""Measure an already-keyed RGBA cat sheet (e.g. the output of astral-cat-dark-actions-assemble.py) with the same rules as
astral-cat-battlemage-sheet-cut.py (own figure + nearest fragments, box +4, foot x, sole) and print the C# arrays.
usage: python Tools/astral-cat-measure-rgba-sheet.py <sheet.png> <rows> <cols> [preview.png]"""
import sys, importlib.util
import numpy as np
from PIL import Image, ImageDraw

spec = importlib.util.spec_from_file_location("cut", __file__.replace("astral-cat-measure-rgba-sheet.py", "astral-cat-battlemage-sheet-cut.py"))
cut = importlib.util.module_from_spec(spec); spec.loader.exec_module(cut)
rgba = np.asarray(Image.open(sys.argv[1]).convert("RGBA"))
rows, cols = int(sys.argv[2]), int(sys.argv[3])
res = cut.measure(rgba, rows, cols)
print("boxes:")
for r in range(rows):
    print("    " + " ".join("new[] { %d, %d, %d, %d }," % tuple(res[(r, c)][0]) for c in range(cols)))
print("foot:", "{ " + ", ".join("{ " + ", ".join(str(res[(r, c)][1]) for c in range(cols)) + " }" for r in range(rows)) + " }")
print("sole:", "{ " + ", ".join("{ " + ", ".join(str(res[(r, c)][2]) for c in range(cols)) + " }" for r in range(rows)) + " }")
print("height:", [[res[(r, c)][2] - res[(r, c)][0][1] - 4 for c in range(cols)] for r in range(rows)])
if len(sys.argv) > 4:
    cell = 340
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (222, 200, 160, 255))
    d = ImageDraw.Draw(sheet)
    for (r, c), (box, foot, sole, m) in res.items():
        crop = rgba[box[1]:box[3], box[0]:box[2]].copy()
        crop[..., 3] = np.where(m[box[1]:box[3], box[0]:box[2]], crop[..., 3], 0)
        im = Image.fromarray(crop)
        sx, sy = c * cell + (cell - im.width) // 2, r * cell + cell - 10 - im.height
        sheet.alpha_composite(im, (max(0, sx), max(0, sy)))
        fx, fy = max(0, sx) + foot - box[0], max(0, sy) + sole - box[1]
        d.line([(fx - 8, fy), (fx + 8, fy)], fill=(255, 0, 0, 255), width=2)
    sheet.save(sys.argv[4])
