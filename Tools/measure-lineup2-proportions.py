"""Body proportions of the 6 lineup-2 heroes (docs/reference/character-trickster-style/trickster-lineup-chatgpt-2.png, the proportion standard
since 01/12/2026) vs the 6 in-game trickster-baked idle-down cells (Warrior / Mechanic / Archer male, Wizard / Assassin / Cleric female).

usage: python Tools/measure-lineup2-proportions.py OUT_DIR
Per figure (facing down), px and % of H = hair top -> sole (skull top is hidden by hair, so the head is measured on the face):
  chin    hair top -> chin (bottom of the face skin)          face_w   widest row of the face skin
  eye     iris row (darkest blob inside the face) -> chin     shoulder width of the figure 0.10 H under the chin, central part only
  leg     crotch -> sole (lowest row where the figure splits into 2 legs, between the shoes and the chin)
  shoe    sole -> top of the shoes (shoe height: rows from the sole up while the 2 feet stay apart and wide)
Writes OUT_DIR/proportions.txt (table + lineup averages) and OUT_DIR/lineup-vs-ingame-baseline.png (12 figures, one baseline, same H,
guide lines at hair top, chin, shoulders, crotch, sole).
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_figures as F  # noqa: E402

ROOT = F.ROOT
LINEUP = os.path.join(ROOT, "docs/reference/character-trickster-style/trickster-lineup-chatgpt-2.png")
NAMES = ["warrior", "wizard", "assassin", "mechanic", "cleric", "archer"]
COLS = [(110, 400), (395, 760), (745, 1095), (1095, 1450), (1450, 1800), (1800, 2130)]  # lineup x ranges


def lineup_figures():
    im = np.array(Image.open(LINEUP).convert("RGB")).astype(np.int32)
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    key = (np.minimum(r, b) - g > 90)
    out = {}
    for n, (x0, x1) in zip(NAMES, COLS):
        sub = im[:, x0:x1]
        a = ~key[:, x0:x1]
        a = ndimage.binary_opening(a, iterations=1)
        rgba = np.dstack([sub, a * 255]).astype(np.uint8)
        out[n] = rgba
    return out


def ingame_cells():
    import class_baked_reference as R
    import class_baked_write as CW
    import female_baked_write as FW
    out = {"warrior": R.warrior_cells()[0]}
    for c in ("mechanic", "archer"):
        out[c] = CW.compose(c, 0)[0]
    for c in ("wizard", "assassin", "cleric"):
        out[c] = FW.compose(c, 0, 0)
    return out


def measure(rgba, name=""):
    a = rgba[..., 3] > 128
    lab, n = ndimage.label(a)
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    a = lab == (int(np.argmax(sizes)) + 1)  # the figure (weapons touching it stay; detached pieces go)
    ys = np.nonzero(a.any(1))[0]
    top, sole = ys.min(), ys.max()
    H = float(sole - top)
    sk = F.skin(rgba) & a
    sk[int(top + 0.5 * H):] = False
    l2, n2 = ndimage.label(sk)
    sz = ndimage.sum(sk, l2, range(1, n2 + 1))
    # the face = the biggest skin blob whose top is in the upper 32 % (a hand on a staff can be bigger but sits lower)
    best = None
    for i, sl in enumerate(ndimage.find_objects(l2), 1):
        if sl is not None and sl[0].start < top + 0.32 * H and (best is None or sz[i - 1] > sz[best - 1]):
            best = i
    face = ndimage.binary_fill_holes(l2 == (best or (int(np.argmax(sz)) + 1)))
    fy = np.nonzero(face.any(1))[0]
    chin = fy.max()
    fw = int(face.sum(1).max())
    fx = np.nonzero(face.any(0))[0]
    cx = (fx.min() + fx.max()) / 2.0
    # eye row: darkest px inside the face box, upper 70 %
    rgb = rgba[..., :3].astype(np.float32).sum(-1)
    box = np.zeros(a.shape, bool)
    box[fy.min():fy.min() + int(0.75 * (chin - fy.min())), fx.min():fx.max() + 1] = True
    inside = ndimage.binary_fill_holes(face) & box & ~F.skin(rgba)
    eye = None
    if inside.sum() > 10:
        yy = np.nonzero(inside)[0]
        eye = float(np.median(yy))
    # shoulder: width of the figure 0.10 H under the chin, inside +-1.6 face widths of the face centre (weapons outside ignored)
    ys_ = int(chin + 0.10 * H)
    row = a[ys_, int(max(0, cx - 1.6 * fw)):int(cx + 1.6 * fw)]
    xs = np.nonzero(row)[0]
    shoulder = int(xs.max() - xs.min() + 1) if xs.size else 0
    # crotch: scanning up from the sole, the first row (above the shoes) where the central column band is empty between 2 legs
    crotch = None
    for y in range(sole - 3, int(chin + 0.2 * H), -1):
        band = a[y, int(cx - 0.4 * fw):int(cx + 0.4 * fw)]
        if band.size and band[len(band) // 2 - 1:len(band) // 2 + 2].any():
            crotch = y
            break
    # shoe: from the sole up while the figure is wider than 1.3 face widths in the central band (the 2 shoes)
    shoe = 0
    for y in range(sole, int(sole - 0.25 * H), -1):
        r = a[y, int(cx - 1.2 * fw):int(cx + 1.2 * fw)]
        xs = np.nonzero(r)[0]
        if xs.size and xs.max() - xs.min() > 1.2 * fw:
            shoe = sole - y
        else:
            break
    return dict(top=int(top), sole=int(sole), H=H, chin=int(chin), head=float(chin - top), face_w=fw, cx=cx,
                eye_chin=(chin - eye) if eye else None, shoulder=shoulder, crotch=crotch, leg=(sole - crotch) if crotch else None,
                shoe=shoe)


def pct(v, H):
    return "%5.1f" % (100.0 * v / H) if v else "  -  "


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    lu = {n: measure(f, n) for n, f in lineup_figures().items()}
    ig = {n: measure(c, n) for n, c in ingame_cells().items()}
    lines = ["# Proportions, % of H (hair top -> sole); lineup-2 = standard (01/12/2026)",
             "%-9s %-7s %6s %6s %6s %6s %6s %6s %6s" % ("hero", "src", "H px", "head", "face_w", "eye-ch", "should", "leg", "shoe")]
    keys = ["head", "face_w", "eye_chin", "shoulder", "leg", "shoe"]
    for n in NAMES:
        for src, d in (("lineup", lu[n]), ("ingame", ig[n])):
            lines.append("%-9s %-7s %6.0f " % (n, src, d["H"]) + " ".join("%6s" % pct(d[k], d["H"]) for k in keys))
    male, fem = ["warrior", "mechanic", "archer"], ["wizard", "assassin", "cleric"]
    for grp, names in (("lineup male avg", male), ("lineup female avg", fem), ("lineup all avg", NAMES)):
        vals = []
        for k in keys:
            v = [100.0 * lu[n][k] / lu[n]["H"] for n in names if lu[n][k]]
            vals.append("%6.1f" % np.mean(v) if v else "   -  ")
        lines.append("%-17s %6s " % (grp, "") + " ".join(vals))
    lines.append("")
    lines.append("deviation in-game - lineup (percentage points of H):")
    for n in NAMES:
        dv = []
        for k in keys:
            a_, b_ = ig[n][k], lu[n][k]
            dv.append("%+6.1f" % (100.0 * a_ / ig[n]["H"] - 100.0 * b_ / lu[n]["H"]) if a_ and b_ else "   -  ")
        lines.append("%-9s " % n + " ".join(dv))
    txt = "\n".join(lines)
    open(os.path.join(out, "proportions.txt"), "w", encoding="utf-8").write(txt + "\n")
    print(txt)
    with open(os.path.join(out, "proportions.json"), "w") as fh:
        json.dump({"lineup": lu, "ingame": ig}, fh, indent=1, default=float)
    # baseline sheet: every figure scaled to H = 400 px, soles on one line
    HT = 400
    figs = []
    for n in NAMES:
        for src, img, d in (("lineup", lineup_figures()[n], lu[n]), ("ingame", ingame_cells()[n], ig[n])):
            k = HT / d["H"]
            crop = img[d["top"]:d["sole"] + 1]
            xs = np.nonzero((crop[..., 3] > 128).any(0))[0]
            crop = crop[:, max(0, int(d["cx"] - 1.9 * d["face_w"])):int(d["cx"] + 1.9 * d["face_w"])]
            im = Image.fromarray(crop).resize((max(1, int(crop.shape[1] * k)), HT + 1), Image.LANCZOS)
            tile = Image.new("RGB", (int(3.8 * d["face_w"] * k) + 4, HT + 40), (214, 196, 160))
            tile.paste(im, (2, 20), im)
            dr = ImageDraw.Draw(tile)
            for y, col in ((d["top"], (0, 0, 0)), (d["chin"], (255, 0, 0)), (d["chin"] + 0.10 * d["H"], (0, 140, 255)),
                           (d["crotch"], (0, 170, 0)), (d["sole"], (0, 0, 0))):
                if y is None:
                    continue
                Y = 20 + (y - d["top"]) * k
                dr.line([(0, Y), (tile.width, Y)], fill=col)
            dr.text((3, 3), "%s %s" % (n, src), fill=(0, 0, 0))
            figs.append(np.array(tile))
    hmax = max(f.shape[0] for f in figs)
    sheet = np.concatenate([np.pad(f, ((0, hmax - f.shape[0]), (0, 6), (0, 0)), constant_values=255) for f in figs], 1)
    Image.fromarray(sheet).save(os.path.join(out, "lineup-vs-ingame-baseline.png"))
    print("wrote", out)


if __name__ == "__main__":
    main()
