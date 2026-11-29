"""Props of Clover Meadows V3.1 "Layered Meadow" (27/11/2026) for Tools/place-tau-25d-props.py meadows (layout: Tools/tau_clover_v3_layout.py).

ChatGPT V3.1 rules (docs/reference/world-design/clover-v2-diagonal/clover-v3-spec-chatgpt-1.txt): trees in clusters (75 % clustered, 3-7 trees,
mixed heights, the gold Taurus oak mixed with green / olive trees), trunks >= 2 tiles off roads, never in camps / ramps / cliffs, flowers and
bushes at cliff feet, tree feet, banks and road edges, camps 65-75 % open. Stairs RS4-RS6 are stone flights lying under the units (name has
"TerraceStairs", MapScenery draws them under everyone), B1 a long flat bridge, a waterfall where the Mushroom rise drops into the stream.
"""
import random, re
import tau_clover_v3_layout as CL
from tau_25d_props_layout import SIZE, fill_forest

# new art (Assets/ArtLibrary/maps/taurus/clover-v3/clover-v3-props-sheet-chatgpt-1.png, cut to props/cut): widths so the treads / deck match the tiles
SIZE.update({
    "tauCloverTerraceStairs4": (10.8, 4, 0, 0.64),   # treads = 37 % of the sprite -> 4 tiles; squashed 0.5 so the flight climbs ~1.5 tiles (face 1 tile)
    "tauCloverTerraceStairs6": (11.8, 6, 0, 0.64),   # treads 51 % -> 6 tiles
    "tauCloverLongBridge": (8.0, 4, 0, 0.98),       # deck between the rails ~3.2 tiles over the 4 bridge columns, 7.3 tiles long (rows 35-41)
    "tauCloverWaterfall": (3.2, 3, 0),
    "tauBrookRunestone": (1.8, 2, 1),               # V3.1 QS1 is 2 x 1
})
# V5 (27/11/2026, user: pasted transition sprites "look unrelated"): the ground is one ChatGPT painting with every tier link painted in
PAINTED = True
GREEN = ["tauRoundTreeA", "tauRoundTreeB", "tauPineTree", "tauPineTreeSmall"]
GOLD = ["tauMeadowOakTree", "tauMeadowOakMediumTree", "tauYoungTree"]
DECOR = {
    "g": ["tauDaisyFlowers", "tauYellowFlowers", "tauCloverPatch", "tauTallGrass", "tauLowBush"],
    "h": ["tauBurrowMoundA", "tauBurrowMoundB", "tauBurrowEntrance", "tauCloverPatch", "tauBankFlowers"],
    "m": ["tauRedMushroomsBig", "tauAmberMushrooms", "tauMushroomRing", "tauMushroomStump", "tauSporePuffs", "tauShadedBush"],
    "b": ["tauBrambleRootHeap", "tauThornyTrunkLog", "tauShadedBush", "tauFern", "tauRockCluster"],
    "e": ["tauFern", "tauStumpRooted", "tauRockCluster", "tauBrokenTrunkLog", "tauShadedBush"],
    "r": ["tauSacredRoots", "tauRuneStoneBroken", "tauFern", "tauRockCluster"],
}
FOOT = ["tauRockCluster", "tauFern", "tauLowBush", "tauYellowFlowers", "tauPebbles", "tauDaisyFlowers"]   # at cliff feet
BANK = ["tauReedsLarge", "tauRiverbankRocks", "tauLilyBank", "tauReedsSmall"]


def transition_stretch(name, width_tiles, height_tiles):
    """Vertical stretch so the cut piece, scaled to width_tiles, is height_tiles tall (the tier link's rows + the lip above + 1 row below)."""
    import os
    from PIL import Image
    import numpy as np
    a = np.asarray(Image.open(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "ArtLibrary", "maps", "taurus", "props", "cut", name + ".png")))[..., 3]
    cols = np.nonzero(a.max(0) > 40)[0]; rows_ = np.nonzero(a.max(1) > 40)[0]
    natural = width_tiles * (rows_[-1] - rows_[0] + 1) / float(cols[-1] - cols[0] + 1)
    return round(height_tiles / natural, 3)


def stairs_foot_row(rect, tier):
    """Row just south of the face inside a stairs rect (the flight's bottom-left footprint row)."""
    x0, y0, x1, y1 = rect
    for y in range(y0, y1 + 1):
        if y + 1 < CL.H and tier[y][x0 + 1] > tier[y + 1][x0 + 1]: return y + 1 + CL.FACE_ROWS   # V3.4: below the 2-row face
    return y1


