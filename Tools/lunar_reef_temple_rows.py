"""Collision of Lunar Reef Temple (72 x 48, 05/12/2026), read by Tools/build-willowbrook-village-painted.py rows reef. Same painted pipeline as
Tools/celestial_archery_grounds_rows.py, retuned for the sea floor (ChatGPT master 3, "nền biển", no paving).

Walkable on the painting: pale rippled sand (the reception hall, the sand trails, the three hunting shelves, the altar terrace) and the boss court's worn
jade-grey sunken slabs. Solid: the deep-blue trench cliffs, coral heads / anemones / giant shells, the white-jade pillars, arches, balustrades, the closed
shell gate and the altar. Rows start from a per-pixel colour classifier on the INSTALLED ground (32 px / tile sample): ground = sand (warm, light, low-mid
saturation) or court slab (cool light grey-teal, low saturation, not the brighter pillars); a tile opens when >= OPEN_FRAC of it is ground. Then hand overrides
read on the zoomed solids crops, in order: FORCE_SOLID, FORCE_OPEN, POST_SOLID. Last: every open tile not connected to START is closed, the 3 HUD rows and the
border are solid. Portal = the floor row y 33 north of the shell gate crest (to Nacreveil Palace). No footprint / occluder pass: pillars and arches stand on the shelf rims.  p ground  T solid.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "cancer", "lunar-reef-temple", "ground", "lunar-reef-temple-ground-full.jpg")
LAYOUT = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "cancer", "lunar-reef-temple", "lunar-reef-temple-layout-ground.png")
W, H = 72, 48
OPEN_FRAC = 0.55
START = (11, 30)       # LunarReefTempleMap.GateArrival (reception floor north of the shell gate; portal row y 33)

# (x0, y0, x1, y1) inclusive tile rects, read on the zoomed solids crops (docs/reference/world-design/lunar-reef-temple/lunar-reef-temple-solids-full.jpg)
FORCE_SOLID = []
FORCE_OPEN = []
POST_SOLID = []
EDGE_OPEN = []


def classify():
    """Per tile share of walkable ground (sand or court slab) on the installed painting (the master layout until the windows are installed)."""
    import cv2
    src = PAINTING if os.path.exists(PAINTING) else LAYOUT
    im = Image.open(src).convert("RGB").resize((W * 32, H * 32), Image.LANCZOS)
    a = cv2.GaussianBlur(np.asarray(im).astype(np.float32), (0, 0), 1.2)
    hsv = cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_RGB2HSV)
    hue, sat, val = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    # V4 reef floor (ChatGPT master 4, "dưới đáy biển"): worn teal reef stone + low algae, hue 175-205, value > 0.5; the trench cliffs are darker (value < 0.47) and
    # more saturated, coral / anemones / pillars leave the hue band (violet, pink, white-jade)
    ground = (hue > 172) & (hue < 206) & (sat > 0.3) & (sat < 0.82) & (val > 0.5)
    f = lambda m: m.astype(np.float32).reshape(H, 32, W, 32)[:, 3:29, :, 3:29].mean((1, 3))
    return f(ground)


def grid():
    gr = classify()
    g = [["p" if gr[y, x] >= OPEN_FRAC else "T" for x in range(W)] for y in range(H)]

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(H - 1, y1) + 1):
                for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    # 1-tile holes in open ground (a shell, a pebble): a solid tile with 3+ open sides opens (walk-through decor, rule 3)
    for _ in range(2):
        o = [[g[y][x] == "p" for x in range(W)] for y in range(H)]
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if g[y][x] == "T" and o[y - 1][x] + o[y + 1][x] + o[y][x - 1] + o[y][x + 1] >= 3: g[y][x] = "p"
    fill(FORCE_SOLID, "T"); fill(FORCE_OPEN, "p"); fill(POST_SOLID, "T")
    for y in range(H):
        for x in range(W):
            if y >= H - 3 or ((x in (0, W - 1) or y == 0) and (x, y) not in EDGE_OPEN): g[y][x] = "T"
    if os.environ.get("LR_NOFLOOD"): return g
    seen, st = set(), [START]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < W and 0 <= y < H) or g[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(H):
        for x in range(W):
            if g[y][x] == "p" and (x, y) not in seen: g[y][x] = "T"
    return g


GRID = grid()
PAINT = [(ch, x, y, x, y) for y, row in enumerate(GRID) for x, ch in enumerate(row) if ch != "T"]
