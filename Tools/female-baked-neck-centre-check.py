"""Head-over-neck centring of the female trickster-baked skins (01/12/2026, user: "idle down assasin toc đang bị hơi lệch ko thẳng với cổ").

usage: python Tools/female-baked-neck-centre-check.py [OUT_PNG]
For each class x shared hairstyle x dir 0 (down) / 4 (up) / 1 / 7: the face centre (face skin of the head layer above the cut, dir 4: the head's
neck run) vs the neck centre of the BODY (its opaque run on the rows just under the cut, where the collar is), px; with OUT_PNG a sheet of the
down views composed as the game draws them, 2x, with a red line through the neck centre and a cyan line through the face centre.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_figures as F  # noqa: E402
import female_baked_split as S  # noqa: E402
import female_baked_write as FW  # noqa: E402


def neck_centre(body, cut):
    """Centre x of the body's neck: mid of the skin run (or the narrowest opaque run) on rows cut+2 .. cut+10."""
    xs_all = []
    sk = F.skin(body)
    for y in range(cut + 2, cut + 11):
        xs = np.nonzero(sk[y])[0]
        if xs.size >= 4:
            xs_all.append((xs.min() + xs.max()) / 2.0)
    if xs_all:
        return float(np.median(xs_all))
    xs = np.nonzero(body[cut + 4, :, 3] > 128)[0]
    return float((xs.min() + xs.max()) / 2.0) if xs.size else None


def face_centre(head, cut, d):
    if d == 4:  # back view: the head's neck strip under the hair
        a = head[cut - 6:cut + 4, :, 3] > 128
        xs = np.nonzero(a.any(0))[0]
        return float((xs.min() + xs.max()) / 2.0) if xs.size else None
    face = S._face_skin(head, cut)
    rows = np.nonzero(face.any(1))[0]
    if not rows.size:
        return None
    # the jaw half of the face (the lower half is symmetric about the chin in front views; bangs cut the upper half unevenly)
    y0 = rows.min() + (rows.max() - rows.min()) // 2
    xs = np.nonzero(face[y0:].any(0))[0]
    return float((xs.min() + xs.max()) / 2.0)


def measure():
    fr = F.male_frame()
    cw, ch = fr["cellW"], fr["cellH"]
    res = {}
    for cls in ("wizard", "assassin", "cleric"):
        b = FW._json("Data/classes/%s/test-skins/trickster-baked/body" % cls)
        c = FW._json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
        body = FW._png(b["sheets"] + "idle")
        for h in c["hair"]:
            head = FW._png(h["sheet"])
            for d in (0, 1, 7, 4):
                cut = fr["cut"][d]
                nc = neck_centre(body[d * ch:(d + 1) * ch], cut)
                fc = face_centre(FW.strip_cell(head, d, cw, ch), cut, d)
                if nc is None:
                    nc = fr["neck"][d][0]
                res[(cls, h["style"], d)] = (fc, nc)
    return res


def main():
    res = measure()
    for (cls, s, d), (fc, nc) in sorted(res.items()):
        print("%-8s h%d d%d face %.1f neck %.1f  off %+.1f" % (cls, s, d, fc or -1, nc or -1, (fc or 0) - (nc or 0)))
    if len(sys.argv) > 1:
        tiles = []
        for cls in ("wizard", "assassin", "cleric"):
            row = []
            for s in range(3):
                cell = FW.compose(cls, 0, s)
                bg = Image.new("RGBA", (406, 510), (214, 196, 160, 255))
                bg.alpha_composite(Image.fromarray(cell))
                im = bg.crop((103, 60, 303, 300)).resize((400, 480), Image.NEAREST)
                dr = ImageDraw.Draw(im)
                fc, nc = res[(cls, s, 0)]
                for x, col in ((nc, (255, 0, 0)), (fc, (0, 200, 255))):
                    if x is not None:
                        X = (x - 103) * 2
                        dr.line([(X, 0), (X, 480)], fill=col, width=1)
                dr.text((4, 4), "%s h%d off %+.1f" % (cls, s, (fc or 0) - (nc or 0)), fill=(0, 0, 0))
                row.append(np.array(im.convert("RGB")))
            tiles.append(np.concatenate(row, 1))
        Image.fromarray(np.concatenate(tiles, 0)).save(sys.argv[1])
        print("wrote", sys.argv[1])


if __name__ == "__main__":
    main()