def plan_props(rows):
    """The full V3-V4 prop plan (trees, rocks, ruins, decor...): since V5 it is only the LAYOUT the ChatGPT painting follows and the source of the
    trunk / rock solids baked into the rows (bake_footprints); in game only FUNCTIONAL stays a sprite (meadows_props)."""
    H, W = len(rows), len(rows[0])
    _, tier = CL.rows()
    rng = random.Random(27112026)
    out = [
        ("tauShrineEntrance", 54, 2), ("tauGeminiGateMarker", 88, 11),
        ("tauBrookRunestone", CL.RUNESTONE[0], CL.RUNESTONE[3]), ("tauAncientRootsStones", CL.ANCIENT_ROOTS[0], CL.ANCIENT_ROOTS[3]),
        ("tauNestMound", 3, 3), ("tauBrambleRootHeap", 12, 2), ("tauBrambleRootHeap", 4, 9),
        ("tauMeadowOakMediumTree", 1, 7), ("tauTuskedStone", 2, 6), ("tauYoungTree", 1, 10),   # west edge of the nest
        ("tauCloverLongBridge", CL.BRIDGE[0], CL.BRIDGE[3]),
        ("tauCloverWaterfall", 20, 35),
        ("tauElderwoodOakTree", 88, 8), ("tauElderwoodOakTree", 91, 7),   # behind the Gemini gate art (its block is 6 rows deep)
    ]
    # V3.5 Meadow Access Pass: one flat painted piece per tier link (A1-A7, ChatGPT sheet), lying under the units ("Inlay" = MapScenery.LiesFlat),
    # its bottom-left footprint tile on the lower ground at the link's bbox, sized to cover the bbox (+1 tile each side over the tapered faces)
    for k, v in CL.TERRACED.items():   # V4.1 switchbacks: flights / landing / terrace bands, each (name, x, bottom row, width, height in tiles)
        for name, x, y, w, h in v["art"]:
            out.append((name, x, y))
            SIZE[name] = (float(w), w, 0, transition_stretch(name, float(w), h))
    for k, (r, kind, d) in CL.RAMPS.items():
        if k in CL.TERRACED: continue
        name = CL.TRANSITIONS[k][3]
        w = r[2] - r[0] + 1; h = r[3] - r[1] + 1
        out.append((name, r[0] - 1, r[3] + 1))
        SIZE[name] = (w + 2.0, w + 2, 0, transition_stretch(name, w + 2.0, h + 2.4))
    taken = set()
    for n, x, y in out:
        for dy in range(-2, 2):
            for dx in range(-1, SIZE[n][1] + 1): taken.add((x + dx, y + dy))
    camps = list(CL.CAMPS.values())
    in_camp = lambda x, y, m=0: any(c[0] - m <= x <= c[2] + m and c[1] - m <= y <= c[3] + m for c in camps)
    near_ramp = lambda x, y, m=1: any(r[0] - m <= x <= r[2] + m and r[1] - m <= y <= r[3] + m for r, _, _ in CL.RAMPS.values())
    road = [(x, y) for y in range(H) for x in range(W) if rows[y][x] in "dB"]
    rd = [[min((max(abs(x - a), abs(y - b)) for a, b in road if abs(x - a) <= 4 and abs(y - b) <= 4), default=99) for x in range(W)] for y in range(H)]

    def zone_of(x, y):
        if rows[y][x] in "t" and CL.NEST[0] - 1 <= x <= CL.NEST[2] + 1 and y <= CL.NEST[3] + 1: return "bramble"
        if y <= 26 and x >= 30: return "old"
        if y <= 26: return "bramble"
        return "meadow"
    trunks = fill_forest(rows, rng, lambda n, x, y: (n, x, y), out, taken, zone_of)
    # V3.2 (review 1): gold trees down to ~55-60 %, the rest olive / deep green (village sheet trees), so the woods are not one yellow wall
    SWAP = {"tauMeadowOakTree": "tauRoundTreeA", "tauMeadowOakTreeB": "tauRoundTreeB", "tauMeadowOakMediumTree": "tauRoundTreeB", "tauMeadowOakMediumTreeB": "tauPineTree", "tauYoungTree": "tauPineTreeSmall"}
    out[:] = [(SWAP[n] if n in SWAP and rng.random() < 0.4 else n, x, y) for n, x, y in out]
    # clusters on walkable ground inside the forest areas: trunk tile blocked by the map class (FootH 1)
    def free_tile(x, y):
        return (rows[y][x] in "ghmber" and rd[y][x] >= 3 and not in_camp(x, y, 2) and not near_ramp(x, y, 2) and (x, y) not in taken
                and all(rows[y + dy][x + dx] not in "xwTB" for dy in (-1, 0, 1, 2) for dx in (-1, 0, 1) if 0 <= y + dy < H and 0 <= x + dx < W)
                and not below_face(x, y))
    def below_face(x, y):   # round 4: a crown 4 rows tall standing within 4 rows south of a face hides the face (and the hero at its foot)
        return any(0 <= y - d and rows[y - d][x + e] == "x" and tier[y - d][x + e] == tier[y][x] for d in range(1, 5) for e in (-1, 0, 1) if 0 <= x + e < W)
    for fx0, fy0, fx1, fy1 in CL.FORESTS.values():
        for y in range(max(1, fy0), min(H - 3, fy1 + 1)):
            for x in range(max(2, fx0), min(W - 2, fx1 + 1)):
                if not free_tile(x, y) or rng.random() > 0.42 or any((x - a) ** 2 + (y - b) ** 2 < 2.7 ** 2 for a, b in trunks): continue
                trunks.append((x, y))
                pool = GREEN if rng.random() < 0.45 else GOLD
                if rows[y][x] in "er" and rng.random() < 0.5: pool = ["tauElderwoodOakTree", "tauElderwoodOakTreeB"]
                out.append((rng.choice(pool), x, y))
    # V3.3 (review 2): 2-4 small old-architecture pieces on every L2 terrace (fallen column, plinth, broken rune stone), off the lanes and camps
    for name, poly in CL.L2.items():
        spots = [(x, y) for y in range(H) for x in range(W) if rows[y][x] == "r" and CL.in_poly(x + 0.0001, y + 0.0001, poly) and free_tile(x, y)]
        rng.shuffle(spots); placed = []
        for x, y in spots:
            if len(placed) >= 3: break
            if any(abs(x - a) < 4 and abs(y - b) < 4 for a, b in placed + trunks): continue
            placed.append((x, y)); trunks.append((x, y))
            out.append((rng.choice(["tauAncientSlab", "tauRootColumn", "tauRuneStoneBroken"]), x, y))
    # any forest tile still bare (fill_forest skips the tiles reserved round the fixed props): a young tree, else it reads as an invisible wall
    standing = [(x, y) for n, x, y in out if SIZE[n][2] > 0]
    for y in range(1, H - 3):
        for x in range(W):
            if rows[y][x] == "t" and not any(abs(x - a) <= 1 and 0 <= b - y <= 3 for a, b in standing):
                standing.append((x, y)); out.append(("tauYoungTree", x, y))
    # south edge (HUD rows): a tree line, bushes only either side of the village gate
    for i, x in enumerate(range(1, W, 3)):
        if 40 <= x <= 55: out.append(("tauWideBush" if i % 2 else "tauLowBush", x, 62)); continue
        out.append((rng.choice(GOLD + GREEN[:2]), x, 61 + (i % 2)))
    # flat decor: cliff feet, banks, road edges, a little elsewhere; never in camps (rims only) or on stairs / bridge
    decor = []
    for y in range(1, H - 3):
        for x in range(2, W - 2):
            c = rows[y][x]
            if c not in DECOR or in_camp(x, y) or (x, y) in taken or near_ramp(x, y, 0): continue
            foot = y >= 2 and rows[y - 1][x] == "x" and tier[y - 1][x] == tier[y][x] and tier[y - 2][x] > tier[y][x]
            bank = any(0 <= y + d < H and rows[y + d][x] == "w" for d in (-1, 1))
            p = 0.30 if foot else (0.20 if bank else (0.04 if 1 <= rd[y][x] <= 2 else (0.03 if in_camp(x, y, 2) else 0.012)))   # V3.2: loose flowers -35 %
            if rng.random() > p or any(abs(x - a) < 2 and abs(y - b) < 2 for a, b in decor): continue
            decor.append((x, y))
            out.append((rng.choice(FOOT if foot else (BANK if bank else DECOR[c])), x, y))
    # rim tiles (solid top edge with no face: W / E / N sides): V3.4 (lead: "layered tree clusters along tier edges") trees stand on ~35 % of
    # them (green / gold mixed) so the edge reads as a wooded bank in front of / behind the hero, low bushes on the rest; never a tree with a
    # road or a camp within 4 rows north of it (2D has no fade: its crown would hide the hero walking there, Sổ lỗi 27/11)
    def lane_north(x, y):
        return any(0 <= y - d and (rows[y - d][x + e] in "dB" or in_camp(x + e, y - d)) for d in range(1, 5) for e in (-1, 0, 1) if 0 <= x + e < W)
    for y in range(1, H - 3):
        for x in range(2, W - 2):
            if rows[y][x] != "x" or tier[y][x] == 0 or (x, y) in taken or near_ramp(x, y, 1): continue
            if rng.random() < 0.35 and not lane_north(x, y) and not any((x - a) ** 2 + (y - b) ** 2 < 2.4 ** 2 for a, b in trunks):
                trunks.append((x, y)); out.append((rng.choice(GREEN + GOLD), x, y)); continue
            if rng.random() < 0.5 and not any(abs(x - a) < 2 and abs(y - b) < 2 for a, b in decor):
                decor.append((x, y)); out.append((rng.choice(["tauLowBush", "tauShadedBush", "tauFern", "tauRockCluster"]), x, y))
    # ragged forest border: trunks on open ground next to the forest band (2-4 tile bulges), off lanes / camps / ramps
    for y in range(2, H - 4):
        for x in range(2, W - 2):
            if not free_tile(x, y) or not any(rows[y + dy][x + dx] == "t" for dy in (-2, -1, 0, 1, 2) for dx in (-2, -1, 0, 1, 2) if 0 <= y + dy < H and 0 <= x + dx < W): continue
            if rng.random() < 0.3 and not lane_north(x, y) and not any((x - a) ** 2 + (y - b) ** 2 < 2.5 ** 2 for a, b in trunks):
                trunks.append((x, y)); out.append((rng.choice(GREEN + GOLD), x, y))
    # V3.5 (user polish: empty south meadow): a few small vignettes on the open grass south of the stream (rock + bush + flowers, 3-5 pieces),
    # away from roads (>= 3), camps (+2) and each other (>= 9 tiles); all walk-through
    spots = []
    for y in range(44, H - 5):
        for x in range(4, W - 4):
            if rows[y][x] != "g" or rd[y][x] < 3 or in_camp(x, y, 2) or (x, y) in taken: continue
            if any(abs(x - a) < 9 and abs(y - b) < 7 for a, b in spots) or rng.random() > 0.05: continue
            spots.append((x, y))
            for dx, dy, n in ((0, 0, "tauMossyBoulder" if rng.random() < 0.3 else "tauRockCluster"), (2, 0, "tauLowBush"), (-1, 1, "tauDaisyFlowers"), (1, 1, "tauCloverPatch"), (3, 1, "tauYellowFlowers")):
                xx, yy = x + dx, y + dy
                if rows[yy][xx] == "g" and rd[yy][xx] >= 2 and not in_camp(xx, yy, 1):
                    out.append(("tauRockCluster" if n == "tauMossyBoulder" else n, xx, yy))
    return out


