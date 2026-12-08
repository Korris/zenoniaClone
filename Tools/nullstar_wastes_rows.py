"""Collision of Nullstar Wastes (72 x 48, 06/12/2026, XIII Ophiuchus field B), read by Tools/build-willowbrook-village-painted.py rows nullstar.
Shared method: Tools/xiii_painted_rows_common.py. Walkable on the painting = the big ash-silver cracked slabs of the continent (plains, Broken Chronicle,
Worldbreaker's Rest, Last Fragments) and the pale paved loop road (light, low saturation, fairly smooth per tile); solid = the void cliffs, the dead-star crater,
floating rocks, ruins / arches / monoliths and the two SEALED dungeon gates (west Echoes of Genesis, east Throne of Oblivion: not built, no portal).
Overrides read on the zoomed solids crops (docs/reference/world-design/xiii-forgotten-realm/nullstar-wastes/).
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "ophiuchus", "nullstar-wastes")
# 06/12/2026 creepy redraw (user: "cái map cuối cùng sao tui thấy nó ko có vẻ gì gọi là nguy hiểm vậy"): the installed painting is now ChatGPT's dark
# "Dead Star Corruption" V3 (master-5), drawn over the SAME layout (ECC vs the old master ~identity: scale 1.002 / 1.004, shift < 1 px). The colour
# classifier below was tuned on the pastel V1 painting and does not read the dark palette, so the rows are still traced on that painting (kept in
# old-pastel-v1/); checked against the new one on nullstar-wastes-solids.jpg. Re-tune floor() / smooth() before tracing a painting with a new layout.
PAINTING = os.path.join(SRC, "old-pastel-v1", "nullstar-wastes-ground-full.jpg")
W, H = 72, 48
START = (36, 6)        # NullstarWastesMap.GateArrival (south of the Northern Threshold)

FORCE_SOLID = []
FORCE_OPEN = [
    (50, 8, 66, 16),          # Broken Chronicle plateau (NE): ash slabs strewn with small rubble (busy tiles fail the smoothness test); its big pieces go back in POST_SOLID
    (35, 1, 37, 5),           # the Northern Threshold stair (portal row 3)
]
POST_SOLID = [
    (0, 43, 71, 43), (27, 42, 31, 42), (45, 42, 50, 42),   # light cliff tops below the south loop road (the drop to the void)
    (58, 3, 64, 9),           # the great inscribed stone tablet (Broken Chronicle)
    (54, 12, 59, 13), (55, 10, 55, 11),   # fallen stone block + pillar on the NE plateau
    (63, 9, 67, 11), (64, 15, 67, 17),    # arch + rubble on the NE plateau rim
    (37, 3, 37, 5),           # creepy V3 (06/12): the small brazier pillar east of the Threshold stair now stands on the stair's east column
    (10, 21, 11, 22), (60, 21, 61, 23),   # Infernal redraw (06/12): fire braziers painted at the ends of the two sealed-gate spurs
]
EDGE_OPEN = []


def floor(hue, sat, val):
    # ash-silver slabs (#898491..#A4A7B2, violet-grey) and the pale pinkish paving: low saturation, light
    return (sat < 0.22) & (val > 0.6)


def smooth(mean, std):
    # cliffs / rubble / ruins are busy or dark; slabs and paving are fairly even
    return mean >= 140 and std <= 30


# the paved roads (grout lines fail the smoothness test): centre polylines in tile units + half width, read on the grid image
ROADS = [
    (1.4, [(36.5, 0.5), (36.5, 7.8)]),                                                        # Northern Threshold stair + road
    (1.3, [(36.5, 7.8), (30.0, 7.8), (25.0, 8.7), (21.0, 10.7), (18.0, 13.2), (15.2, 15.8), (14.0, 19.0), (13.6, 22.0), (14.0, 26.0),
           (15.6, 30.0), (19.0, 33.2), (21.6, 37.0), (24.2, 40.0), (29.0, 41.6), (36.0, 41.9), (42.0, 41.6), (47.0, 40.0), (49.2, 37.0),
           (52.0, 33.2), (55.2, 31.0), (57.6, 28.0), (58.2, 24.0), (57.6, 20.0), (55.2, 15.6), (52.0, 12.0), (48.0, 9.0), (43.0, 7.9), (36.5, 7.8)]),   # the loop
    (1.2, [(13.6, 22.0), (10.0, 22.4)]),                                                      # spur to the sealed west gate (Echoes of Genesis)
    (1.2, [(58.2, 22.5), (61.5, 23.0)]),                                                      # spur to the sealed east gate (Throne of Oblivion)
]


def seg_dist(px, py, ax, ay, bx, by):
    dx, dy = bx - ax, by - ay
    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy + 1e-9)))
    return ((px - ax - t * dx) ** 2 + (py - ay - t * dy) ** 2) ** 0.5


def build():
    g = common.grid(PAINTING, W, H, START, floor, 0.55, (), (), (), (), noflood=True, tile_ok=smooth)
    for y in range(H):
        for x in range(W):
            if any(seg_dist(x + 0.5, y + 0.5, *pts[i], *pts[i + 1]) <= hw for hw, pts in ROADS for i in range(len(pts) - 1)): g[y][x] = "p"
    return common.finish(["".join(r) for r in g], W, H, START, FORCE_SOLID, FORCE_OPEN, POST_SOLID, EDGE_OPEN)


GRID = build()
PAINT = common.paint(GRID)
