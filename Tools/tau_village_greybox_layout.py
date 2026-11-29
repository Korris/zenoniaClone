"""Willowbrook Village V6 "Compact Town" (27/11/2026, 116x66): the Taurus starting town, spread WEST -> EAST, houses close together, many turned 45 deg.

History: V5 "Oakvale Crossing" (160x80, ChatGPT tables) was approved, then the user played it: "cái làng này rộng quá đừng cho user cảm giác đi 1 hồi
mới tới 1 cái nhà, và nhà cũng đừng lúc nào cũng giống như idle down thẳng mặt xuống mà hãy làm map kiểu khuynh hướng 3d ví dụ những ngôi nhà chéo mặt".
V6 (ChatGPT chat "Ragnarok Và Đạo Chúa", concept + table docs/reference/world-design/village-v6-compact/): 116x66, a 10-row avenue, houses
shoulder to shoulder on both sides, 2-4 s (10-20 tiles) door to door; Guild Hall (front-facing, on the one raised court) and the east gate stay as landmarks,
most other houses face south-east / south-west (art drawn turned, never a rotated sprite). ChatGPT's table had overlapping rects (its boxes are
sprite boxes, its south-row doors sat north of the houses): this file keeps its districts, orientations and NPC spots and re-fits the grid ("V6 fix").
Houses are human scale (map-design-rules 29): their width comes from the door (tau_25d_props_layout.HUMAN_SCALE), their solid tiles from the sprite
(tau_village_house_footprints: a staircase along a turned house's walls).
Used by Tools/build-tau-greybox-rows.py (rows, checks), Tools/tau_village_props_layout.py (props) and Tools/build-tau-25d-ground.py (ground).
Coordinates are tiles, x right (0 = west), y down (0 = north); every rect is inclusive (x0, y0, x1, y1).
Row chars: T building / wall / prop block (solid)  t tree or forest (solid)  w water (solid)  g grass  d dirt path  p paving
"""
import random

W, H = 116, 66

START = (57, 33)                 # on the avenue in front of the Guild stairs
# East gate: the avenue runs off the east edge through the gatehouse (same art and geometry as V5: towers 6 rows each side of an 8-row passage)
GATE_ROWS = (29, 36)
GATE_X0 = 107                    # gatehouse tiles x107-115
PORTAL_X = 115
ARRIVAL = (103, 32)              # where Clover Meadows' gate lands a hero: on the avenue west of the gatehouse

# --- ground --------------------------------------------------------------------------------------------------------------------------------------
AVENUE = (3, 28, PORTAL_X, 37)          # 10 rows; its middle 6 rows (30-35) stay free of anything blocking
PLAZA_N = (40, 22, 77, 27)              # foot of the Guild stairs
PLAZA_S = (39, 38, 78, 44)              # statue + fountain, crowd room south of the avenue
SOUTH_LANE = (3, 57, 112, 59)           # the street the south houses' doors open on (their fronts face the camera)
SOUTH_LANES = ((23, 38, 25, 56), (37, 38, 39, 56), (64, 45, 68, 56), (88, 38, 91, 56), (108, 38, 112, 59))   # avenue -> south lane between houses

# --- raised Guild court ---------------------------------------------------------------------------------------------------------------------------
TERRACES = (
    dict(name="guild", plateau=(40, 2, 77, 19), wall_rows=(20, 21), x=(38, 79), stairs=((55, 63),), darken=0.92),
)
HEDGES = ((38, 2, 39, 21), (78, 2, 79, 21))
GUILD_FORECOURT = (40, 16, 77, 19)

# --- houses: (prop, tx = left tile, ty = front row, depth share of the sprite height) -----------------------------------------------------------------
# North row: fronts on row 27, doors open on the avenue (row 28). South row: fronts on row 56, doors on the south lane; their solid depth reaches up to
# ~85 % of the sprite (no walkable strip hidden behind a roof). SE / SW = front turned to face south-east / south-west.
HOUSES = (
    ("tauV6CardShopHouseSE", 3, 27, 0.6),       # B03 Monster Card shop (SE)
    ("tauV6NorthHouseSW", 24, 27, 0.6),         # B04 home (SW)
    ("tauV5GuildHallHouse", 44, 15, 0.6),       # B01 Guild Hall (front), on the court
    ("tauV6ForgeHallHouseSW", 83, 27, 0.6),     # B06 Forge (SW, its hearth faces the plaza)
    ("tauV5OreStoreHouse", 98, 27, 0.6),        # B07 ore store (front)
    ("tauV6InnHouseSE", 5, 56, 0.85),           # B08 Oak & Ember inn (SE)
    ("tauV6PetKeeperHouseSE", 26, 56, 0.85),    # B10 Pet Keeper (SE)
    ("tauV5ApothecaryHouse", 40, 56, 0.85),     # B05 apothecary (front)
    ("tauV5SouthHouse", 50, 56, 0.85),          # B09 home (front)
    ("tauV6TradeGuildHouseSW", 69, 56, 0.85),   # B12 trade guild (SW)
    ("tauV5SouthEastHouse", 93, 56, 0.85),      # B13 home (front)
)
KIOSKS = (("tauV5KioskStallWest", 27, 40), ("tauV5KioskStallEast", 81, 40))   # walk-through-free stalls on the avenue's south kerb (front row)
FOUNTAIN = (66, 39, 71, 43)                      # the V4 Sunwell fountain (basin solid)
STATUE = (43, 40, 46, 42)                        # Taurus statue
GATE_TOWERS = ((GATE_X0, 23, 115, GATE_ROWS[0] - 1), (GATE_X0, GATE_ROWS[1] + 1, 115, 42))
DISTRICTS = (("Guild court Z1", (40, 2, 77, 19)), ("Avenue", AVENUE), ("Plaza N", PLAZA_N), ("Plaza S", PLAZA_S), ("South lane", SOUTH_LANE))

