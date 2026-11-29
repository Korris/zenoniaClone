"""Clover Meadows V3.1 "Layered Meadow" (27/11/2026): layout master from the ChatGPT design chat "Phân tích thiết kế map 3D"
(docs/reference/world-design/clover-v2-diagonal/clover-v3-spec-chatgpt-1.txt, concept clover-v3-concept-chatgpt-1.png).

Learnt from Trickster Online clips (clover-v2-analysis-trickster-chatgpt.txt): the 3D feel comes from TERRAIN TIERS with visible south-facing
cliff faces, diagonal roads / slanted terrace edges, a sunken stream with a bridge, and stairs / ramps that visibly join two tiers.
Height is only drawn: the collision is the square grid. Every lower-tier tile touching (8-neighbour) a higher tier is a solid cliff tile 'x'
(the face is painted over it by Tools/build-tau-25d-ground.py); ramps / stairs (RAMPS) re-open the cliff tiles inside their rect.

Used by Tools/build-tau-greybox-rows.py (rows), Tools/build-tau-25d-ground.py (tier faces) and Tools/tau_25d_props_layout.py (props).
Coordinates: tiles, x 0-95 west->east, y 0-63 north->south; Rect = (x0, y0, x1, y1) inclusive; polygons / polylines by tile centres.
"""
import math

W, H = 96, 64

# tier polygons (V3.1 text table). L1 = raised meadow (+1 tile face), L2 = ruins / shrine forecourt (+1 more). Painted in this order.
L1 = {
    "L1-A Rabbit Hills": [(8, 43), (17, 40), (28, 42), (30, 48), (25, 51), (12, 51), (8, 48)],
    "L1-B Mushroom Grove Rise": [(18, 28), (25, 25), (37, 27), (40, 31), (36, 33), (20, 33)],
    "L1-C Brookside North Bank": [(66, 28), (78, 27), (84, 30), (84, 34), (72, 34), (66, 32)],
    "L1-D Northern Meadow Shelf": [(1, 0), (95, 0), (95, 24), (85, 26), (70, 26), (63, 27), (53, 27), (43, 26), (31, 26), (20, 26), (8, 26), (1, 26)],
}
L2 = {
    "L2-A Old Road Terrace": [(32, 8), (43, 8), (44, 12), (44, 19), (42, 21), (34, 21), (30, 16)],
    "L2-B Shrine Forecourt": [(49, 0), (72, 0), (75, 7), (72, 15), (49, 15), (46, 8)],
    "L2-C Gemini Gate Terrace": [(82, 2), (95, 2), (95, 13), (89, 15), (82, 13), (79, 8)],
}
# ground look per area (row chars; all walkable): g meadow, h Rabbit Hills, m Mushroom Grove, b Bramble Thicket, e Elderwood, r Ancient Roots, n Nest
AREA_CHAR = {"L1-A Rabbit Hills": "h", "L1-B Mushroom Grove Rise": "m", "L1-C Brookside North Bank": "e",
             "L2-A Old Road Terrace": "r", "L2-B Shrine Forecourt": "r", "L2-C Gemini Gate Terrace": "r"}


def shelf_char(x, y):
    """L1-D is one continuous shelf (V3.1): bramble in the west, Elderwood in the middle and east."""
    return "b" if x < 30 else "e"


