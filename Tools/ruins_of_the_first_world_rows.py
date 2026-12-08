"""Collision of Ruins of the First World (72 x 48, 06/12/2026, XIII Ophiuchus field A), read by Tools/build-willowbrook-village-painted.py rows ruins.
The colour classifier alone failed here (06/12): the warm beige paving has the same colour as the pale ruins / rubble and the grout lines break the road up
under a smoothness test. So the walkable ground is DRAWN from the painting (docs/reference/world-design/xiii-forgotten-realm/ruins-of-the-first-world/ grid):
the loop road + west entrance + South Descent as centre polylines with a half width, the Memory Bridge deck as a strip, and the three camp clearings as
ellipses kept only where the classifier sees light ground (so ruins / monoliths / trees inside them stay solid). Then FORCE_SOLID / FORCE_OPEN / POST_SOLID,
the HUD rows + border solid, flood fill from START (Tools/xiii_painted_rows_common.py rules).  p ground  T solid.
"""
import os
import sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "ophiuchus", "ruins-of-the-first-world")
PAINTING = os.path.join(SRC, "ground", "ruins-of-the-first-world-ground-full.jpg")
W, H = 72, 48
START = (6, 21)        # RuinsOfTheFirstWorldMap.GateArrival (the west road inside the entrance posts)

# road centre lines in tile units (tile centre = x + 0.5), half width in tiles
ROADS = [
    (1.4, [(0.5, 21.2), (12.5, 21.2)]),                                                       # west entrance road
    (1.5, [(12.5, 21.2), (13.0, 17.5), (15.0, 14.5), (19.0, 12.5), (23.0, 11.0), (25.5, 8.6), (29.0, 7.6), (33.0, 8.0), (36.5, 8.4),
           (40.0, 9.6), (43.5, 9.4), (46.0, 10.8), (47.5, 13.8), (51.0, 15.0), (55.5, 15.6), (58.4, 17.4), (58.4, 20.0), (56.0, 21.6),
           (52.5, 23.0), (50.6, 25.4), (49.2, 29.0), (47.4, 33.0), (44.5, 35.8), (40.0, 36.8), (36.0, 37.2), (33.0, 37.6), (29.5, 37.0),
           (25.0, 36.8), (20.5, 36.0), (16.5, 34.2), (13.6, 31.2), (12.0, 27.5), (12.0, 23.5), (12.5, 21.2)]),          # the loop road
    (1.3, [(12.5, 21.0), (19.5, 21.0)]),                                                     # junction west of the bridge
    (1.0, [(19.5, 20.3), (48.5, 20.3)]),                                                     # Memory Bridge deck (rows 19-20; in-game shot 06/12: row 21 is the south balustrade)
    (1.3, [(48.5, 20.9), (53.0, 21.0), (56.5, 21.4)]),                                       # bridge east end to the loop
    (1.4, [(33.3, 37.6), (33.3, 42.6)]),                                                     # South Descent (lamp posts at 29-30 / 36-37)
]
# camp clearings (cx, cy, rx, ry) kept only where the painting is light ground
CAMPS = [(15.5, 9.8, 7.5, 3.6), (59.0, 10.5, 7.0, 3.6)]   # the Eternal Observatory clearing (SE) is FORCE_OPEN: grass-speckled dirt, the classifier misses it

FORCE_SOLID = []
FORCE_OPEN = [
    (51, 32, 63, 37), (55, 29, 62, 31),   # Eternal Observatory clearing (SE), between the three meteorite slabs
    (47, 34, 51, 35),         # its link to the south loop road
]
POST_SOLID = [
    (60, 11, 64, 14),         # broken arch on the east edge of the Shattered Archive clearing
    (50, 29, 50, 33), (49, 31, 49, 33),   # white pillars on the east verge of the loop road (south-east)
    (56, 16, 56, 18),         # pillar on the inner verge of the east loop
    (62, 36, 63, 37),         # white pillar on the south rim of the Eternal Observatory clearing
]
EDGE_OPEN = []


def light_ground():
    import cv2
    from PIL import Image
    im = Image.open(PAINTING).convert("RGB").resize((W * 32, H * 32), Image.LANCZOS)
    hsv = cv2.cvtColor((cv2.GaussianBlur(np.asarray(im).astype(np.float32), (0, 0), 1.0) / 255).astype(np.float32), cv2.COLOR_RGB2HSV)
    hue, sat, val = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    m = ((hue < 48) | (hue > 320)) & (sat < 0.30) & (val > 0.70)
    return m.astype(np.float32).reshape(H, 32, W, 32)[:, 3:29, :, 3:29].mean((1, 3))


def seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy + 1e-9)))
    return ((px - ax - t * dx) ** 2 + (py - ay - t * dy) ** 2) ** 0.5


def grid():
    g = [["T"] * W for _ in range(H)]
    light = light_ground()
    for y in range(H):
        for x in range(W):
            cx, cy = x + 0.5, y + 0.5
            for hw, pts in ROADS:
                if any(seg_dist(cx, cy, *pts[i], *pts[i + 1]) <= hw for i in range(len(pts) - 1)): g[y][x] = "p"
            for ex, ey, rx, ry in CAMPS:
                if ((cx - ex) / rx) ** 2 + ((cy - ey) / ry) ** 2 <= 1 and light[y, x] >= 0.55: g[y][x] = "p"
    rows = ["".join(r) for r in g]
    # reuse the shared overrides / border / flood fill: every tile of the drawn grid is "floor"
    return common.finish(rows, W, H, START, FORCE_SOLID, FORCE_OPEN, POST_SOLID, ())


GRID = grid()
PAINT = common.paint(GRID)
