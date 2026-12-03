"""Walk / attack guide template for ChatGPT, female V6.2 classes (02/12/2026; same layout as Tools/warrior_v62_walk_guide.py, so the
Warrior measure / row tools read it back): 1536 x 1024, 8 frame boxes per row, V6.2 landmark lines with the class's costume lines
(docs/sprite-rules.md "Chuẩn tỉ lệ V6.2": Wizard skirt hem 54 % / fur boots 33 %, Assassin shorts 45 % / boots 30 %, Cleric hem 52 % /
shoes 25 % of B = chin -> sole).

usage: python Tools/female_v62_motion_guide.py <class> <1|2> OUT.png [PICTURE.png]
"""
import sys

from PIL import Image, ImageDraw

import warrior_v62_walk_guide as G

HEM = {"wizard": ("skirt hem", 0.54, 0.33), "assassin": ("shorts hem", 0.45, 0.30), "cleric": ("skirt hem", 0.52, 0.25)}


def lines_for(cls):
    name, hem, shoe = HEM[cls]
    return [("hair top", -0.60), ("eye", -0.12), ("chin", 0.0), ("shoulder", 0.09), ("waist", 0.30), (name, hem), ("knee", 0.72),
            ("boot top", 1.0 - shoe), ("sole", 1.0)]


def make(cls, n, out, over=None):
    img = Image.open(over).convert("RGB") if over else Image.new("RGB", (G.W, G.H), (255, 255, 255))
    dr = ImageDraw.Draw(img)
    cw = G.W // G.COLS
    for sole, b in G.rows(n):
        chin = sole - b
        top = sole - int(1.75 * b)
        for c in range(G.COLS):
            dr.rectangle([c * cw + 2, top, (c + 1) * cw - 3, sole + 12], outline=(170, 170, 170), width=1)
            dr.text((c * cw + 6, top + 3), "%d" % (c + 1), fill=(90, 90, 90))
        for (name, f), col in zip(lines_for(cls), G.COLORS):
            y = int(round(chin + f * b))
            dr.line([(0, y), (G.W, y)], fill=col, width=1)
            dr.text((2, y - 11), name, fill=col)
    img.save(out)
    print("wrote", out)


if __name__ == "__main__":
    make(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4] if len(sys.argv) > 4 else None)