STREAM = [(0, 36), (12, 35), (24, 36), (35, 39), (43, 38), (52, 38), (60, 36), (74, 38), (86, 41), (95, 43)]
STREAM_R = 2.0                                   # tiles: every tile centre within 2 of the polyline is water
BRIDGE = (46, 35, 49, 41)                        # B1, north-south, on R1 (x 47.5)
ROADS = {                                        # centre polyline, width in tiles
    "R1": ([(47.5, 60), (43.5, 53), (47.5, 42), (47.5, 33), (57.5, 28), (57.5, 15), (57.5, 2)], 4),
    "R2": ([(57.5, 22), (65, 19), (77, 19), (89.5, 16), (89.5, 12)], 3),
    "R3": ([(57.5, 24), (47, 24), (29, 24), (19, 15), (13, 12), (13, 11)], 3),
    "R4": ([(47.5, 42), (35, 47), (28, 47)], 3),
    "R5": ([(47.5, 33), (41, 30), (37, 30)], 3),
    "R6": ([(57.5, 31), (65, 31), (68, 31)], 3),
    "R7": ([(47, 24), (40, 24), (40, 19)], 3),
}
# V3.5 "Meadow Access Pass" (27/11/2026, user: "why always straight stairs? mix it up, this is a meadow"; ChatGPT design
# docs/reference/world-design/clover-v2-diagonal/clover-v35-transitions-chatgpt.txt): every tier link is a chain of 2-4 open segments
# climbing through the 2-row face, diagonal where the path winds. Natural ones (A1-A3, A7) are earthen / grassy / log-step slopes, only the
# ruins (A4-A6) are stone; A5 is the one grand straight stair. Each segment is widened by WIDEN tiles left / right so consecutive diagonal
# segments overlap 2+ tiles (a 2-wide walkable path all the way). kind: ramp = natural slope, stairs = stone.
TRANSITIONS = {   # id: ([segment rects (x0, y0, x1, y1) from the table, bottom first], kind, direction one walks up, art prop)
    "A2": ([(39, 32, 40, 33), (38, 30, 39, 31), (37, 28, 38, 29), (37, 26, 39, 27), (40, 26, 40, 29)], "ramp", "NW", "tauCloverA2MushroomRootRampInlay"),   # F9 review: steps reach x41
    "A3": ([(61, 30, 62, 31), (62, 28, 63, 29), (63, 26, 64, 27)], "ramp", "NE",   # V5: where the painting has the slope
           "tauCloverA3BrooksideSlopeInlay"),
    "A3b": ([(66, 33, 67, 34), (67, 31, 68, 32), (68, 29, 69, 30), (65, 28, 65, 30)], "ramp", "NE", "tauCloverA3BrooksideSlopeInlay"),   # V3.5 slope kept: the only way onto the Brookside bank (C07)
    "A4": ([(39, 24, 40, 25), (39, 22, 40, 23), (39, 20, 40, 21)], "stairs", "N", "tauCloverA4OldRoadStairInlay"),
    "A6": ([(88, 18, 89, 19), (87, 16, 88, 17), (86, 14, 87, 15)], "stairs", "NW", "tauCloverA6GeminiSideAscentInlay"),
    "A7": ([(52, 29, 53, 30), (54, 28, 55, 29), (56, 27, 57, 28), (58, 26, 59, 27), (52, 25, 54, 31)], "ramp", "N", "tauCloverA7NorthMeadowRampInlay"),   # F9 review: the painted ramp is wider
}
WIDEN = 1


def _segs(k):
    return [(x0 - WIDEN, y0, x1 + WIDEN, y1) for x0, y0, x1, y1 in TRANSITIONS[k][0]]


def _bbox(rs):
    return (min(r[0] for r in rs), min(r[1] for r in rs), max(r[2] for r in rs), max(r[3] for r in rs))


# V4.1 "Terraced Meadow Access" (user: "straight parts AND sideways parts, stairs climbing left to right while going up, like Vietnam's rice
# terraces"; ChatGPT docs/reference/world-design/clover-v2-diagonal/clover-v41-terraced-chatgpt.txt, coordinates adapted to the grid): two
# switchbacks, each = two sideways flights in opposite directions joined by a flat landing, a 1-row terrace wall between the flights so the
# climb can only be walked along the flights. The whole zone is made solid, then only `open` is carved (char `ch`, not road, so camps keep
# their road clearance). Art names: ...R = climbs to the right (as drawn), ...L = mirrored, climbs to the left. Art = flat props (tauCloverT01..T05, ChatGPT sheet clover-v41-terraced-sheet-chatgpt-1.png).
TERRACED = {
    "A5": dict(zone=(44, 15, 60, 22), ch="e", kind="stairs",          # shrine (V5: fitted to the painting): flight 1 right->left on rows 19-20, west landing, flight 2 left->right rows 16-17
               open=[(56, 15, 59, 15), (49, 15, 59, 16), (45, 15, 48, 19), (49, 18, 57, 19), (54, 20, 57, 22), (44, 22, 53, 22)],
               art=[]),
    "A1": dict(zone=(14, 49, 28, 55), ch="h", kind="ramp",            # Rabbit Hills: log-step flight 1 right->left, landing west, flight 2 left->right onto the hill
               open=[(25, 49, 27, 49), (18, 50, 27, 51), (15, 50, 18, 54), (19, 53, 26, 54), (24, 55, 26, 55)],
               art=[("tauCloverT04LogFlightLInlay", 18, 54, 9, 3.0), ("tauCloverT04LogFlightRInlay", 18, 51, 9, 3.0),
                    ("tauCloverT05TerraceBandInlay", 14, 55, 10, 1.4), ("tauCloverT05TerraceBandInlay", 14, 49, 10, 1.4), ("tauCloverT03LandingInlay", 14, 54, 5, 5.2)]),
}


