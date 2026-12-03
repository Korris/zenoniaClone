"""V6.2 proportion check of an installed layered hero (01/12/2026; docs/sprite-rules.md "Chuẩn tỉ lệ V6.2",
docs/reference/character-trickster-style/proportion-standard-chatgpt-v62.txt).

usage: python Tools/measure-sprite-proportions.py RES CLASS[,CLASS...] [dirs=0,1,2] [--overlay OUT.png]
  RES = <project or build copy>/Assets/Resources (the skin as installed: body.json / class.json of test-skins/trickster-baked)

What it does: composes the idle cell as the game places it (body + head layer + iris plate + collar, Tools/v6_face_measure.compose),
then
  MACHINE rows (PASS / FAIL): sole row, chin row, B = chin -> sole, eye spacing (dir 0 only, both irises by colour / iris plate);
  VISUAL rows: writes an overlay (--overlay) of every class x dir with the V6.2 landmark lines (hair top, eye, chin, shoulder, waist,
  crotch, knee, shoe top, sole) for the reviewer to read on a 2x grid. Hair / coats / hoods / blush hide shoulders, waist, crotch, eye
  outline and cheeks, and every automatic detector tried on this art (01/12) misread them, so those rows are read by eye on the
  overlay, never trusted from a heuristic.
"""
import importlib.util
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
_sp = importlib.util.spec_from_file_location("v6fm", os.path.join(HERE, "v6_face_measure.py"))
FM = importlib.util.module_from_spec(_sp)
_sp.loader.exec_module(FM)

B_STD, SOLE, CHIN = 240.0, 497, 257
# V6.2 (fraction of B below the chin; negative = above). Same for every class; male / female differ only in widths.
LINES = [("hair top", -0.60), ("eye", -0.12), ("chin", 0.0), ("shoulder", 0.09), ("waist", 0.30), ("crotch", 0.52), ("knee", 0.72),
         ("shoe top (std)", 0.75), ("sole", 1.0)]
MACHINE = {  # name: (target px, tolerance px)
    "sole row": (SOLE, 3), "chin row": (CHIN, 5), "B (chin->sole)": (B_STD, 5), "eye spacing (d0)": (0.21 * B_STD, 0.025 * B_STD)}
COLS = [(255, 0, 0), (255, 140, 0), (200, 0, 200), (0, 120, 255), (0, 160, 0), (0, 160, 160), (120, 80, 0), (150, 75, 0), (0, 0, 0)]


def measure(res, cls, d):
    full, head, irism = FM.compose(res, cls, d)
    fm = FM.measure(full, head, cls, irism)
    a = full[..., 3] > 128
    sole = int(np.nonzero(a.any(1))[0].max())
    out = {"sole row": sole}
    if fm is not None:
        out["chin row"] = int(fm["chin"])
        out["B (chin->sole)"] = sole - int(fm["chin"])
        if d == 0 and fm["spacing"]:
            out["eye spacing (d0)"] = float(fm["spacing"])
    return out, full


def overlay(cells, out):
    tiles = []
    for name, full in cells:
        bg = Image.new("RGBA", (406, 510), (214, 196, 160, 255))
        bg.alpha_composite(Image.fromarray(full))
        dr = ImageDraw.Draw(bg)
        for (n, f), c in zip(LINES, COLS):
            y = int(round(CHIN + f * B_STD))
            dr.line([(0, y), (406, y)], fill=c)
            dr.text((2, y - 11), n, fill=c)
        for y in range(80, 505, 10):
            dr.line([(398, y), (406, y)], fill=(60, 60, 60))
        dr.text((150, 70), name, fill=(0, 0, 0))
        tiles.append(bg.crop((23, 60, 383, 505)).resize((720, 890), Image.NEAREST))
    cols = 4
    rows = (len(tiles) + cols - 1) // cols
    o = Image.new("RGB", (720 * cols, 890 * rows), (255, 255, 255))
    for i, t in enumerate(tiles):
        o.paste(t.convert("RGB"), ((i % cols) * 720, (i // cols) * 890))
    o.save(out)


if __name__ == "__main__":
    res, classes = sys.argv[1], sys.argv[2].split(",")
    dirs = [int(x) for x in (sys.argv[3] if len(sys.argv) > 3 and not sys.argv[3].startswith("--") else "0,1,2").split(",")]
    allok, cells = True, []
    print("| class | dir | " + " | ".join(MACHINE) + " | result |")
    print("|---|---|" + "---|" * len(MACHINE) + "---|")
    for cls in classes:
        for d in dirs:
            m, full = measure(res, cls, d)
            cells.append(("%s d%d" % (cls, d), full))
            row, ok = [], True
            for k, (t, tol) in MACHINE.items():
                if k not in m:
                    row.append("-" if k == "eye spacing (d0)" and d != 0 else "MISSING")
                    ok &= not (k != "eye spacing (d0)" or d == 0)
                    continue
                good = abs(m[k] - t) <= tol
                ok &= good
                row.append("%s %s" % (round(m[k], 1), "ok" if good else "FAIL"))
            allok &= ok
            print("| %s | %d | %s | %s |" % (cls, d, " | ".join(row), "PASS" if ok else "FAIL"))
    if "--overlay" in sys.argv:
        overlay(cells, sys.argv[sys.argv.index("--overlay") + 1])
        print("overlay (read shoulder / waist / crotch / knee / shoe / face on it):", sys.argv[sys.argv.index("--overlay") + 1])
    print("OVERALL (machine rows):", "PASS" if allok else "FAIL")
