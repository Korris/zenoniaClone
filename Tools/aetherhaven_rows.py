"""Collision of Aetherhaven (72 x 48, 07/12/2026), read by Tools/build-aetherhaven-painted.py rows and Tools/aetherhaven_occluders.py.
Painting: Assets/ArtLibrary/maps/aquarius/aetherhaven/aetherhaven-ground-full.png (5 ChatGPT windows, design
docs/reference/world-design/aquarius-aetherhaven/aetherhaven-design-chatgpt.txt).

1. colour classifier on the installed painting (Tools/xiii_painted_rows_common.grid): the warm pink-beige paving is the floor (hue 5-40, low
   saturation, bright); clouds / sky are blue, flowers / leaves green / violet, gold trim and blue mosaic saturated;
2. hand FORCE_OPEN (mosaics, stairs, the two garden bridges) / FORCE_SOLID (railings, stair walls, kiosk, stalls, fountain) read on the zoomed
   solids crops, then POST_SOLID;
3. OBJECTS (docs/map-design-rules.md rules 11-13): every standing thing blocks only at its FOOT; its height stays open and is drawn over the
   hero by an occluder piece cut from the painting (Tools/aetherhaven_occluders.py), y-sorted at `base`;
4. the 3 HUD rows and the border solid, flood fill from START (unreachable open tiles close).
p ground  T solid  H building foot (never rounded into an ellipse by TileMapBase.RoundIsolatedSolids).
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aquarius", "aetherhaven", "aetherhaven-ground-full.png")
W, H = 72, 48
START = (36, 41)       # AetherhavenMap.PlazaTx/Ty (Skyborn Court)


def floor(hue, sat, val):
    """Warm pink-beige paving (#F5D9C8-ish): the ground colour (also seeds GrabCut's background model in the occluder cutter)."""
    return (hue > 5) & (hue < 40) & (sat > 0.08) & (sat < 0.40) & (val > 0.80)


FORCE_OPEN = [   # (x0, y0, x1, y1) inclusive: paving the colour test misses (blue / gold mosaic, stair treads, bridges, lit floor)
    (22, 17, 27, 30), (45, 17, 52, 29), (26, 26, 47, 30),      # Aquarius Plaza ring mosaic round the fountain
    (29, 12, 43, 19),                                          # plaza BEHIND the statue (its height, drawn over the hero: piece "statue")
    (32, 26, 41, 38),                                          # south avenue mosaic + its gap in the court balustrade (x 35-38 row 37-38)
    (26, 39, 48, 44),                                          # Skyborn Court: the flat Aquarius emblem (no glow, start / respawn)
    (28, 7, 45, 8),                                            # Skyward Council terrace floor + its flat star
    (34, 9, 39, 11),                                           # council stair
    (12, 14, 25, 14), (20, 15, 24, 18), (25, 15, 25, 15),      # Cloudsteel Forge yard (fire-lit floor) + its stair
    (48, 14, 52, 18),                                          # harbour stair
    (49, 12, 70, 14), (52, 15, 58, 15),                        # Zephyr Harbor deck round the portal ring
    (3, 21, 8, 21),                                            # walk in front of the sealed Westwind Gate (row 20 = its chained opening)
    (52, 21, 69, 21), (52, 22, 65, 22),                        # Zephyr Harbor waiting floor in front of the cafe / dispatch kiosk
    (47, 29, 63, 30),                                          # Cloudfall Garden: west bridge, gazebo floor, east bridge (2 rows, rule 12 rails)
    (64, 29, 69, 31),                                          # round balcony floor (flat star, no glow)
    (13, 29, 16, 33), (9, 32, 15, 33),                         # Nimbus Bazaar floor between / in front of the stalls
]
FORCE_SOLID = []
POST_SOLID = [   # after FORCE_OPEN: things standing in the opened areas, railings, the fountain
    (30, 20, 42, 20), (26, 20, 29, 20), (43, 20, 46, 20),      # statue base / pool back rim / crystal planters
    (26, 21, 46, 23), (27, 24, 45, 24), (29, 25, 43, 25), (32, 26, 40, 26),   # fountain basin (oval)
    (26, 6, 47, 6), (26, 7, 27, 8), (46, 7, 47, 8),            # council back colonnade row + terrace ends
    (29, 7, 31, 8), (42, 7, 45, 8),                            # council flower planters
    (33, 9, 33, 11), (40, 9, 40, 11),                          # council stair walls
    (11, 13, 13, 14), (14, 12, 18, 13), (19, 13, 21, 14), (23, 12, 23, 13), (24, 11, 26, 13),   # forge pillars, racks, anvil, crates
    (9, 14, 11, 14), (10, 15, 19, 15),                         # forge yard balustrade
    (58, 10, 63, 13),                                          # airship gangway (rails, hull) - its treads reopen below
    (50, 12, 51, 12), (52, 11, 53, 11), (48, 13, 49, 13),      # crane foot, deck rail posts, deck banner pillar
    (47, 11, 57, 11), (68, 11, 70, 13),                        # deck back rail, cargo crates
    (54, 16, 62, 16), (55, 17, 61, 19), (61, 15, 68, 20),      # deck south rail, sky cafe (canopy + benches), dispatch kiosk
    (44, 13, 47, 16), (48, 15, 48, 16), (52, 15, 52, 17),      # planter and walls of the harbour stair
    (0, 24, 3, 36), (4, 33, 8, 36),                            # bazaar west balustrade
    (4, 24, 14, 28), (4, 29, 12, 31), (4, 32, 8, 32),          # big potion stall (west)
    (16, 30, 24, 34), (17, 26, 24, 29),                        # small potion stall (east) + flower bed behind it
    (8, 39, 24, 39), (5, 40, 8, 40), (19, 40, 25, 40), (4, 41, 6, 41), (4, 42, 5, 43),   # court north balustrade, west
    (29, 37, 34, 38), (39, 37, 44, 38),                        # court north balustrade either side of the avenue gap (+ urns)
    (47, 38, 56, 39), (57, 39, 63, 40), (63, 41, 65, 41), (65, 42, 66, 42), (66, 43, 68, 43),   # court north balustrade, east
    (53, 40, 59, 40), (13, 39, 19, 40),                        # flower islands in the court
    (54, 43, 56, 44), (15, 43, 18, 44),                        # flower urns on the south rail
    (55, 30, 55, 30), (57, 30, 57, 30),                        # gazebo front columns (round feet)
    (47, 28, 53, 28), (60, 28, 63, 28), (63, 28, 70, 28), (70, 29, 70, 31), (63, 32, 70, 32),   # bridge back rails, balcony rail
    (53, 31, 63, 31),                                          # gazebo floor step + pool in front
    (9, 19, 9, 20), (5, 22, 6, 22),                            # Westwind Gate east tower base, gate walk balustrade
]
POST_OPEN = [(28, 7, 28, 8), (45, 7, 45, 8), (59, 13, 60, 13), (60, 12, 62, 12), (61, 11, 62, 11)]   # gangway treads up to the hull door: portal at the top (row 11) too
# after the objects (their auto-opened height must not reopen these): council front balustrade + stair walls
FINAL_SOLID = [(26, 9, 33, 9), (40, 9, 47, 9), (33, 9, 33, 11), (40, 9, 40, 11), (30, 10, 33, 11), (40, 10, 43, 11)]
EDGE_OPEN = []

# ---- standing objects (rule 11): foot = solid rects; base = sort row of the occluder piece; poly = outline in tiles (fractional); mask "gcfull" =
# GrabCut inside the outline with the paving as background (Tools/aetherhaven_occluders.py); auto = open the tiles above the foot inside the bbox
# whose west and east neighbours are both open (paving behind a lamp pillar); holes = ground seen through the object.
def pillar(name, x0, y0, x1, y1, foot, base=None):
    fx0, fx1 = foot[0], foot[-1] if len(foot) > 2 else foot[0]
    return dict(name=name, base=base if base is not None else foot[1], mask="gcfull", foot=[(foot[0], foot[1], foot[2] if len(foot) > 2 else foot[0], foot[1])],
                poly=[(x0, y0), (x1, y0), (x1, y1), (x0, y1)], auto=True)


OBJECTS = [
    pillar("pillar-forge-stair", 18.6, 14.5, 20.1, 19.3, (19, 18)),
    pillar("pillar-gate-walk", 7.0, 21.2, 8.7, 25.5, (7, 24, 8)),
    pillar("pillar-bazaar-lane", 17.3, 23.3, 19.0, 27.7, (17, 27, 18)),
    pillar("lamp-bazaar-east", 26.3, 26.8, 28.4, 31.9, (27, 31)),
    pillar("lamp-garden-west", 44.6, 26.8, 46.6, 32.1, (45, 31)),
    pillar("pillar-plaza-nw", 27.1, 10.7, 28.8, 15.3, (27, 14, 28)),
    pillar("pillar-plaza-ne", 46.3, 11.4, 47.9, 16.0, (46, 15, 47)),
    pillar("pillar-deck-west", 48.3, 9.9, 49.9, 14.1, (48, 13, 49)),
    pillar("pillar-harbour-stair", 52.2, 15.4, 53.6, 19.8, (52, 19, 53)),
    pillar("pillar-garden-east", 63.9, 21.1, 65.5, 25.0, (64, 24, 65)),
    pillar("pillar-council-west", 31.7, 7.7, 33.4, 12.1, (32, 11, 33)),
    pillar("pillar-council-east", 40.9, 7.7, 42.5, 12.1, (41, 11, 42)),
    # the Bearer of Waters: statue + vase + crystal stream + halo ring + the 2 tall crystals; blocks at the fountain (POST_SOLID), plaza behind open
    dict(name="statue", base=20, mask="gcfull", foot=[], poly=[(30.0, 11.4), (45.6, 11.4), (45.6, 16.8), (43.3, 16.8), (43.3, 18.8), (42.0, 18.8), (42.0, 21.8), (30.0, 21.8)]),
    dict(name="crystal-west", base=20, mask="gcfull", foot=[], poly=[(28.6, 17.3), (30.1, 17.3), (30.1, 20.8), (28.6, 20.8)]),
    dict(name="crystal-east", base=20, mask="gcfull", foot=[], poly=[(43.3, 17.6), (44.7, 17.6), (44.7, 20.6), (43.3, 20.6)]),
    # rule 12 railings in front of a walk (mask "poly": the cream stone reads as paving to GrabCut; top edge = rail top): council terrace front rails, court rails north of the avenue / garden path, garden bridges + balcony
    dict(name="council-rail-west", base=8, mask="poly", foot=[], poly=[(26.4, 8.55), (34.3, 8.55), (34.3, 9.9), (26.4, 9.9)]),
    dict(name="council-rail-east", base=8, mask="poly", foot=[], poly=[(39.7, 8.55), (47.2, 8.55), (47.2, 9.9), (39.7, 9.9)]),
    dict(name="court-rail-mid-west", base=38, mask="poly", foot=[], poly=[(29.5, 35.6), (31.4, 35.6), (31.4, 37.25), (34.7, 37.25), (34.7, 39.1), (29.5, 39.1)]),
    dict(name="court-rail-mid-east", base=38, mask="poly", foot=[], poly=[(38.7, 37.25), (41.6, 37.25), (41.6, 35.6), (43.9, 35.6), (43.9, 39.1), (38.7, 39.1)]),
    dict(name="court-rail-east", base=39, mask="poly", foot=[], poly=[(46.8, 37.2), (48.4, 37.2), (48.4, 38.35), (56.0, 38.35), (56.0, 36.8), (57.6, 36.8), (57.6, 40.7), (46.8, 40.7)]),
    dict(name="bridge-west-front-rail", base=30, mask="poly", foot=[], poly=[(47.75, 29.68), (53.6, 29.68), (53.6, 31.5), (47.75, 31.5)]),
    dict(name="bridge-east-front-rail", base=30, mask="poly", foot=[], poly=[(59.55, 29.68), (63.95, 29.68), (63.95, 31.5), (59.55, 31.5)]),
    dict(name="balcony-front-rail", base=31, mask="poly", foot=[], poly=[(63.0, 30.0), (64.5, 30.6), (66.5, 30.95), (68.5, 30.6), (70.25, 29.9), (70.25, 31.6), (68.5, 32.35), (66.5, 32.45), (64.5, 32.3), (63.0, 31.7)]),
    # gazebo: dome + columns over a hero crossing its floor (row 29 between the front and back columns); floor and back column are holes
    dict(name="gazebo", base=30, mask="gcfull", foot=[], poly=[(53.3, 22.6), (60.2, 22.6), (60.2, 30.8), (53.3, 30.8)],
         holes=[[(54.6, 28.9), (56.1, 28.9), (56.1, 31.0), (54.6, 31.0)], [(56.95, 28.9), (58.45, 28.9), (58.45, 31.0), (56.95, 31.0)],
                [(56.1, 27.3), (56.95, 27.3), (56.95, 29.3), (56.1, 29.3)]]),
    # harbour: dispatch kiosk and sky cafe canopy in front of the deck
    dict(name="gangway-east-rail", base=13, mask="poly", foot=[], poly=[(61.3, 14.6), (61.3, 12.6), (62.9, 10.6), (64.2, 10.6), (64.2, 11.4), (62.5, 14.6)]),
    dict(name="dispatch-kiosk", base=20, mask="gcfull", foot=[], poly=[(61.2, 14.2), (68.1, 14.2), (68.1, 21.1), (61.2, 21.1)]),
    dict(name="sky-cafe", base=19, mask="gcfull", foot=[], poly=[(54.2, 15.3), (61.3, 15.3), (61.3, 20.3), (54.2, 20.3)]),
    # bazaar stalls: canopies over a hero in the lane between them
    dict(name="stall-west", base=31, mask="gcfull", foot=[], poly=[(4.9, 23.9), (16.4, 23.9), (16.4, 33.1), (3.4, 33.1), (3.4, 27.2), (4.9, 27.2)]),
    dict(name="stall-east", base=34, mask="gcfull", foot=[], poly=[(14.7, 25.9), (25.1, 25.9), (25.1, 35.1), (14.7, 35.1)]),
]


def build():
    g = common.grid(PAINTING, W, H, START, floor, open_frac=0.55, force_solid=FORCE_SOLID, force_open=FORCE_OPEN, post_solid=POST_SOLID,
                    edge_open=EDGE_OPEN, noflood=True)
    for x0, y0, x1, y1 in POST_OPEN:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = "p"
    for o in OBJECTS:
        if o.get("auto"):   # paving behind a lamp / banner pillar: open the height tiles flanked by open ground
            fy = min(f[1] for f in o["foot"]); xs = [x for x, _ in o["poly"]]; ys = [y for _, y in o["poly"]]
            for y in range(int(min(ys)), fy):
                for x in range(int(min(xs)), int(max(xs) - 1e-6) + 1):
                    lx, rx = int(min(xs)) - 1, int(max(xs) - 1e-6) + 1
                    if 0 <= lx and rx < W and g[y][lx] == "p" and g[y][rx] == "p": g[y][x] = "p"
        ch = "H" if o.get("house") else "T"
        for x0, y0, x1, y1 in o.get("foot", ()):
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = ch
    for x0, y0, x1, y1 in FINAL_SOLID:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = "T"
    return common.finish(["".join(r) for r in g], W, H, START, edge_open=EDGE_OPEN)


for _o in OBJECTS: _o.setdefault("open", [])
GRID = build()
PAINT = common.paint(GRID)