# bounding box per link (faces hide / taper round it, props keep clear of it); same shape as the V3.1 RAMPS table
RAMPS = {k: (_bbox(_segs(k)), v[1], v[2]) for k, v in TRANSITIONS.items()}
RAMPS.update({k: (v["zone"], v["kind"], "N") for k, v in TERRACED.items()})

CAMPS = {   # C01..C10 rects (V3.1); species per camp stay as in MapSpawnTable (BIBLE)
    "C01": (52, 49, 58, 53), "C02": (32, 53, 38, 57), "C03": (13, 43, 20, 48), "C04": (72, 43, 78, 48), "C05": (22, 29, 28, 32),
    "C06": (7, 19, 13, 23), "C07": (73, 29, 79, 33), "C08": (34, 10, 39, 14), "C09": (83, 3, 87, 7), "C10": (64, 5, 69, 10),
}
NEST = (3, 1, 14, 10)                            # Brambleback arena (walkable 'n'), wall = (2,0,15,11) minus arena minus the mouth
NEST_MOUTH = (12, 11, 14, 11)
DOOR = (56, 59, 2)                               # corridor x0, x1 and the door row (portal); lintel / arch x54-61 rows 0-2
GEMINI = (88, 6, 91, 11)                         # closed gate block (solid)
RUNESTONE = (60, 39, 61, 39)                     # QS1, solid; touch from (60, 40)
ANCIENT_ROOTS = (51, 10, 52, 11)                 # QS2, solid 2x2; touch from (51, 12)
FORESTS = {   # tree scatter areas (not filled; trunks keep off roads, camps, ramps, cliffs)
    "F01": (3, 53, 22, 59), "F02": (72, 48, 94, 59), "F03": (7, 42, 13, 50), "F04": (18, 27, 36, 33), "F05": (3, 12, 23, 23),
    "F06": (70, 27, 84, 35), "F07": (75, 15, 81, 25), "F08": (1, 27, 16, 33), "F09": (85, 27, 95, 39),
}
EDGE = 2                                         # forest border width on the west / east edges (rows 0 and 61-63 solid too)


def in_poly(px, py, poly):
    inside = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % n]
        if (y1 > py) != (y2 > py) and px < x1 + (py - y1) * (x2 - x1) / float(y2 - y1): inside = not inside
    return inside


def seg_dist(px, py, a, b):
    ax, ay = a; bx, by = b; dx, dy = bx - ax, by - ay
    t = 0.0 if dx == dy == 0 else max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / float(dx * dx + dy * dy)))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)


def line_dist(px, py, pts):
    return min(seg_dist(px, py, pts[i], pts[i + 1]) for i in range(len(pts) - 1))


def in_rect(x, y, r): return r[0] <= x <= r[2] and r[1] <= y <= r[3]


def tiers():
    """Tier per tile (0 / 1 / 2) and the area name per raised tile."""
    t = [[0] * W for _ in range(H)]; area = [[None] * W for _ in range(H)]
    for level, polys in ((1, L1), (2, L2)):
        for name, poly in polys.items():
            for y in range(H):
                for x in range(W):
                    if in_poly(x + 0.0001, y + 0.0001, poly) or any(abs(x - px) < 1e-6 and abs(y - py) < 1e-6 for px, py in poly):
                        t[y][x] = level; area[y][x] = name
    for y in range(NEST[1] - 1, NEST[3] + 2):              # the nest and its wall sit on the shelf
        for x in range(NEST[0] - 1, NEST[2] + 2): t[y][x] = max(t[y][x], 1)
    return t, area


def water(x, y): return line_dist(x, y, STREAM) <= STREAM_R


def road_at(x, y):
    return any(line_dist(x, y, pts) < w / 2.0 for pts, w in ROADS.values())


def ramp_at(x, y):
    for k in TRANSITIONS:
        if any(in_rect(x, y, r) for r in _segs(k)): return k
    for k, v in TERRACED.items():
        if in_rect(x, y, v["zone"]): return k
    return None


