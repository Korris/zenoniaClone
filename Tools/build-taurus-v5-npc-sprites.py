"""Willowbrook Village (Taurus V5) NPCs: cut ChatGPT's 6-NPC lineup into the TownNpc sheet format.

TownNpc (Assets/Scripts/TownNpc.cs) reads Sprites/village/npcs/<id>.png as a grid of 192 px cells at 8 px per world
unit, pivot bottom-centre, sliced 4 x 3 by texture size (these sheets: 256 px cells): 4 idle frames per row, rows = facing down / left / right (only NpcDef.Facing's row is drawn,
all six face down). The portrait is <id>_face.png, 152 x 152, transparent (NpcDialogueBox, quest dialogue).

Usage:
  python Tools/build-taurus-v5-npc-sprites.py check LINEUP.png OUT_PREVIEW.png   # cut + contact sheet, writes nothing in Resources
  python Tools/build-taurus-v5-npc-sprites.py write LINEUP.png                   # writes the 6 sheets + faces

The lineup: 1 row of 6 full-body characters (ORDER) on flat #00FF00. EVERY adult NPC is scaled to HERO_PX x HEIGHT[id], the hero's
height on screen (user 27/11: "NPCs in proportion to the houses, not tiny people": an adult is never shorter than the hero; only children /
small creatures may be). Idle = 4 frames of code breathing:
vertical stretch about the feet (like the RO Fantasy hero's 1.6 s +-0.75 % breath), resampled from the big source each frame.
"""
import sys
import numpy as np
from scipy import ndimage
from PIL import Image

ORDER = ["elderRowan", "tauBram", "cardMaster", "tauLumi", "tauMira", "tauFinn"]
OUT_DIR = "Assets/Resources/Sprites/village/npcs/"
CELL, FEET_Y = 256, 253          # feet row inside the cell (2 px air for the bilinear edge); TownNpc slices 4 x 3 by texture size
HERO_PX = 226                    # the hero in game, hair top to sole: 94 px at 1280x720 (3.33 px per unit) = 28.2 units x 8 px
BREATH = [1.0, 1.006, 1.012, 1.006]
FACE_PX = 152
# height factor vs the hero (coordinator 27/11: adults as tall as the hero or a bit taller; strong smith + spear guard +9 %;
# the stooped elder at most ~5 % shorter; only children / small creatures below that)
HEIGHT = {"elderRowan": 0.96, "tauBram": 1.09, "tauFinn": 1.09, "cardMaster": 1.01, "tauLumi": 1.0, "tauMira": 1.0}


def key_green(rgb):
    """Alpha from distance to #00FF00 + despill (green kept at max(r, b) on the soft rim)."""
    a = rgb.astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    spill = g - np.maximum(r, b)                       # how green-dominant a pixel is
    alpha = np.clip(1.0 - (spill - 60.0) / 90.0, 0.0, 1.0)  # >150 dominant = background, <60 = opaque
    g2 = np.where(spill > 0, np.minimum(g, np.maximum(r, b) + 0.25 * np.clip(spill, 0, 40)), g)
    out = np.dstack([r, g2, b, alpha * 255.0])
    out[alpha < 0.08] = 0
    return out.clip(0, 255).astype(np.uint8)


def figures(rgba):
    """Bounding boxes of the 6 figures: columns with opaque pixels, split at the widest empty gaps."""
    al = rgba[..., 3] > 128
    cols = al.sum(0) > 2
    runs, x = [], 0
    w = len(cols)
    while x < w:
        if cols[x]:
            s = x
            while x < w and cols[x]:
                x += 1
            runs.append([s, x])
        else:
            x += 1
    while len(runs) > len(ORDER):                       # merge across the smallest gap (props split from a body)
        gaps = [runs[i + 1][0] - runs[i][1] for i in range(len(runs) - 1)]
        i = int(np.argmin(gaps))
        runs[i:i + 2] = [[runs[i][0], runs[i + 1][1]]]
    counts = al.sum(0)
    while len(runs) < len(ORDER):                       # two figures touch (a bag, a cape): split the widest run at its thinnest column
        i = int(np.argmax([r[1] - r[0] for r in runs]))
        x0, x1 = runs[i]
        m0, m1 = x0 + (x1 - x0) // 5, x1 - (x1 - x0) // 5
        cut_x = m0 + int(np.argmin(counts[m0:m1]))
        runs[i:i + 1] = [[x0, cut_x], [cut_x, x1]]
    if len(runs) != len(ORDER):
        raise SystemExit("found %d figures, want %d" % (len(runs), len(ORDER)))
    # each connected blob belongs to the figure whose column run holds its centre: a cape tip of the neighbour stays out
    lab, n = ndimage.label(rgba[..., 3] > 0)
    centres = ndimage.center_of_mass(np.ones_like(lab), lab, range(1, n + 1))
    owner = np.zeros(n + 1, int) - 1
    for k, (cy, cx) in enumerate(centres, 1):
        for i, (x0, x1) in enumerate(runs):
            if x0 <= cx < x1:
                owner[k] = i
    boxes, masks = [], []
    for i, _ in enumerate(runs):
        m = owner[lab] == i
        ys, xs = np.nonzero(m)
        boxes.append((int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1))
        masks.append(m)
    return boxes, masks


