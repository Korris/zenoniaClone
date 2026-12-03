"""Foot-placement diagram for ChatGPT walk sheets (02/12/2026, user: walks where "only the LEFT leg or only the RIGHT leg steps"): same
1536 x 1024 layout as the motion guide (Tools/warrior_v62_walk_guide.py rows), per frame cell two feet on the sole line: BLUE = anatomical
LEFT foot, RED = anatomical RIGHT foot; filled = on the ground, hollow = lifted (drawn higher by the lift). 8 frames = two steps:
f1 contact left forward, f2 down, f3 passing (right lifted), f4 up, f5 contact RIGHT forward, f6 down, f7 passing (left lifted), f8 up.
Positions are projected for the facing (Dir8): "forward" moves along the walking direction on screen, the left foot sits on the
character's left side.

usage: python Tools/female_v62_feet_guide.py OUT.png <dir> [<dir2>]     (1 or 2 rows, Dir8 numbers 0-7)
"""
import sys

import numpy as np
from PIL import Image, ImageDraw

import warrior_v62_walk_guide as G

# screen facing vector (x right, y down) per Dir8: 0 down, 1 down-right, 2 right, 3 up-right, 4 up, 5 up-left, 6 left, 7 down-left
FACE = {0: (0, 1), 1: (0.75, 0.66), 2: (1, 0), 3: (0.75, -0.66), 4: (0, -1), 5: (-0.75, -0.66), 6: (-1, 0), 7: (-0.75, 0.66)}
NAMES = ["0 XUONG", "1 CHEO XUONG-PHAI", "2 PHAI", "3 CHEO LEN-PHAI", "4 LEN", "5 CHEO LEN-TRAI", "6 TRAI", "7 CHEO XUONG-TRAI"]
# (left foot along, left lift, right foot along, right lift) in units of the half stride; lift in px of the guide
CYCLE = [(1.0, 0, -1.0, 0), (0.5, 0, -0.5, 8), (0.0, 0, 0.0, 16), (-0.5, 0, 0.6, 6),
         (-1.0, 0, 1.0, 0), (-0.5, 8, 0.5, 0), (0.0, 16, 0.0, 0), (0.6, 6, -0.5, 0)]


def draw(out, dirs):
    img = Image.new("RGB", (G.W, G.H), (255, 255, 255))
    dr = ImageDraw.Draw(img)
    cw = G.W // G.COLS
    for (sole, b), d in zip(G.rows(len(dirs)), dirs):
        fx, fy = FACE[d]
        # screen-plane stride: depth (y) is foreshortened 0.5; half stride ~ 0.11 B sideways views
        half = 0.11 * b
        ax, ay = fx * half, fy * half * 0.5
        lx, ly = fy, -fx  # the character's left side on screen
        side = 0.07 * b
        dr.text((4, sole - int(1.75 * b) + 16), NAMES[d], fill=(0, 0, 0))
        for c, (la, ll, ra, rl) in enumerate(CYCLE):
            cx = c * cw + cw / 2.0
            dr.line([(c * cw + 4, sole), ((c + 1) * cw - 4, sole)], fill=(160, 160, 160))
            dr.text((c * cw + 6, sole + 14), "f%d" % (c + 1), fill=(0, 0, 0))
            for along, lift, sgn, col in ((la, ll, 1, (0, 90, 255)), (ra, rl, -1, (230, 0, 0))):
                x = cx + ax * along + sgn * lx * side
                y = sole + ay * along + sgn * ly * side * 0.5 - lift
                r = 9
                box = [x - r * 1.4, y - r * 0.7, x + r * 1.4, y + r * 0.7]
                if lift:
                    dr.ellipse(box, outline=col, width=3)
                    dr.line([(x, y + r * 0.7), (x, y + lift)], fill=col)
                else:
                    dr.ellipse(box, fill=col)
        dr.text((G.W - 330, sole - int(1.75 * b) + 16), "BLUE = LEFT foot, RED = RIGHT foot", fill=(0, 0, 0))
    img.save(out)
    print("wrote", out)


if __name__ == "__main__":
    draw(sys.argv[1], [int(a) for a in sys.argv[2:]])
