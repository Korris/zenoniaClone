"""Side-by-side at the same height: design cat | in-game sheet cat idle | design rabbit | rabbit sheet idle (and optional extra sheets).
usage: python make-design-vs-game-strip.py out.png [extra_cat_sheet_on_green.png rows cols ...]"""
import sys, importlib.util
import numpy as np
from PIL import Image
spec = importlib.util.spec_from_file_location("cut", r"D:\zenoniaClone\Tools\astral-cat-battlemage-sheet-cut.py")
cut = importlib.util.module_from_spec(spec); spec.loader.exec_module(cut)
R = "D:\\zenoniaClone\\"
design = Image.open(R + r"docs\reference\art-direction\astral-kin-style-bible\6animal\designa6animal.png").convert("RGBA")


def idle(rgba, rows, cols):
    box, foot, sole, m = cut.measure(rgba, rows, cols)[(0, 0)]
    c = rgba[box[1]:box[3], box[0]:box[2]].copy()
    c[..., 3] = np.where(m[box[1]:box[3], box[0]:box[2]], c[..., 3], 0)
    return Image.fromarray(c)


tiles = [design.crop((548, 5, 935, 465)),
         idle(np.asarray(Image.open(R + r"Assets\Resources\Sprites\astral-kin\battlemage-cat-actions.png").convert("RGBA")), 4, 4),
         design.crop((1060, 470, 1450, 975)),
         idle(np.asarray(Image.open(R + r"Assets\Resources\Sprites\astral-kin\mechanic-rabbit-stride.png").convert("RGBA")), 3, 3)]
args = sys.argv[2:]
while args:
    p, r, c = args[0], int(args[1]), int(args[2]); args = args[3:]
    tiles.insert(2, idle(cut.key_green_soft(np.asarray(Image.open(p).convert("RGB"))), r, c))
H = 520
tiles = [t.resize((round(t.width * H / t.height), H), Image.LANCZOS) for t in tiles]
out = Image.new("RGBA", (sum(t.width for t in tiles) + 20 * len(tiles) + 10, H + 20), (200, 200, 200, 255))
x = 10
for t in tiles:
    out.alpha_composite(t, (x, 10)); x += t.width + 20
out.convert("RGB").save(sys.argv[1])
