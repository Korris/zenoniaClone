"""Mechanic / Archer `trickster-baked` test skins (30/11/2026): the Warrior baked style, SHARED Warrior heads, class body + weapon.

Art (chat Tan Pham "Vẽ sprite Mechanic" / "Vẽ sprite Archer 2D", designs copied from docs/reference/character-trickster-style/
trickster-lineup-chatgpt-2.png): Assets/ArtLibrary/classes/<class>/trickster-baked/
  body/{down,left4,right3}.png  the class outfit drawn ON the Warrior weaponless bald template body (empty hands, magenta key)
  weapon/<name>.png             the cannon / bow drawn alone, upright
  src/                          every ChatGPT image as downloaded
Pipeline: Tools/class_baked_reference.py (Warrior cells), class_baked_body.py (fit, head offset, body / collar split),
class_baked_gear.py (fists, weapon layer + grips), class_baked_write.py (sheets + body.json / class.json).

usage: python Tools/build-class-baked-skins.py fit <class|all>        fitted cells + fist grid image (scratch, for measuring FISTS)
       python Tools/build-class-baked-skins.py write <class|all>      install sprites + data
       python Tools/build-class-baked-skins.py check <class|all> OUT  composite 8 dirs x hairstyles (as the game draws), + head zoom
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import class_baked_body as CB  # noqa: E402
import class_baked_reference as R  # noqa: E402

ROOT = R.ROOT
CLASSES = ["mechanic", "archer"]
DIR8 = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]


def art_dir(cls):
    return os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-baked")


def fitted(cls, ref=None):
    """[(cell RGBA, (dx, dy) head offset, iou)] per Dir8 dir: the class figures registered on the Warrior bald body cells."""
    ref = ref or R.reference()
    W = R.warrior_module()
    out = []
    hsrc = os.path.join(art_dir(cls), "body-head")
    if os.path.exists(os.path.join(hsrc, "right3.png")):
        # drawn WITH the shared head (30/11 v2: the collar hugs the real head, no gap under the chin): registered on the in-game Warrior
        rows = W.split_rows({"key": "magenta"}, hsrc, cls)
        wc = R.warrior_cells()
        head = R.shared_head_cells(0)
        for i in range(8):
            cell, off, err = CB.fit_with_head(wc[i], rows[i], head[i], int(ref["cuts"][i]))
            out.append((cell, off, err))
        return out
    rows = W.split_rows({"key": "magenta"}, os.path.join(art_dir(cls), "body"), cls)
    for i in range(8):
        cell = CB.fit(ref["Bd"][i], rows[i])
        dx, dy, iou = CB.head_offset(cell, ref["Bd"][i], int(ref["cuts"][i]))
        out.append((cell, (dx, dy), iou))
    return out


def fist_grid(cls, cells, out_png):
    """The 8 fitted cells side by side, 2x, with a 25 px grid and labels: for reading the fist centres (FISTS) by eye."""
    cw, ch = cells[0].shape[1], cells[0].shape[0]
    y0, y1 = 250, 450
    im = Image.new("RGB", (cw * 8 * 2, (y1 - y0) * 2), (90, 90, 90))
    for i, c in enumerate(cells):
        part = Image.fromarray(c[y0:y1]).resize((cw * 2, (y1 - y0) * 2), Image.NEAREST)
        im.paste(part, (i * cw * 2, 0), part)
    d = ImageDraw.Draw(im)
    for i in range(8):
        for x in range(0, cw, 25):
            d.line([(i * cw * 2 + x * 2, 0), (i * cw * 2 + x * 2, im.height)], fill=(0, 255, 255) if x % 100 == 0 else (60, 60, 60))
        d.text((i * cw * 2 + 4, 4), "%d %s" % (i, DIR8[i]), fill=(255, 255, 0))
    for y in range(y0, y1, 25):
        d.line([(0, (y - y0) * 2), (im.width, (y - y0) * 2)], fill=(0, 255, 255) if y % 100 == 0 else (60, 60, 60))
        d.text((2, (y - y0) * 2 + 2), str(y), fill=(255, 255, 255))
    im.save(out_png)


def main():
    cmd = sys.argv[1] if len(sys.argv) > 1 else "write"
    which = sys.argv[2] if len(sys.argv) > 2 else "all"
    classes = CLASSES if which == "all" else [which]
    ref = R.reference()
    for cls in classes:
        cells = fitted(cls, ref)
        print(cls, "head offsets", [c[1] for c in cells], "iou", [round(float(c[2]), 3) for c in cells])
        if cmd == "fit":
            out = sys.argv[3] if len(sys.argv) > 3 else os.path.join(art_dir(cls), "fist-grid.png")
            fist_grid(cls, [c[0] for c in cells], out)
            print("wrote", out)
        elif cmd == "write":
            import class_baked_write as CW
            CW.write(cls, cells, ref)
        elif cmd == "check":
            import class_baked_write as CW
            CW.check(cls, sys.argv[3])


if __name__ == "__main__":
    main()
