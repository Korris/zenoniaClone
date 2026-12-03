"""Left vs right head size check of the female trickster-baked skins (01/12/2026, user: "idle right ... dau to hon idle trai").

usage: python Tools/female-baked-left-right-check.py OUT_PNG [shots dir]
Per class (rows) and shared hairstyle 0/1/2: dir 6 (left) beside dir 2 (right), then 7 / 1 (diagonals), as the game draws them (offline
compose, or the in-game captures of Tools/capture-female-baked-ingame.sh when a shots dir is given), head crop 2x, with the measured
eye -> chin distance and head width (px of the 406 x 510 cell) printed under each pair; also printed to stdout.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_split as S  # noqa: E402
import female_baked_figures as F  # noqa: E402

RES = os.path.join(F.ROOT, "Assets/Resources/Sprites/heroes/heads/female-v1")
PAIRS = [(6, 2), (7, 1)]


def head_metrics(style, d, cut):
    """(head height crown -> chin, face width) of shared head `style`, dir d, px of the cell (female_baked_split.head_height)."""
    h = np.array(Image.open(os.path.join(RES, "head-%d.png" % style)).convert("RGBA"))[:, d * 406:(d + 1) * 406]
    hh = S.head_height(h, cut)
    face = S._face_skin(h, cut)
    xs = np.nonzero(face.any(0))[0]
    return hh, (xs.max() - xs.min() + 1) if xs.size else 0


def main():
    import female_baked_write as FW
    out = sys.argv[1]
    shots = sys.argv[2] if len(sys.argv) > 2 else None
    fr = F.male_frame()
    names = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
    rows = []
    for cls in ("wizard", "assassin", "cleric"):
        c = FW._json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
        tiles = []
        for s in range(3):
            shared = [int(os.path.basename(h["sheet"]).split("-")[1]) for h in c["hair"] if h["style"] == s][0]
            for l, r in PAIRS:
                pair = []
                for d in (l, r):
                    if shots:
                        im = np.array(Image.open(os.path.join(shots, "%s-h%d-%s_1.png" % (cls, s, names[d]))).convert("RGB").crop((500, 80, 780, 360)))
                    else:
                        cell = FW.compose(cls, d, s)
                        bg = Image.new("RGBA", (406, 510), (214, 196, 160, 255))
                        bg.alpha_composite(Image.fromarray(cell))
                        im = np.array(bg.convert("RGB"))[60:300, 83:323]
                    pair.append(np.array(Image.fromarray(im).resize((260, 260), Image.NEAREST)))
                ecl, wl = head_metrics(shared, l, fr["cut"][l])
                ecr, wr = head_metrics(shared, r, fr["cut"][r])
                t = Image.fromarray(np.concatenate(pair, 1))
                dr = ImageDraw.Draw(t)
                txt = "%s h%d  %s|%s  head h %.0f|%.0f  face w %d|%d" % (cls[:3], s, names[l], names[r], ecl or 0, ecr or 0, wl, wr)
                dr.rectangle([0, 240, 520, 260], fill=(0, 0, 0))
                dr.text((4, 244), txt, fill=(255, 255, 0))
                print(txt)
                tiles.append(np.array(t))
        rows.append(np.concatenate(tiles, 1))
    Image.fromarray(np.concatenate(rows, 0)).save(out)
    print("wrote", out)


if __name__ == "__main__":
    main()
