"""Approved V6.2 female idle as the game draws it (02/12/2026, walk / attack prep): 8 dirs of Wizard / Assassin / Cleric composed from the
installed layered skin (female_baked_write.compose: back hair, weapons, headless body, shared head, iris, collar) -> one picture per class
(sand background, dirs labelled) to send ChatGPT as the design reference of the walk / attack, and the idle cells reused by the motion tool.

usage: FEMALE_ART_KIND=trickster-v6 FEMALE_RES=D:/temp/zu-copy/Assets/Resources python Tools/female_v62_idle_ref.py OUT_DIR [key]
  key: background colour hex (default sand D6C4A0); writes <class>-idle-8dir.png (+ <class>-idle-<group>.png for down / right3 / left4).
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_write as FW  # noqa: E402

CLASSES = ["wizard", "assassin", "cleric"]
GROUPS = {"down": [0], "right3": [1, 2, 3], "left4": [7, 6, 5, 4]}
NAMES = ["0 down", "1 down-right", "2 right", "3 up-right", "4 up", "5 up-left", "6 left", "7 down-left"]


def idle_cells(cls):
    return [FW.compose(cls, d, 0) for d in range(8)]


def on_bg(cell, bg):
    im = Image.new("RGBA", (cell.shape[1], cell.shape[0]), bg + (255,))
    im.alpha_composite(Image.fromarray(cell))
    return im


def main():
    out = sys.argv[1]
    bg = tuple(int((sys.argv[2] if len(sys.argv) > 2 else "D6C4A0")[i:i + 2], 16) for i in (0, 2, 4))
    os.makedirs(out, exist_ok=True)
    for cls in CLASSES:
        cells = idle_cells(cls)
        y0, y1 = 60, 505  # crop the empty top of the 510 cell
        strip = Image.new("RGB", (406 * 8, y1 - y0 + 24), bg)
        dr = ImageDraw.Draw(strip)
        for d, c in enumerate(cells):
            strip.paste(on_bg(c, bg).crop((0, y0, 406, y1)).convert("RGB"), (d * 406, 24))
            dr.text((d * 406 + 8, 4), NAMES[d], fill=(0, 0, 0))
        strip.save(os.path.join(out, "%s-idle-8dir.png" % cls))
        for g, ids in GROUPS.items():
            im = Image.new("RGB", (406 * len(ids), y1 - y0), bg)
            for i, d in enumerate(ids):
                im.paste(on_bg(cells[d], bg).crop((0, y0, 406, y1)).convert("RGB"), (i * 406, 0))
            im.save(os.path.join(out, "%s-idle-%s.png" % (cls, g)))
        print("wrote", cls)


if __name__ == "__main__":
    main()