def cliff_tiles(t):
    """Solid tiles between two tiers, drawn the way a south-looking 2D camera sees a raised area:
    FACE = a lower tile whose N / NW / NE neighbour is higher (the visible cliff face is painted over it);
    RIM  = a higher tile with a lower neighbour to its W / E / N / NW / NE (those sides show no face, so the hero stops at the drawn edge
    instead of on an invisible wall on the lower grass). Together they seal every tier change; ramps re-open them."""
    out = set()
    for y in range(H):
        for x in range(W):
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    nx, ny = x + dx, y + dy
                    if not (0 <= nx < W and 0 <= ny < H) or (dx, dy) == (0, 0): continue
                    if dy == -1 and t[ny][nx] > t[y][x]: out.add((x, y))                 # face
                    if dy <= 0 and t[ny][nx] < t[y][x]: out.add((x, y))                  # rim
    # V3.4 (lead review "faces are thin ribbons"): south faces are FACE_ROWS tiles tall, so the second row under every face row is solid too
    for _ in range(FACE_ROWS - 1):
        for x, y in sorted(out):
            if y + 1 < H and t[y + 1][x] == t[y][x] and any(t[y - 1][x + d] > t[y][x] for d in (-1, 0, 1) if 0 <= x + d < W and y >= 1):
                out.add((x, y + 1))
    return out


FACE_ROWS = 2                                    # solid rows under a south-facing tier edge (the painted face is FACE_ROWS tiles tall)


def rows():
    t, area = tiers()
    g = [["g"] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            a = area[y][x]
            if a: g[y][x] = AREA_CHAR.get(a) or shelf_char(x, y)
    cliffs = cliff_tiles(t)
    for y in range(H):
        for x in range(W):
            if water(x, y): g[y][x] = "w"
            if road_at(x, y) and g[y][x] != "w": g[y][x] = "d"
    base = [r[:] for r in g]
    for x, y in cliffs:
        if g[y][x] != "w": g[y][x] = "x"
    for y in range(BRIDGE[1], BRIDGE[3] + 1):
        for x in range(BRIDGE[0], BRIDGE[2] + 1): g[y][x] = "B" if water(x, y) else "d"
    for y in range(H):                                     # ramps / stairs re-open the cliff tiles inside their rect (water stays water)
        for x in range(W):
            k = ramp_at(x, y)
            if k and g[y][x] == "x": g[y][x] = "d" if RAMPS[k][1] == "stairs" else base[y][x]
    # nest: arena 'n', thorny wall solid 't' except the mouth
    for y in range(NEST[1] - 1, NEST[3] + 2):
        for x in range(NEST[0] - 1, NEST[2] + 2):
            arena = in_rect(x, y, NEST); mouth = in_rect(x, y, NEST_MOUTH)
            g[y][x] = "n" if arena else ("d" if mouth else "t")
    # door: lintel + arch solid, corridor road
    for y in range(0, 2):
        for x in range(54, 62): g[y][x] = "T"
    for x in (54, 55, 60, 61): g[2][x] = "T"
    for y in range(DOOR[2], 16):
        for x in range(DOOR[0], DOOR[1] + 1): g[y][x] = "d"
    for r in (GEMINI, RUNESTONE, ANCIENT_ROOTS):
        for y in range(r[1], r[3] + 1):
            for x in range(r[0], r[2] + 1): g[y][x] = "T"
    # forest border: west / east edges, the north row (except the door), the HUD rows
    for y in range(H):
        for x in range(W):
            if x < EDGE or x >= W - EDGE or y >= H - 3 or (y == 0 and not 54 <= x <= 61): g[y][x] = "t"
    for x in range(46, 50): g[60][x] = "d"                  # the village gate (portal row)
    for v in TERRACED.values():                             # V4.1 switchbacks: solid zone, carved flights / landing
        x0, y0, x1, y1 = v["zone"]
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = "x"
        for r in v["open"]:
            for y in range(r[1], r[3] + 1):
                for x in range(r[0], r[2] + 1): g[y][x] = v["ch"]
    # walkable pockets cut off by cliffs / the stream (V3.1 F08 / F09) become forest
    seen = {START}; q = [START]
    while q:
        x, y = q.pop()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and g[ny][nx] not in SOLID: seen.add((nx, ny)); q.append((nx, ny))
    for y in range(H):
        for x in range(W):
            if g[y][x] not in SOLID and (x, y) not in seen: g[y][x] = "t"
    return ["".join(r) for r in g], t


SOLID = "Ttwx"
START = (47, 57)                                 # TauCloverMeadowsMap.GateArrival
