"""Collision of Aurelith Capital (96 x 64, 28/11/2026), read by Tools/build-willowbrook-village-painted.py rows aurelith.

The painting is a dense grid city (hundreds of houses), too many blocks to outline by hand like Willowbrook V8, so the rows start from a colour
classifier on the INSTALLED ground (Assets/ArtLibrary/maps/aurelith/ground/aurelith-capital-ground-full.jpg): a tile is open when >= OPEN_FRAC of its
pixels (on the master layout, see GROUND) are the pale lilac / beige paving AND flat (no window / roof / leaf edges). Then hand overrides from the zoomed grid crops, in order:
FORCE_SOLID (statue plinth, lamp-free building fronts the classifier let through, the arches of the gates), FORCE_OPEN (painted stairs, roof terraces,
station terrace and platform, the bridge, gate feet: stone steps read as "edges" to the classifier), WATER (canal). Last: every open tile not
connected to START is closed (roof tops and court yards that happen to be paving coloured), the 3 HUD rows and the border are solid.
PAINT is emitted as 1x1 rects so the shared build_rows() applies it unchanged.  p paving  w water  T solid.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
# classify on the approved MASTER (layout ground): its paving is flat and calm; the window redraws are aligned onto it (mean flow ~1 px),
# while their extra grout / texture fools a colour + flatness test. Spots where a redraw moved something are hand overrides below.
GROUND = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aurelith", "capital", "aurelith-capital-layout-ground.png")
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aurelith", "ground", "aurelith-capital-ground-full.jpg")
W, H = 96, 64
OPEN_FRAC = 0.40
WEAK_SD = 44
START = (79, 38)        # AurelithCapitalMap.StationArrival (station terrace, in front of the doors)

# (x0, y0, x1, y1) inclusive tile rects, read on the zoomed master grid crops (docs/reference/world-design/aurelith-capital/)
def stair(cells):
    """A diagonal painted stair as (row, x0, x1) runs -> rects."""
    return [(x0, y, x1, y) for y, x0, x1 in cells]


FORCE_SOLID = [
    (44, 0, 58, 9),            # north gate towers + the arch itself (the hero would be drawn on the arch), wall to both sides
    (0, 0, 95, 4),             # city wall / roofs along the top
    (3, 26, 12, 34),           # west gate towers + arch (portal row 35 at its foot)
    (47, 28, 55, 34),          # Libra statue plinth (heroes walk round it on every side)
    (71, 28, 95, 37),          # station hall, canopies, train: reopened below where painted floor is
    (78, 38, 95, 46),          # tracks + train south of the station terrace
    (67, 11, 81, 15),          # Guild roof (flat lilac: the classifier reads it as paving)
    (14, 38, 20, 43), (13, 47, 19, 55), (26, 57, 31, 60), (1, 58, 6, 60), (2, 40, 7, 47),   # flat SW roof tops next to streets
]
WATER = [
    (83, 50, 88, 53), (72, 57, 82, 60), (78, 56, 81, 56), (92, 47, 95, 48),   # canal (SE)
]
FORCE_OPEN = (
    # Bank (NW): front stairs to the door, open-air stair up the west side to the roof terrace
    [(14, 18, 18, 20), (15, 17, 16, 17)]
    + stair([(20, 8, 9), (19, 8, 9), (18, 7, 8), (17, 7, 8), (16, 7, 8), (15, 6, 7), (14, 6, 7), (13, 5, 6), (12, 5, 6)])
    + [(5, 11, 12, 11)]
    # Central Market (N): door steps, west stair to the flower terrace, east stair to the upper terrace
    + [(37, 17, 40, 19)]
    + stair([(19, 26, 27), (18, 26, 27), (17, 26, 27), (16, 27, 28), (15, 28, 29), (14, 28, 29)]) + [(29, 13, 34, 13)]
    + stair([(16, 45, 46), (15, 45, 46), (14, 44, 45), (13, 44, 45), (12, 43, 44)]) + [(40, 11, 44, 11)]
    # Guild (NE): front stairs, switchback stair on the east side up to the roof garden
    + [(70, 22, 75, 25), (72, 21, 74, 21)]
    + stair([(24, 84, 86), (23, 84, 86), (22, 85, 86), (21, 85, 87), (20, 85, 87), (19, 85, 87), (18, 84, 86), (17, 83, 85)])
    + [(79, 16, 85, 17), (76, 18, 84, 18)]
    # north gate foot (portal row 10) and the avenue mouth
    + [(49, 10, 53, 13)]
    # west gate foot (portal row 35)
    + [(7, 35, 10, 36)]
    # Card Hall front steps
    + [(27, 36, 30, 38)]
    # Central Station: terrace in front of the doors, west stair + middle stair down to the plaza / street
    + [(71, 38, 84, 38), (69, 39, 76, 39)]
    + stair([(40, 68, 70), (41, 67, 70), (42, 66, 69), (43, 66, 69)])
    + stair([(40, 75, 78), (41, 74, 78), (42, 73, 77), (43, 73, 77), (44, 72, 76), (45, 72, 76)])
    # stair from the station promenade down to the canal bank, stone bridge deck over the canal
    + [(80, 47, 95, 48)]                                                      # promenade along the tracks
    + stair([(48, 88, 89), (49, 89, 90), (50, 90, 91), (51, 91, 92)]) + [(89, 52, 94, 54)]   # down to the canal walk east of the pool
    + stair([(53, 74, 79), (54, 76, 82), (55, 79, 83), (56, 82, 84)])       # bridge deck
    + stair([(52, 72, 73), (53, 71, 73), (54, 70, 72), (55, 69, 71), (56, 64, 70)])   # west bridge stair + bank walk
    + [(84, 55, 87, 58), (86, 56, 95, 57)]                                    # east bridge foot + walk
)
# Street links the classifier breaks up (north streets are painted darker and cut by trees / lamps): (x0, y0, x1, y1, half width) segments
# along streets read on the master; every tile whose centre lies within the half width opens. Keeps the Bank / Guild / west-gate districts
# connected to the plaza so the flood fill does not drop them.
LINKS = [
    (23, 5, 23, 23, 1.0),     # N-S street between the Bank block and the Market block
    (1, 22.5, 22, 22.5, 0.9), # street south of the Bank (Bank front stairs land on it)
    (3, 9, 3, 23, 0.9),       # street west of the Bank
    (23, 20, 38, 20.5, 0.8),  # street in front of the Market shops to the plaza corner
    (58, 10, 58, 25, 0.9),    # street east of the north avenue
    (59, 9, 79, 9, 0.8),      # street north of the Guild (the Guild roof below it stays solid)
    (64, 11, 64, 26, 0.9),    # street west of the Guild
    (89, 5, 89, 28, 0.9),     # street east of the Guild
    (58, 26, 95, 26, 0.9),    # street south of the Guild (Guild front stairs land on it)
    (8, 36.5, 22, 36.5, 1.0), # west-gate avenue ...
    (22, 37, 34, 38, 1.0),    # ... passing south of the Card Hall into the plaza
    # south-west residential grid (window 7 kept the master: its streets are shaded, the classifier only finds pieces of them)
    (9, 39, 9, 42, 0.9),      # from the west-gate avenue south ...
    (9, 42, 13, 44.5, 1.0),   # ... to the diagonal street
    (2, 49.5, 13, 44.5, 1.0), # diagonal street W
    (13, 44.5, 20, 46.5, 1.0),
    (20, 46.5, 26, 52, 1.0),  # ... down to the south streets
    (8, 53, 15, 56.5, 1.0),   # lower diagonal street
    (15, 56.5, 24, 57.5, 1.0),
    (2, 59, 8, 53.5, 0.9),
]
EDGE_OPEN = []


def classify():
    """Per tile (on the master, 16 px / tile, 2 px margin): mean colour + texture. Paving = bright (R > 183), low texture (mean channel std < 36:
    roofs, windows, awnings, leaves are 45+), pale (saturation < 0.26), lilac / beige (R >= G, B not far below G). Returns 1.0 / 0.0 per tile."""
    g = np.asarray(Image.open(GROUND).convert("RGB").resize((W * 16, H * 16), Image.LANCZOS)).astype(np.float32)
    a = g.reshape(H, 16, W, 16, 3)[:, 2:14, :, 2:14, :]
    m = a.mean((1, 3)); sd = a.std((1, 3)).mean(-1)
    mx = m.max(-1); mn = m.min(-1); sat = (mx - mn) / np.maximum(mx, 1)
    hue_ok = (m[..., 0] >= m[..., 1]) & (m[..., 2] > m[..., 1] - 30)
    ok = (((m[..., 0] > 183) & (sd < 36) & (sat < 0.26)) | ((m[..., 0] > 195) & (sd < 42) & (sat < 0.19))) & hue_ok   # 2nd: grouted streets
    # hysteresis: the north streets are painted darker / busier (shade of the houses); a "weak" tile opens when it touches the strong network
    weak = (m[..., 0] > 165) & (sd < WEAK_SD) & (sat < 0.30) & hue_ok
    from scipy.ndimage import label
    lab, _ = label(weak | ok)
    keep = set(np.unique(lab[ok])) - {0}
    ok = ok | (np.isin(lab, list(keep)) & weak)
    # close 1-tile holes in the street network (grout, a manhole, a painted diamond): a solid tile with open tiles on 3+ of its 4 sides opens
    o = ok.copy()
    n = np.zeros_like(o, dtype=np.int32)
    n[1:, :] += o[:-1, :]; n[:-1, :] += o[1:, :]; n[:, 1:] += o[:, :-1]; n[:, :-1] += o[:, 1:]
    ok = ok | (n >= 3)
    return ok.astype(np.float32)


def grid():
    frac = classify()
    g = [["p" if frac[y, x] >= OPEN_FRAC else "T" for x in range(W)] for y in range(H)]
    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(H - 1, y1) + 1):
                for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    for x0, y0, x1, y1, hw in LINKS:
        dx, dy = x1 - x0, y1 - y0; L2 = max(1e-6, dx * dx + dy * dy)
        for y in range(H):
            for x in range(W):
                cx, cy = x + 0.5, y + 0.5
                t = max(0.0, min(1.0, ((cx - x0 - 0.5) * dx + (cy - y0 - 0.5) * dy) / L2))
                if (cx - (x0 + 0.5 + t * dx)) ** 2 + (cy - (y0 + 0.5 + t * dy)) ** 2 <= hw * hw: g[y][x] = "p"
    fill(FORCE_SOLID, "T"); fill(WATER, "w"); fill(FORCE_OPEN, "p")
    for y in range(H):
        for x in range(W):
            if y >= H - 3 or ((x in (0, W - 1) or y == 0) and (x, y) not in EDGE_OPEN): g[y][x] = "T" if g[y][x] != "w" else "w"
    seen, st = set(), [START]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < W and 0 <= y < H) or g[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(H):
        for x in range(W):
            if g[y][x] == "p" and (x, y) not in seen: g[y][x] = "T"
    return g


PAINT = [(ch, x, y, x, y) for y, row in enumerate(grid()) for x, ch in enumerate(row) if ch != "T"]