# V5 (27/11/2026, user: "không áp dụng kiểu vẽ sprite nữa ... nó vẽ đẹp hơn là nó dựng từng chi tiết"): EVERYTHING that is map art is painted into the
# ground by ChatGPT (Tools/clover-painted-ground.py); only functional objects stay sprites: the two quest touch stones.
FUNCTIONAL = re.compile(r"Runestone|AncientRootsStones")
_PLAN = None


def plan():
    global _PLAN
    if _PLAN is None: _PLAN = plan_props(CL.rows()[0])
    return _PLAN


# TREES_PAINTED: the user said "paint everything" (trees too); the lead is confirming, since the old Frost Hollow kept trees / rocks as sprites.
# False = terrain (cliffs, stairs, terraces, bridge, stream, paths, flowers, small rocks) painted, trees / big rocks / pillars / gates stay sprites.
TREES_PAINTED = False
STANDING = re.compile(r"Tree|Oak|Pine|Bramble(Wall|BushRound)|MossyBoulder|RootColumn|AncientSlab|Shrine|Gemini|Runestone|AncientRootsStones|NestMound|TuskedStone")


def meadows_props(rows):
    if not PAINTED: return plan()
    if TREES_PAINTED: return [p for p in plan() if FUNCTIONAL.search(p[0])]
    return [p for p in plan() if STANDING.search(p[0])]


def bake_footprints(rows):
    """Rows (list of lists) with every blocking footprint of the plan (tree trunks, bramble walls, boulders, pillars) made solid 't': the painting
    shows them, no sprite / MapProp is left to block them."""
    H, W = len(rows), len(rows[0])
    if not TREES_PAINTED: return rows   # trees / rocks are still MapProps: BlockPropFootprints blocks their tiles
    for name, tx, ty in plan():
        if FUNCTIONAL.search(name) or name not in SIZE: continue
        fw, fh = SIZE[name][1], SIZE[name][2]
        for y in range(ty - fh + 1, ty + 1):
            for x in range(tx, tx + fw):
                if 0 <= x < W and 0 <= y < H and rows[y][x] not in "TtwxdB": rows[y][x] = "t"
    return rows
