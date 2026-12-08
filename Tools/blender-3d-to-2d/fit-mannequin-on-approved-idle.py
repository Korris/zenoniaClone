"""Fit check: the 3D mannequin (idle stance) over the approved in-game Warrior idle, same 406 x 510 cell.

  blender -b --factory-startup -P render-chibi-walk-8dir-layers.py -- RENDER_DIR template idle dirs=0,1,2,3,4
  python fit-mannequin-on-approved-idle.py RENDER_DIR OUT.png [dirs]

Writes OUT.png: per dir the idle (as the game composes it: headless body + shared head, no weapons) with the
mannequin outline in cyan, 2x; prints per-band silhouette widths (idle vs mannequin) below the chin so every
body part (neck, hood, shoulders, chest, belt, shorts, knees, socks, shoes, arms) is tuned in ONE pass.
Reads the build copy (WARRIOR_RES, default D:/temp/zu-copy/Assets/Resources) through warrior-v64-walk-proof.py.
"""
import importlib.util
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
spec = importlib.util.spec_from_file_location("proof", os.path.join(TOOLS, "warrior-v64-walk-proof.py"))
P = importlib.util.module_from_spec(spec)
spec.loader.exec_module(P)

BANDS = [("hood/collar", 255, 285), ("shoulder", 285, 300), ("chest", 300, 330), ("belt", 330, 350),
         ("shorts", 350, 400), ("knee", 400, 430), ("sock", 430, 450), ("shoe", 450, 497)]


def silhouette(img):
    return np.asarray(img.convert("RGBA"))[..., 3] > 128


def band_width(m, y0, y1):
    """Median over rows of (rightmost - leftmost) opaque px."""
    ws = []
    for y in range(y0, y1):
        xs = np.nonzero(m[y])[0]
        if len(xs):
            ws.append(xs.max() - xs.min() + 1)
    return int(np.median(ws)) if ws else 0


def main():
    rd, out = sys.argv[1], sys.argv[2]
    dirs = [int(x) for x in (sys.argv[3] if len(sys.argv) > 3 else "0,1,2,3,4").split(",")]
    tiles = []
    print("band          " + "  ".join("d%d idle/3d" % d for d in dirs))
    rows = {b[0]: [] for b in BANDS}
    for d in dirs:
        idle = P.compose("idle", d, 0, weapons=False)
        man = Image.open(os.path.join(rd, "tmpl", "d%d_f0.png" % d)).convert("RGBA")
        mi, mm = silhouette(idle), silhouette(man)
        for name, y0, y1 in BANDS:
            rows[name].append("%4d/%-4d" % (band_width(mi, y0, y1), band_width(mm, y0, y1)))
        edge = np.asarray(Image.fromarray((mm * 255).astype("uint8")).filter(ImageFilter.FIND_EDGES)) > 0
        bg = Image.new("RGBA", idle.size, (214, 196, 160, 255))
        bg.alpha_composite(idle)
        a = np.asarray(bg).copy()
        a[edge] = (0, 200, 255, 255)
        t = Image.fromarray(a).crop((60, 90, 346, 510))
        dr = ImageDraw.Draw(t)
        for _, y0, _ in BANDS:
            dr.line((0, y0 - 90, 8, y0 - 90), fill=(255, 0, 0, 255))
        tiles.append(t.resize((t.width * 2, t.height * 2), Image.NEAREST))
    for name, _, _ in BANDS:
        print("%-13s " % name + "  ".join(rows[name]))
    sheet = Image.new("RGBA", (sum(t.width for t in tiles), tiles[0].height))
    x = 0
    for t in tiles:
        sheet.paste(t, (x, 0))
        x += t.width
    sheet.save(out)
    print("wrote", out)


main()
