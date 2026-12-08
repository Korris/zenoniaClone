"""Collision of Clockwork Outskirts (72 x 48, 05/12/2026), read by Tools/build-willowbrook-village-painted.py rows clockwork.

The painting (ChatGPT, approved master + 4 window redraws, installed rigid) is a meadow with raised rock tiers, a canal with waterfalls, stone bridges,
stairs, trees, fallen gears and pillars. Rows start from a per-pixel colour classifier on the INSTALLED ground (32 px / tile sample):
  ground = grass (G well above B, R ~ G), dirt road (R > G > B, warm), paving (warm pink, light); water = blue; foliage = saturated leaf green / dark
  green shade (tree crowns and bushes); everything else (lilac-grey rock faces, gears, pillars, walls) is solid.
A tile opens when >= OPEN_FRAC of it is ground and < FOLIAGE_FRAC is foliage; water tiles (>= WATER_FRAC blue) are 'w'. Then hand overrides read on
the zoomed solids crops, in order: FORCE_SOLID, WATER, FORCE_OPEN (painted stairs, bridge decks, the clock plaza: stone steps / grout / gold inlays read
as "rock" to the classifier). Last: every open tile not connected to START is closed, the 3 HUD rows and the border are solid, then footprint
collision (docs/map-design-rules.md rule 11, Tools/painted_map_footprints.py): trees / gears / pillars keep only their base solid.
PAINT is emitted as 1x1 rects so the shared build_rows() applies it unchanged.  p ground  w water  T solid  H big object footprint.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "libra", "clockwork-outskirts", "ground", "clockwork-outskirts-ground-full.jpg")
W, H = 72, 48
OPEN_FRAC = 0.55
FOLIAGE_FRAC = 0.22
WATER_FRAC = 0.40
START = (35, 40)        # ClockworkOutskirtsMap.GateArrival (paved road inside the south gate)


def stair(cells):
    """A painted stair as (row, x0, x1) runs -> rects."""
    return [(x0, y, x1, y) for y, x0, x1 in cells]


# (x0, y0, x1, y1) inclusive tile rects, read on the zoomed solids crops
FORCE_SOLID = [
    (0, 43, 32, 47), (37, 43, 71, 47),   # south city wall (the gate road x 33-36 stays open down to the portal row 44)
]
WATER = []
CANAL = [(33, 0, 42, 18), (36, 18, 71, 36)]   # the stream under the waterfalls + the aqueduct canal (x0, y0, x1, y1)
FORCE_OPEN = [
    # painted stone stairs between the tiers (steps read as rock to the classifier)
    (15, 9, 18, 12),                     # NW: middle tier up to the Gearworks plateau
    (7, 17, 9, 22),                      # W: middle tier down to the western meadow
    (26, 24, 29, 27),                    # centre: meadow up to the road terrace towards the first bridge
    (46, 14, 48, 17), (45, 18, 47, 19),  # east end of the first bridge up to the eastern tier
    (46, 9, 48, 12),                     # eastern tier up to the west side of the Grand Clock plaza
    (55, 10, 59, 13),                    # lawn up the main stair of the clock plaza
    (66, 9, 68, 12),                     # lawn up the east stair of the clock plaza
    # first bridge (over the canal below the waterfall): deck between the rails
    (36, 18, 45, 18), (33, 19, 46, 19),
    # second bridge (south-east, diagonal deck) + its small landing by the copper tanks
    (50, 27, 55, 27), (52, 26, 63, 26), (57, 25, 63, 25), (62, 27, 64, 27),
    # Grand Clock Basin: the paved plaza and the flat clock face inlaid in it (the boss arena)
    (50, 3, 68, 3), (45, 4, 70, 9),
    # the east trade road to Galecrest Frontier (Sagittarius, 05/12/2026): lawn east of the plaza-stair path out to the edge, portal column x 70
    (64, 13, 70, 15),
]
# solid again after FORCE_OPEN: the cyan clock pillars standing on the plaza (only their base stays solid after the footprint pass)
POST_SOLID = [(52, 4, 52, 5), (50, 8, 50, 9), (62, 8, 62, 9), (68, 4, 68, 5), (70, 4, 70, 9)]
EDGE_OPEN = []


def classify():
    """Per tile fractions (ground, foliage, water) from the installed painting."""
    import cv2
    im = Image.open(PAINTING).convert("RGB").resize((W * 32, H * 32), Image.LANCZOS)
    a = cv2.GaussianBlur(np.asarray(im).astype(np.float32), (0, 0), 1.0)
    R, G, B = a[..., 0], a[..., 1], a[..., 2]
    lum = (R + G + B) / 3
    hsv = cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_RGB2HSV)
    hue, sat = hsv[..., 0], hsv[..., 1]
    water = (B > R + 8) & (B > G - 5) & (B > 120)
    grass = (G - B > 38) & (R < G * 1.18) & (lum > 95)
    dirt = (R - B > 42) & (R > G) & (lum > 150) & ~grass
    pave = (R - B > 28) & (R - G > 18) & (lum > 175)
    ground = (grass | dirt | pave) & ~water
    fol = ((hue > 55) & (hue < 110) & (sat > 0.55)) | ((G > R + 12) & (lum < 125) & (G > B + 20))
    f = lambda m: m.astype(np.float32).reshape(H, 32, W, 32)[:, 3:29, :, 3:29].mean((1, 3))
    return f(ground & ~fol), f(fol), f(water)


def grid():
    gr, fo, wa = classify()
    g = [["p" if gr[y, x] >= OPEN_FRAC and fo[y, x] < FOLIAGE_FRAC else ("w" if wa[y, x] >= WATER_FRAC else "T") for x in range(W)] for y in range(H)]

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(H - 1, y1) + 1):
                for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    # 1-tile holes in the open ground (a flower bush, a pebble, grout on the road): a solid tile with 3+ open sides opens (walk-through decor, rule 3)
    for _ in range(2):
        o = [[g[y][x] == "p" for x in range(W)] for y in range(H)]
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if g[y][x] == "T" and fo[y, x] < 0.5 and o[y - 1][x] + o[y + 1][x] + o[y][x - 1] + o[y][x + 1] >= 3: g[y][x] = "p"
    # blue glass in the gears / pillars reads as water: water only in the stream + canal
    for y in range(H):
        for x in range(W):
            if g[y][x] == "w" and not any(a <= x <= c and b <= y <= d for a, b, c, d in CANAL): g[y][x] = "T"
    fill(FORCE_SOLID, "T"); fill(WATER, "w"); fill(FORCE_OPEN, "p"); fill(POST_SOLID, "T")
    for y in range(H):
        for x in range(W):
            if y >= H - 3 or ((x in (0, W - 1) or y == 0) and (x, y) not in EDGE_OPEN): g[y][x] = "T" if g[y][x] != "w" else "w"
    seen, st = set(), [START]
    if os.environ.get("CW_NOFLOOD"): return g
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < W and 0 <= y < H) or g[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(H):
        for x in range(W):
            if g[y][x] == "p" and (x, y) not in seen: g[y][x] = "T"
    return g


# Footprint collision (docs/map-design-rules.md rule 11): only standing OBJECTS open their height, never the terrain. A column run of solid tiles
# counts as an object when it is a tree (its top tile is mostly foliage, run of <= 4 tiles: crown + trunk) or a plaza pillar (POST_SOLID);
# cliff faces, rock blocks, the aqueduct, the wall stay whole (walking "behind" a cliff edge would put the hero inside the rock face).
FOOTPRINT_MAX_OPEN = 2
INSTALLED_CHUNKS = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "clockwork-outskirts-ground-r%dc%d.png")


def footprint_grid():
    import sys
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from painted_map_footprints import footprint_open, load_chunks, object_mask
    g = grid()
    _, fo, _ = classify()
    pillar = {(x, y) for x0, y0, x1, y1 in POST_SOLID for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}
    marked = [list(r) for r in g]
    for x in range(W):
        y = 0
        while y < H:
            if g[y][x] != "T": y += 1; continue
            y0 = y
            while y < H and g[y][x] == "T": y += 1
            y1 = y - 1
            # a tree: 2-4 tiles, every tile but the trunk mostly leaves, standing on open ground (not a bush on top of a rock face)
            tree = 2 <= y1 - y0 + 1 <= 4 and all(fo[yy, x] >= 0.2 for yy in range(y0, y1)) and y1 + 1 < H and g[y1 + 1][x] == "p"
            if not (tree or ((x, y0) in pillar and y1 - y0 + 1 <= 3)):
                for yy in range(y0, y1 + 1): marked[yy][x] = "R"     # terrain: not a footprint object
    img = load_chunks(INSTALLED_CHUNKS, 2, 3)
    obj = object_mask(img, g)
    new, runs = footprint_open(["".join(r) for r in marked], max_open=FOOTPRINT_MAX_OPEN, obj=obj, start=START)
    new = [["T" if ch == "R" else ch for ch in r] for r in new]
    return new, runs


if os.environ.get("CW_NOFOOT"):
    GRID, RUNS = grid(), []
else:
    GRID, RUNS = footprint_grid()
PAINT = [(ch, x, y, x, y) for y, row in enumerate(GRID) for x, ch in enumerate(row) if ch != "T"]
