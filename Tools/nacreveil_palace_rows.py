"""Collision of Nacreveil Palace (72 x 48, 05/12/2026), the Cancer mermaid palace village on the sea floor, read by
Tools/build-willowbrook-village-painted.py rows nacreveil. Same painted pipeline as Tools/celestial_archery_grounds_rows.py.

The painting (ChatGPT, approved master V2 + 4 window redraws, installed rigid) is ONE level: the walkable floor is reef stone + sunken nacre pads + low algae
(teal-blue, mid saturation, light), the abyss / cliff faces around it are dark blue, the shell-roofed buildings, the palace, statues, coral heads, pearl lamps
and the petrified-coral rails are lilac / white / pink / glowing. Rows start from a per-pixel colour classifier on the INSTALLED ground (32 px / tile sample):
floor = hue 185-228, saturation 0.36-0.76, value 0.60-0.94; a tile opens when >= OPEN_FRAC of it is floor. Then hand overrides read on the zoomed solids crops,
in order: FORCE_SOLID (building fronts, rails: their blue glass / pale stone can read as floor), FORCE_OPEN (stairs, ramps, gaps), POST_SOLID. Last: every open
tile not connected to START is closed, the 3 HUD rows and the border are solid. PAINT is emitted as 1x1 rects.  p ground  T solid.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "cancer", "nacreveil-palace", "ground", "nacreveil-palace-ground-full.jpg")
W, H = 72, 48
OPEN_FRAC = 0.55
START = (36, 31)       # NacreveilPalaceMap.GateArrival (entry axis just north of the south tidal gate)

# (x0, y0, x1, y1) inclusive tile rects, read on the zoomed solids crops (docs/reference/world-design/nacreveil-palace/nacreveil-palace-solids-full.jpg)
FORCE_SOLID = [
    (3, 2, 10, 6),            # west royal court: the small shell shrine (top-left)
    (13, 6, 21, 12),          # palace west wing house (its glowing blue front reads as floor)
    (22, 0, 47, 12),          # the clam-shell palace (columns, banners, glass)
    (23, 12, 32, 14), (41, 12, 47, 15),   # the two mermaid statues on their plinths left / right of the palace steps
    (15, 15, 20, 20),         # the small shell house south-west of the palace (Tidekeeper)
    (1, 13, 14, 22),          # the Pearl shop (shell roof, striped awning, counter)
    (50, 6, 58, 12),          # palace east wing house
    (53, 14, 67, 22),         # Shell storage hall (+ crates)
    (59, 2, 64, 8),           # sunken ruin pillars on the ledge left of the east royal court path
    (34, 18, 39, 24),         # the pearl waystone clam + pedestal in the middle of the plaza (only the clam blocks)
    (1, 25, 11, 33), (11, 31, 13, 33),    # the reef smithy (shell roof, blue heat core, anvil) + its barrels
    (52, 28, 60, 33), (47, 30, 52, 34),   # the bounty hall + the coral orb beside it
    (64, 23, 71, 30),         # the royal shell gate to Lunar Reef Temple (east): arch, pillars, doorway
    (29, 34, 42, 44),         # the south tidal gate (shell crown, pillars, arch): Pearlharbor is not built, the gate is painted but blocked
]
FORCE_OPEN = [
    (5, 7, 9, 7), (8, 8, 11, 8), (9, 9, 12, 9), (10, 10, 13, 10), (11, 11, 14, 11), (12, 12, 15, 12), (13, 13, 16, 13),   # the west royal court path down from the shrine
    (14, 13, 24, 14),         # walk in front of the west wing house
    (33, 13, 40, 16), (35, 12, 38, 12),   # the palace front steps up to the doors
    (49, 13, 60, 13), (57, 11, 64, 12), (63, 9, 66, 11), (65, 7, 69, 9), (66, 6, 69, 6),   # east royal court path up to the ruin arch
    (16, 21, 21, 21),         # in front of the Tidekeeper house
    (4, 23, 14, 24),          # the shop counter forecourt
    (53, 23, 60, 23),         # storage hall front steps
    (2, 34, 13, 36),          # the smithy forecourt
    (52, 34, 60, 36),         # in front of the bounty hall
    (61, 32, 65, 34), (64, 30, 69, 31),   # the path east between the two coral rails to the shell gate landing
    (66, 29, 68, 29),         # the shell gate's doorway: portals to Lunar Reef Temple (NacreveilPalaceMap.PortalList)
    (17, 24, 18, 26), (23, 32, 23, 32), (19, 34, 20, 36),   # plain reef floor the classifier closed (nacre glints / algae)
    (33, 25, 40, 25), (42, 23, 43, 24),   # round the waystone pedestal
]
POST_SOLID = [
    (18, 39, 30, 44),         # cliff-top coral / glowing anemones south-west of the gate (beyond the rail)
    (52, 39, 58, 44),         # the giant glowing anemone on the south-east cliff top
    (0, 5, 4, 10),            # clams / coral on the cliff edge west of the shrine forecourt
    (67, 8, 70, 10),          # cliff edge east of the ruin path
    (48, 7, 49, 12),          # the palace's east side gate pillars (blue glass)
    (0, 37, 14, 38),          # cliff-top decor south of the smithy forecourt rail
    (44, 39, 60, 39), (53, 38, 60, 38),   # the south-east petrified-coral rail
    (66, 32, 69, 33), (64, 34, 65, 35),   # the rail south of the shell gate path
    (61, 30, 63, 31),         # the rail north of the shell gate path
    (34, 17, 39, 17),         # the waystone clam's top edge (ChatGPT in-game review: hero at row 17 looked like standing on the shell)
]
EDGE_OPEN = []


def classify():
    """Per tile share of walkable reef floor on the installed painting."""
    import cv2
    im = Image.open(PAINTING).convert("RGB").resize((W * 32, H * 32), Image.LANCZOS)
    a = cv2.GaussianBlur(np.asarray(im).astype(np.float32), (0, 0), 1.0)
    hsv = cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_RGB2HSV)
    hue, sat, val = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    floor = (hue > 180) & (hue < 262) & (sat > 0.28) & (sat < 0.80) & (val > 0.62) & (val < 0.97)
    f = lambda m: m.astype(np.float32).reshape(H, 32, W, 32)[:, 3:29, :, 3:29].mean((1, 3))
    return f(floor)


def grid():
    gr = classify()
    g = [["p" if gr[y, x] >= OPEN_FRAC else "T" for x in range(W)] for y in range(H)]

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(H - 1, y1) + 1):
                for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    # 1-tile holes in open floor (a nacre glint, a tuft of algae): a solid tile with 3+ open sides opens (walk-through decor, rule 3)
    for _ in range(2):
        o = [[g[y][x] == "p" for x in range(W)] for y in range(H)]
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if g[y][x] == "T" and o[y - 1][x] + o[y + 1][x] + o[y][x - 1] + o[y][x + 1] >= 3: g[y][x] = "p"
    fill(FORCE_SOLID, "T"); fill(FORCE_OPEN, "p"); fill(POST_SOLID, "T")
    for y in range(H):
        for x in range(W):
            if y >= H - 3 or ((x in (0, W - 1) or y == 0) and (x, y) not in EDGE_OPEN): g[y][x] = "T"
    if os.environ.get("NP_NOFLOOD"): return g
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