def premul_resize(img, size):
    a = np.asarray(img).astype(np.float32) / 255.0
    a[..., :3] *= a[..., 3:4]
    big = Image.fromarray((a * 255).astype(np.uint8), "RGBA").resize(size, Image.LANCZOS)
    b = np.asarray(big).astype(np.float32) / 255.0
    al = np.clip(b[..., 3:4], 1e-4, 1)
    b[..., :3] = np.clip(b[..., :3] / al, 0, 1)
    b[b[..., 3] < 0.02] = 0
    rim = b[..., 3] < 0.98                               # Lanczos lobes leave the key colour on the soft rim (Sổ lỗi 21/11 icons)
    b[..., 1] = np.where(rim, np.minimum(b[..., 1], np.maximum(b[..., 0], b[..., 2])), b[..., 1])
    return Image.fromarray((b * 255).astype(np.uint8), "RGBA")


def cut(lineup_path):
    src = np.asarray(Image.open(lineup_path).convert("RGB"))
    rgba = key_green(src)
    boxes, masks = figures(rgba)
    heights = [b[3] - b[1] for b in boxes]
    out = {}
    for npc, (x0, y0, x1, y1), m in zip(ORDER, boxes, masks):
        own = rgba * m[..., None]
        fig = Image.fromarray(np.ascontiguousarray(own[y0:y1, x0:x1]), "RGBA")
        scale = HERO_PX * HEIGHT.get(npc, 1.0) / float(y1 - y0)
        sheet = Image.new("RGBA", (CELL * 4, CELL * 3), (0, 0, 0, 0))
        for f, sy in enumerate(BREATH):
            w = max(1, round(fig.width * scale))
            h = max(1, round(fig.height * scale * sy))
            if h > FEET_Y or w > CELL:
                raise SystemExit("%s does not fit the cell: %dx%d" % (npc, w, h))
            small = premul_resize(fig, (w, h))
            for row in range(3):  # left / right rows copy the front pose (every Taurus NPC faces down)
                sheet.alpha_composite(small, (f * CELL + (CELL - w) // 2, row * CELL + FEET_Y - h))
        # face: square around the head, top of the figure down to 0.46 of its height, then 152 px
        side = int(round((y1 - y0) * 0.46))
        cx = (x0 + x1) // 2
        col = own[y0:y0 + side // 2, x0:x1, 3] > 128     # head centre = centre of the opaque columns of the top quarter
        xs = np.nonzero(col.any(0))[0]
        if len(xs):
            cx = x0 + (xs.min() + xs.max()) // 2
        pad = np.zeros((side + 40, side + 40, 4), np.uint8)
        fx0, fy0 = cx - side // 2, y0 - 20
        sx0, sy0 = max(0, fx0), max(0, fy0)
        sx1, sy1 = min(rgba.shape[1], fx0 + side + 40), min(rgba.shape[0], fy0 + side + 40)
        pad[sy0 - fy0:sy1 - fy0, sx0 - fx0:sx1 - fx0] = own[sy0:sy1, sx0:sx1]
        face = premul_resize(Image.fromarray(pad[:side + 20, 20:side + 20], "RGBA"), (FACE_PX, FACE_PX))
        out[npc] = (sheet, face, h)
    print("drawn heights px %s -> game px %s each" % (heights, [round(HERO_PX * HEIGHT.get(n, 1.0)) for n in ORDER]))
    return out


def preview(out, path):
    """Each NPC frame 0 at x3 (nearest) + its face, on grass-ish and dark backgrounds."""
    n = len(out)
    W = CELL * 2
    img = Image.new("RGBA", (W * n, CELL * 2 + FACE_PX + 20), (70, 72, 80, 255))
    grass = Image.new("RGBA", (W * n, CELL * 2), (200, 180, 140, 255))
    img.alpha_composite(grass, (0, 0))
    for i, (npc, (sheet, face, _)) in enumerate(out.items()):
        fr = sheet.crop((0, 0, CELL, CELL)).resize((CELL * 2, CELL * 2), Image.NEAREST)
        img.alpha_composite(fr, (i * W, 0))
        img.alpha_composite(face, (i * W + (W - FACE_PX) // 2, CELL * 2 + 10))
    img.save(path)


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    mode, lineup = sys.argv[1], sys.argv[2]
    out = cut(lineup)
    if mode == "check":
        preview(out, sys.argv[3])
    elif mode == "write":
        for npc, (sheet, face, _) in out.items():
            sheet.save(OUT_DIR + npc + ".png")
            face.save(OUT_DIR + npc + "_face.png")
            print("wrote", npc)
    else:
        raise SystemExit(__doc__)


if __name__ == "__main__":
    main()