def house_tiles():
    """{name: set of solid tiles} for every house that has art (tau_village_house_footprints), and {name: FootW}."""
    from tau_25d_props_layout import SIZE
    from tau_village_house_footprints import footprint
    tiles, fws = {}, {}
    for name, tx, ty, depth in HOUSES + tuple((n, x, y, 1.0) for n, x, y in KIOSKS):
        if name not in SIZE: continue
        w = SIZE[name][0]; fw = max(2, int(round(w)))
        if name.startswith("tauV5Kiosk"): t = {(x, y) for y in range(ty - 1, ty + 1) for x in range(tx + 1, tx + fw - 1)}   # counter rows only
        else: t = footprint(name, tx, ty, fw, w, depth)
        if t: tiles[name] = t; fws[name] = fw
        SIZE[name] = (w, fw, 0)   # the rows carry the footprint (FootH 0: the map class blocks nothing more)
    return tiles, fws


HOUSE_TILES, HOUSE_FW = house_tiles()


def rect(g, r, c):
    x0, y0, x1, y1 = r
    for y in range(max(0, y0), min(len(g), y1 + 1)):
        for x in range(max(0, x0), min(len(g[0]), x1 + 1)): g[y][x] = c


def is_stair(t, x): return any(a <= x <= b for a, b in t["stairs"])


def village():
    g = [["g"] * W for _ in range(H)]
    # forest: north rows 0-1, west x0-2, east x114-115 (the gate opens it), south rows 60-65 (63-65 under the HUD)
    rect(g, (0, 0, W - 1, 1), "t"); rect(g, (0, 0, 2, H - 1), "t"); rect(g, (114, 0, W - 1, H - 1), "t"); rect(g, (0, 60, W - 1, H - 1), "t")
    # grass behind the north row and round the court is forest too: nothing to walk to up there
    rect(g, (3, 2, 37, 12), "t"); rect(g, (80, 2, 113, 12), "t")
    for r in (AVENUE, PLAZA_N, PLAZA_S, SOUTH_LANE, GUILD_FORECOURT) + SOUTH_LANES: rect(g, r, "p")
    for r in GATE_TOWERS: rect(g, r, "T")
    rect(g, (GATE_X0, GATE_ROWS[0], W - 1, GATE_ROWS[1]), "p")
    for r in HEDGES: rect(g, r, "t")
    for t in TERRACES:
        for y in t["wall_rows"]:
            for x in range(t["x"][0], t["x"][1] + 1): g[y][x] = "p" if is_stair(t, x) else "T"
    for tiles in HOUSE_TILES.values():
        for x, y in tiles:
            if 0 <= x < W and 0 <= y < H: g[y][x] = "T"
    for r in (FOUNTAIN, STATUE): rect(g, r, "T")
    scatter_trees(g)
    seal_pockets(g)
    return g


def seal_pockets(g):
    """Grass closed off from the start becomes forest (map-design-rules 6: every walkable tile reaches the spawn)."""
    seen, todo = {START}, [START]
    while todo:
        x, y = todo.pop()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and g[ny][nx] not in "Ttw": seen.add((nx, ny)); todo.append((nx, ny))
    for y in range(H):
        for x in range(W):
            if g[y][x] not in "Ttw" and (x, y) not in seen: g[y][x] = "t"


def scatter_trees(g):
    """A few single trees on leftover grass (>= 2 tiles from anything that is not grass), never in a district."""
    rng = random.Random(27112026)
    keep = [r for _, r in DISTRICTS]
    busy = [(x, y) for y in range(H) for x in range(W) if g[y][x] not in "gt"]
    for _ in range(500):
        x, y = rng.randint(3, W - 4), rng.randint(2, H - 7)
        if any(r[0] - 1 <= x and x <= r[2] + 1 and r[1] - 1 <= y and y <= r[3] + 1 for r in keep): continue
        if any(abs(x - bx) <= 2 and abs(y - by) <= 2 for bx, by in busy if abs(x - bx) <= 3 and abs(y - by) <= 3): continue
        g[y][x] = "t"
