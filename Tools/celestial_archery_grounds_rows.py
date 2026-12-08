"""Collision of Celestial Archery Grounds (72 x 48, 05/12/2026), read by Tools/build-willowbrook-village-painted.py rows archery. Same painted pipeline as
Tools/galecrest_frontier_rows.py, retuned for the flat celestial archery range (no stairs, no tiers).

The painting (ChatGPT, approved master + 4 window redraws, installed rigid) is ONE level: beige paving (west road, reception court, arrow corridor, range loops,
wind trial court, boss court, observatory path) and yellow-green grass (ranges, lawns) are walkable; lilac-grey rock outcrops, yellow / green tree crowns and bushes
on the rim, white-stone balustrades, banner / glass pillars, tents, target stands and the observatory are solid. Rows start from a per-pixel colour classifier on the
INSTALLED ground (32 px / tile sample): ground = paving (warm beige, light, low saturation) or grass (yellow-green, mid saturation, not the bright crowns);
everything else is solid. A tile opens when >= OPEN_FRAC of it is ground. Then hand overrides read on the zoomed solids crops, in order: FORCE_SOLID (balustrades,
pillars, tents, targets: their white / gold reads like paving), FORCE_OPEN (gaps, gate road), POST_SOLID. Last: every open tile not connected to START is closed,
the 3 HUD rows and the border are solid (portals on the west edge stay open). No footprint / occluder pass: almost every object stands on the rim or against a
balustrade (rule 11 cut-outs would only open slivers), the court pillars are short. PAINT is emitted as 1x1 rects.  p ground  T solid.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "sagittarius", "celestial-archery-grounds", "ground", "celestial-archery-grounds-ground-full.jpg")
W, H = 72, 48
OPEN_FRAC = 0.6
START = (10, 23)       # CelestialArcheryGroundsMap.GateArrival (west road inside the armillary gate pillars)

# (x0, y0, x1, y1) inclusive tile rects, read on the zoomed solids crops (docs/reference/world-design/celestial-archery-grounds/celestial-archery-grounds-solids-full.jpg)
FORCE_SOLID = []
FORCE_OPEN = [
    (1, 22, 7, 23), (1, 24, 2, 24),   # the west road out of the map between the armillary gate pillars (portals x 1, rows 22-24)
    (7, 22, 46, 25),         # the reception court + arrow corridor (gold arrow / diamond inlays read as "not paving")
    (25, 9, 39, 15),         # north shooting range: lanes, dirt patches, the flower bush in front of its south balustrade
    (25, 33, 39, 37),        # south shooting range lanes
    (46, 16, 52, 32),        # wind trial court floor
    (56, 15, 68, 33),        # boss court floor
    (53, 23, 55, 24),        # the gap in the colonnade between the trial court and the boss court
    (25, 19, 39, 21), (25, 26, 39, 29),   # the two flat gold arrow inlays between the corridor and the ranges (ChatGPT review: their gold border read as solid)
]
POST_SOLID = [
    (3, 24, 6, 25),                                   # the south gate pillar's armillary orb (stands on the road's south half)
    (25, 5, 40, 6),                                   # north range back balustrade (a pillar read as a hole)
    (24, 3, 24, 8), (40, 3, 41, 8),                   # its two banner poles
    (29, 7, 30, 8), (33, 7, 34, 8), (36, 7, 37, 8),   # its three target stands
    (28, 38, 29, 39), (32, 38, 33, 39), (36, 38, 37, 39),   # the south range's target stands
    # ChatGPT in-game review 05/12 (collision 8/10): close the decorative pockets nobody needs
    (25, 7, 40, 7),                                   # slots between the north targets
    (25, 40, 40, 40),                                 # holes in the south range's back balustrade
    (46, 35, 70, 44),                                 # the lawn south of the courts (decor against the rim cliffs, no camp)
    (1, 19, 2, 21),                                   # grass pocket north of the west portal
    (44, 6, 56, 8),                                   # flower beds west of the observatory
    (67, 14, 67, 14),                                 # the Starfall Quiver Chest stands here (Rpg/DungeonPoints.cs ca-quiver), opened from (67, 15) / (66, 14)
]
EDGE_OPEN = [(0, 22), (0, 23), (0, 24)]


def classify():
    """Per tile share of walkable ground (paving or grass) on the installed painting."""
    import cv2
    im = Image.open(PAINTING).convert("RGB").resize((W * 32, H * 32), Image.LANCZOS)
    a = cv2.GaussianBlur(np.asarray(im).astype(np.float32), (0, 0), 1.0)
    hsv = cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_RGB2HSV)
    hue, sat, val = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    pave = (hue > 8) & (hue < 40) & (sat < 0.40) & (val > 0.80)
    grass = (hue > 42) & (hue < 80) & (sat > 0.35) & (sat < 0.80) & (val > 0.50) & (val < 0.88)
    ground = pave | grass
    f = lambda m: m.astype(np.float32).reshape(H, 32, W, 32)[:, 3:29, :, 3:29].mean((1, 3))
    return f(ground)


def grid():
    gr = classify()
    g = [["p" if gr[y, x] >= OPEN_FRAC else "T" for x in range(W)] for y in range(H)]

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(H - 1, y1) + 1):
                for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    # 1-tile holes in open ground (a flower, a gold inlay): a solid tile with 3+ open sides opens (walk-through decor, rule 3)
    for _ in range(2):
        o = [[g[y][x] == "p" for x in range(W)] for y in range(H)]
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if g[y][x] == "T" and o[y - 1][x] + o[y + 1][x] + o[y][x - 1] + o[y][x + 1] >= 3: g[y][x] = "p"
    fill(FORCE_SOLID, "T"); fill(FORCE_OPEN, "p"); fill(POST_SOLID, "T")
    for y in range(H):
        for x in range(W):
            if y >= H - 3 or ((x in (0, W - 1) or y == 0) and (x, y) not in EDGE_OPEN): g[y][x] = "T"
    if os.environ.get("CA_NOFLOOD"): return g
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
