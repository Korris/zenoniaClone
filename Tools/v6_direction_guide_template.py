"""v6 direction guide template for ChatGPT (01/12/2026): a canvas the size of a group picture (left4 / right3 / down) with one box per
figure and horizontal LANDMARK lines (crown, eye, chin, shoulder, belt, hem, knee, sole) at the reference proportions in that picture's
pixel space, so ChatGPT draws every direction on the same body lines.

usage: python Tools/v6_direction_guide_template.py <class> <group> OUT.png [--over]
  reference rows (game cell px) = REF below (read on the approved down / right figures, chin->sole scaled as installed); mapped into the
  group picture with the whole figure mapping of its first front dir (female_baked_figures.class_cells infos: y0, k, orig);
  --over: draw the lines over the approved picture itself (proof / measuring a redraw).
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
os.environ.setdefault("FEMALE_ART_KIND", "trickster-v6")
import female_baked_figures as F  # noqa: E402

# game cell rows of the female v6 reference body lines (cell 406 x 510, feet 498)
# V6.2 production standard (docs/sprite-rules.md "Chuẩn tỉ lệ V6.2"): game-cell rows for every class (406 x 510, chin 257, sole 497,
# B = 240): hair top -60 % B, eye -12 %, chin, shoulder +9 %, waist +30 %, crotch +52 %, knee +72 %, shoe top +75 % (standard shoe), sole
_V62 = [("hair top", 113), ("eye", 228), ("chin", 257), ("shoulder", 279), ("waist", 329), ("crotch", 382), ("knee", 430),
        ("shoe top", 437), ("sole", 497)]
REF = {"cleric": _V62, "wizard": _V62, "assassin": _V62, "warrior": _V62, "mechanic": _V62, "archer": _V62}
COLORS = [(255, 0, 0), (255, 140, 0), (200, 0, 200), (0, 120, 255), (0, 170, 0), (0, 160, 160), (120, 80, 0), (150, 75, 0), (0, 0, 0)]

def picture_rows(cls, group):
    cells, infos = F.class_cells(cls, "whole")
    d = F.GROUPS[group][0]
    i = infos[d]
    return [(name, i["orig"][1] + (y - i["y0"]) / i["k"]) for name, y in REF[cls]], infos, F.GROUPS[group]


def make(cls, group, out, over=False):
    rows, infos, ids = picture_rows(cls, group)
    src = os.path.join(F.art_dir(cls, "whole"), group + ".png")
    base = Image.open(src).convert("RGB")
    W, H = base.size
    img = base.copy() if over else Image.new("RGB", (W, H), (255, 255, 255))
    dr = ImageDraw.Draw(img)
    figs = F.figures(src, len(ids))
    origs = F.ORIGINS[os.path.abspath(src)]
    for f, o in zip(figs, origs):
        dr.rectangle([o[0] - 6, rows[0][1] - 20, o[0] + f.shape[1] + 6, rows[-1][1] + 6], outline=(150, 150, 150), width=2)
    for (name, y), c in zip(rows, COLORS):
        y = int(round(y))
        dr.line([(0, y), (W, y)], fill=c, width=2)
        dr.text((6, y - 14), name, fill=c)
    img.save(out)
    print("wrote", out, [(n, round(y)) for n, y in rows])


if __name__ == "__main__":
    make(sys.argv[1], sys.argv[2], sys.argv[3], "--over" in sys.argv)

