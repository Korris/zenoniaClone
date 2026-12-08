"""Collision of Embermaw Caldera (72 x 48, 07/12/2026, Aries hunting map Lv68-71), read by Tools/build-willowbrook-village-painted.py rows embermaw and by
Tools/embermaw_caldera_occluders.py (occluder pieces). Painting: Assets/ArtLibrary/maps/aries/embermaw-caldera/ground/embermaw-caldera-ground-full.jpg
(approved master embermaw-caldera-master-chatgpt-2 + 4 rigid window redraws; ChatGPT design docs/reference/world-design/aries-embermaw-caldera/).

Walkable = the grey-brown cobbled roads, the bridges, the stairs, the boss arena and the sand road east (hand spans OPEN); solid = the magma lake, the basalt cliffs / rock stacks,
the gates. Method (Tools/xiii_painted_rows_common.py): per-pixel colour classifier on the installed painting for the cobbles (warm low-saturation, bright: the magma
is saturated > 0.8, the basalt dark) with a per-tile smoothness test (cliff faces are busy), then hand overrides read on the zoomed grid crops (FORCE_OPEN / POST_SOLID),
HUD rows + border solid, flood fill from START. Standing objects (docs/map-design-rules.md rules 11-13): OBJECTS = foot rects (solid) + open height rects + the occluder
outline; Tools/embermaw_caldera_occluders.py cuts their pixels and draws them over a hero standing north of the foot.
p ground  T solid.
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aries", "embermaw-caldera", "ground", "embermaw-caldera-ground-full.jpg")
W, H = 72, 48
START = (61, 30)       # EmbermawCalderaMap.GateArrival (the road west of the Solara arch)


# walkable spans per row, x0..x1 inclusive, read on 44 px / tile grid crops of the installed painting (heights of standing objects included; their feet are
# cut back by OBJECTS). Roads: forge court (N) - stair - NW road - west gate court - left bridge - central plaza - right bridge - arena walkway / stair (NE);
# lower-left bridge - south loop road - east road to the Solara arch (E) and the sand road.
OPEN = {
    8: [(17, 21), (23, 36), (51, 57)],
    9: [(13, 33), (51, 57)],
    10: [(13, 18), (28, 30), (49, 58)],
    11: [(14, 19), (28, 30), (49, 58)],
    12: [(15, 19), (26, 31), (49, 58)],
    13: [(11, 23), (25, 30), (49, 58)],
    14: [(11, 17), (22, 30), (52, 55)],
    15: [(11, 17), (22, 30), (52, 55)],
    16: [(11, 15), (29, 36), (52, 55)],
    17: [(11, 15), (31, 37), (52, 55)],
    18: [(11, 13), (32, 37), (52, 55)],
    19: [(4, 13), (32, 37), (43, 43), (52, 55)],
    20: [(8, 13), (32, 43), (53, 55)],
    21: [(9, 13), (16, 16), (31, 34), (40, 43), (53, 55)],
    22: [(9, 34), (41, 55)],
    23: [(5, 34), (42, 55)],
    24: [(4, 12), (30, 34), (41, 44)],
    25: [(4, 11), (33, 44)],
    26: [(4, 6), (10, 12), (34, 39)],
    27: [(5, 6), (10, 13), (33, 39)],
    28: [(10, 13), (33, 39), (49, 61)],
    29: [(10, 13), (33, 40), (48, 61), (64, 66)],
    30: [(10, 54), (60, 69)],
    31: [(10, 32), (38, 54), (60, 70)],
    32: [(7, 12), (38, 44), (62, 67)],
    33: [(8, 14), (38, 44), (62, 69)],
    34: [(8, 15), (38, 44), (61, 66)],
    35: [(10, 15), (34, 43), (60, 65)],
    36: [(10, 15), (34, 40), (59, 63)],
    37: [(11, 15), (34, 40), (54, 63)],
    38: [(8, 15), (34, 40), (48, 58)],
    39: [(9, 14), (17, 23), (34, 40), (50, 57)],
    40: [(12, 57)],
    41: [(13, 53)],
    42: [(17, 26), (31, 42), (48, 55)],
    43: [(18, 26), (31, 41), (48, 54)],
    44: [(24, 32)],
}


def floor(hue, sat, val):
    """Cobbles / bridge planks / arena paving / sand road (only seeds GrabCut's model in Tools/embermaw_caldera_occluders.py)."""
    cobble = (hue > 8) & (hue < 26) & (sat > 0.22) & (sat < 0.62) & (val > 0.5)
    sand = (hue >= 24) & (hue < 50) & (sat > 0.3) & (sat < 0.8) & (val > 0.68)
    return cobble | sand


FORCE_SOLID = [(22, 39, 24, 39), (23, 40, 24, 40)]   # the fire crystal at the south loop road's lake edge (ChatGPT review P0 07/12)
EDGE_OPEN = []
# ---- standing objects (docs/map-design-rules.md rules 11-13), tiles (64 px), read on 60-80 px / tile crops of the installed painting. foot = solid rects
# (x0, y0, x1, y1 inclusive); open = height tiles made walkable (behind the object, at most 2 rows from its top); base = sort row of the occluder piece (a hero
# whose feet are north of base + 0.65 is drawn under it); poly = outline of the piece; mask "gc" (GrabCut in a +-14 px band round a tight outline), "gcfull"
# (GrabCut inside a rough outline, the cobbles there = 'probably ground'), "force" = parts always kept. Only objects with walkable ground behind them get a piece:
# the ruins / pillars standing on the cliff rims have magma or rock behind them (nobody walks north of their foot).
# Bridges (rule 12): the deck rows stay walkable across the end posts; each FRONT post (near the camera) is a piece sorted one row below the deck, so a hero
# on the deck walks behind it; the back posts stay solid (the hero on the deck is south of them and drawn over them).
def _post(name, x0, x1, top, base, tiles):
    return dict(name=name, base=base, mask="gc", foot=[], open=tiles, poly=[(x0, top), (x1, top), (x1, base + 1.05), (x0, base + 1.05)])


OBJECTS = [
    _post("post-left-bridge-west", 16.75, 18.05, 22.25, 23, [(17, 22, 17, 23)]),
    _post("post-left-bridge-east", 24.95, 26.05, 22.25, 23, [(25, 22, 25, 23)]),
    _post("post-right-bridge-west", 43.95, 45.05, 22.25, 23, [(44, 22, 44, 23)]),
    _post("post-right-bridge-east", 51.95, 53.15, 22.25, 23, [(52, 22, 52, 23)]),
    _post("post-lower-bridge-west", 14.05, 15.45, 30.85, 32, [(14, 30, 15, 31)]),
    _post("post-lower-bridge-east", 23.95, 25.35, 30.85, 32, [(24, 30, 25, 31)]),
    # the ruined arch on the north-west road (its feet + the pillar stub beside it block; the cobbles behind the arch are walkable)
    dict(name="arch-ruin-north-west", base=13, mask="gcfull", foot=[(12, 13, 14, 13)], open=[(13, 11, 14, 11), (14, 12, 14, 12)],
         poly=[(11.9, 13.5), (11.9, 11.4), (12.4, 10.8), (13.2, 10.6), (13.9, 10.9), (14.2, 11.6), (14.6, 11.8), (15.1, 11.9), (15.1, 13.5)]),
    # fire crystals on the central plaza
    dict(name="crystal-plaza-north", base=20, mask="gcfull", foot=[(30, 20, 31, 20)], open=[(31, 18, 31, 19)],
         poly=[(29.6, 20.85), (29.6, 19.3), (30.2, 18.0), (30.6, 17.2), (31.0, 17.8), (31.5, 18.6), (31.5, 20.85)]),
    dict(name="crystal-plaza-north-small", base=16, mask="gcfull", foot=[(33, 16, 33, 16)], open=[],
         poly=[(32.4, 16.75), (32.4, 15.3), (33.0, 14.6), (33.6, 14.7), (34.2, 15.5), (34.2, 16.75)]),
    dict(name="crystal-rock-plaza-centre", base=24, mask="gcfull", foot=[(35, 23, 40, 24)], open=[(35, 21, 40, 22)],
         poly=[(35.0, 25.05), (35.0, 22.6), (35.6, 21.4), (36.6, 21.0), (37.8, 20.9), (38.2, 21.2), (39.0, 21.5), (39.6, 22.6), (40.6, 23.2), (40.6, 25.05)]),
    dict(name="crystal-spire-plaza-east", base=29, mask="gcfull", foot=[(40, 28, 44, 29)], open=[(41, 25, 43, 25), (40, 26, 43, 26)],
         poly=[(40.1, 29.7), (40.1, 28.2), (40.7, 27.0), (41.5, 26.1), (42.3, 24.8), (42.9, 25.3), (43.0, 26.5), (43.6, 27.6), (44.3, 28.6), (44.3, 29.7)]),
    # ruined pillar pairs standing on the cobbles of the south-west road
    dict(name="pillars-west-road", base=37, mask="gcfull", foot=[(7, 37, 10, 37)], open=[(8, 34, 9, 34)],
         poly=[(7.1, 37.75), (7.1, 35.0), (7.8, 35.0), (8.4, 34.0), (10.4, 34.0), (10.4, 36.5), (10.7, 37.0), (10.7, 37.75)]),
    dict(name="pillars-south-road", base=43, mask="gcfull", foot=[(12, 43, 16, 43)], open=[(13, 41, 16, 41)],
         poly=[(12.5, 43.75), (12.5, 41.6), (13.0, 40.6), (14.6, 40.6), (15.9, 41.4), (15.9, 42.6), (16.6, 42.6), (16.6, 43.75)]),
    # the palm on the sand road to Solara (crown = height, trunk = foot; GrabCut drops the thin brown trunk on the sand, so it is forced)
    dict(name="palm-sand-road", base=36, mask="obj", foot=[(66, 35, 66, 36)], open=[],
         poly=[(64.9, 33.6), (65.4, 32.9), (66.3, 32.5), (67.3, 32.6), (68.2, 33.3), (68.0, 34.4), (67.1, 34.3), (67.1, 36.5), (66.3, 36.5), (66.3, 34.3), (65.1, 34.3)],
         force=[[(66.3, 34.2), (67.05, 34.2), (67.05, 36.5), (66.3, 36.5)]]),
    # the two banner posts flanking the arena stair: pieces only (their feet are on the stair's outer edge), so a hero on the arena's south rim is behind their finials
    dict(name="banner-arena-stair-west", base=16, mask="gcfull", foot=[], open=[], poly=[(49.8, 13.25), (51.7, 13.25), (51.7, 17.05), (49.8, 17.05)]),
    dict(name="banner-arena-stair-east", base=16, mask="gcfull", foot=[], open=[], poly=[(55.8, 13.25), (57.7, 13.25), (57.7, 17.05), (55.8, 17.05)]),
]


def apply_objects(g):
    for o in OBJECTS:
        for x0, y0, x1, y1 in o["open"]:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = "p"
    for o in OBJECTS:
        for x0, y0, x1, y1 in o["foot"]:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = "T"
    return g


def build():
    g = [["T"] * W for _ in range(H)]
    for y, spans in OPEN.items():
        for x0, x1 in spans:
            for x in range(x0, x1 + 1): g[y][x] = "p"
    for x0, y0, x1, y1 in FORCE_SOLID:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = "T"
    g = apply_objects(g)
    if os.environ.get("EMB_NOFLOOD"): return g
    return common.finish(["".join(r) for r in g], W, H, START, edge_open=EDGE_OPEN)


def grid():
    return build()


for _o in OBJECTS: _o.setdefault("open", [])
GRID = build()
PAINT = common.paint(GRID)
