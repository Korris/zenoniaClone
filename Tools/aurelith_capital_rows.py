"""Collision of Aurelith Capital (96 x 64, 28/11/2026), read by Tools/build-willowbrook-village-painted.py rows aurelith.

The painting is a dense grid city (hundreds of houses), too many blocks to outline by hand like Willowbrook V8, so the rows start from a colour
classifier on the INSTALLED ground (Assets/ArtLibrary/maps/aurelith/ground/aurelith-capital-ground-full.jpg): a tile is open when >= OPEN_FRAC of its
pixels (on the master layout, see GROUND) are the pale lilac / beige paving AND flat (no window / roof / leaf edges). Then hand overrides from the zoomed grid crops, in order:
FORCE_SOLID (statue plinth, lamp-free building fronts the classifier let through, the arches of the gates), FORCE_OPEN (painted stairs, roof terraces,
station terrace and platform, the bridge, gate feet: stone steps read as "edges" to the classifier), WATER (canal). Last: every open tile not
connected to START is closed (roof tops and court yards that happen to be paving coloured), the 3 HUD rows and the border are solid.
PAINT is emitted as 1x1 rects so the shared build_rows() applies it unchanged.  p paving  w water  T solid  H building footprint (solid, never
rounded into an ellipse). Then footprint collision (see footprint_grid below).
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
    (65, 39, 65, 40),          # lamp post SW of the station stairs: drawn by the w5 redraw (04/12 rigid install), not in the master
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


# Footprint collision (04/12/2026, user: "khi user đi qua các đồ vật, tòa nhà mà đi ở trên thì user sẽ bị che, nhưng khi đụng ngang cây cột đèn
# hoặc đi từ dưới lên thì sẽ bị đụng"): every object keeps only its base solid, the height above it opens (Tools/painted_map_footprints.py);
# Tools/painted_map_occluders.py cuts the opened objects out of the painting as occluders y-sorted at their base. Painted stairs and raised
# terraces (FORCE_OPEN) are protected: no opening under or beside them. NO_FOOTPRINT: blocks that must stay whole (hand list, x0, y0, x1, y1).
NO_FOOTPRINT = [
    (78, 38, 95, 46),          # rail tracks + train below the station terrace (not ground behind anything)
    (10, 15, 19, 21),          # Bank front: its door landing tiles are classifier-open, not ground behind the facade
    (66, 37, 68, 40),          # planter + lamp between the plaza and the raised station terrace west of its stairs (would skip the stairs)
]
FOOTPRINT_MAX_OPEN = 2   # 4 let the hero walk to the dormers of a 9-row house (looked like walking inside it, 04/12 in-game check)
# lamp bases standing right on a planter / bench (no ground between them in the picture, so the run is not split): stay solid
KEEP_SOLID = [(65, 40)]
# lamp posts: template matching (one lamp cut from the picture), every hit's base tile blocks, its shaft / head tiles open (occluder per lamp)
LAMP_TEMPLATE = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aurelith", "occluders", "aurelith-lamp-post-template.png")
POST_THRESHOLD = 0.5
POSTS = []
NO_SPLIT = [(47, 26, 55, 34)]   # Libra statue: gaps between the scales / wings are not ground, the whole statue stands on its plinth
INSTALLED_CHUNKS = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "aurelith-capital-ground-r%dc%d.png")


def _protected():
    return {(x, y) for x0, y0, x1, y1 in FORCE_OPEN for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}


# Painted props on the paving (07/12/2026, user: "chậu cây ở tòa nhà có 2 cây kiếm trên chỗ cầu thang ... theo trickster online design thì những chậu
# cây ko thể đi xuyên đc, cả bàn ghế"; ChatGPT docs/reference/world-design/aurelith-capital/aurelith-prop-collision-chatgpt.txt: every solid prop
# drawn in a walkable area gets a foot collider, the tall part is an occluder). The colour classifier read many pots / planters / benches / tables
# as paving (light stone rims, pale wood), so they had no collision at all. Auto pass on the INSTALLED picture: an open tile whose lower 2/3 is
# >= PROP_COVER object pixels (object_mask) and whose tile below is open paving with little object (= the BASE of a thing standing on the street)
# turns solid. Runs AFTER footprint_open and only on tiles the classifier itself read as paving (never on the 2 rows opened behind a house), so
# only the foot row blocks (rule 11): the low leaves / table top above stay walkable (no occluder: they are 1 tile or less tall). Stairs / terraces (FORCE_OPEN), NO_FOOTPRINT rects and PROP_SKIP never close.
PROP_COVER = 0.45
PROP_BELOW_MAX = 0.30
PROP_SKIP = [
    (30, 21, 30, 21),   # tree canopy over the street west of the Market shop pots (the only link to the Bank district once the pot 31,20 blocks)
    (79, 26, 79, 26),   # west tile of the flower bed south of the Guild: the street there is 1 tile (station roof south), stays the way through
    (39, 40, 39, 40),   # leaves of the plaza tree west of its trunk (ChatGPT review: block the planter, not the canopy)
    (50, 26, 50, 26),   # star on top of the Libra statue (height, not a foot)
    (23, 57, 23, 57),   # shaft of the lamp on the SW street (its base tile 23,58 is the foot, PROP_EXTRA)
]
# (x, y) prop feet the auto pass misses (hand, read on 60-80 px / tile crops): pots inside the FORCE_OPEN stair rects, a lamp base
PROP_EXTRA = [
    (73, 24), (74, 24), (75, 24),   # Guild front stairs: shrub + cone pot + planter east of the steps (the user's report); steps 70-72 stay open
    (15, 20),                       # Bank front stairs: cone pot west of the steps
    (37, 18),                       # Central Market door steps: cone pot west of the steps
    (27, 18),                       # Market west stair: cone pot at its foot
    (23, 58),                       # lamp base on the SW street
    # ChatGPT review 07/12 (P0): whole base of the long planter west of the Guild stairs, front legs of the 2 benches SW of the plaza
    (66, 26), (68, 25), (68, 26),
    (37, 43), (38, 43), (42, 45), (43, 45),
]
PROP_FEET = []          # filled by footprint_grid: the tiles closed by the prop pass


def close_prop_feet(g, obj, protect, classified):
    T = 64
    o = obj.reshape(H, T, W, T)
    low = o[:, T // 3:, :, :].mean((1, 3)); full = o.mean((1, 3))
    def skip(x, y): return (x, y) in protect or any(x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in PROP_SKIP + NO_FOOTPRINT)
    out = []
    for y in range(1, H - 4):
        for x in range(W):
            if g[y][x] != "p" or classified[y][x] != "p" or skip(x, y) or low[y, x] < PROP_COVER: continue
            if g[y + 1][x] != "p" or full[y + 1, x] > PROP_BELOW_MAX: continue
            out.append((x, y))
    out += [t for t in PROP_EXTRA if t not in out]
    for x, y in out: g[y][x] = "T"
    return out


# Walls / roofs left walkable (07/12/2026, user test of the prop fix: "có nhiều chỗ vẫn đi xuyên tường vô văn", hero standing inside the Guild
# facade between the door and the east wing, on the Guild roof edge behind the terrace planters). The colour classifier reads the pale stone
# facades / roof terraces as paving, and stairs / LINKS connect them to the streets, so the flood fill keeps them; no occluder piece covers
# them (they are not the opened top of a run), so the hero is drawn over the building. Pass: an open tile whose picture is mostly object
# (object_mask >= WALL_COVER) and where the occluder pieces sorted south of it cover < WALL_OCCL_MIN of the hero box (this tile + the one
# above) closes. Opened tops of runs (rule 11) have their piece and stay open; protected stairs / decks and lamp shafts (thin) are skipped.
WALL_COVER = 0.5
WALL_OCCL_MIN = 0.25
OCCLUDER_JSON = os.path.join(ROOT, "Assets", "Resources", "Data", "maps", "aurelith-capital-occluders.json")
OCCLUDER_PAGES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles", "aurelith-capital-occluders-%d.png")
WALL_CLOSED = []
# Guild roof terrace (east of the main block, up the switchback stair): only the deck floor between the planter rows and the stair top is
# ground; the strip along the upper facade, the planters and the bench are solid (hero stood on the roof edge, D:/gg.png 07/12)
# Side entrances (07/12, user rule, docs/map-design-rules.md "Lối vào nhà"): a terrace reached by a side stair is reachable ONLY by that stair.
GUILD_DECK_SOLID = [(75, 16, 80, 18), (76, 19, 83, 19), (81, 16, 85, 16), (80, 17, 83, 17),   # Guild deck: upper-facade strip, planters, bench, back corner
                    (75, 18, 75, 21),                                                         # facade pier between the Guild door and the east wing
                    (46, 10, 46, 11),
                    (10, 11, 10, 11),                                                         # Bank roof terrace: bench (planter 7,11 stays: only way along the 1-row deck)
                    (32, 13, 34, 13)]                                                         # Market west terrace: flower planter                                                         # Market east terrace (foot of the wall tower door 44,9): no
                                                                                              # side step onto it from the avenue pavement, only its stair


def occluder_cover():
    """Per tile: occluder alpha drawn over a hero standing there (pieces whose base row is south of the tile), over the 2-tile hero box."""
    import json
    T = 64
    d = json.load(open(OCCLUDER_JSON, encoding="utf8"))
    pages = [np.asarray(Image.open(OCCLUDER_PAGES % i).convert("RGBA"))[..., 3] > 40 for i in range(d["pages"])]
    out = np.zeros((H, W), np.float32)
    acc = {}
    for pc in d["pieces"]:
        a = pages[pc["p"]][pc["ay"]:pc["ay"] + pc["h"], pc["ax"]:pc["ax"] + pc["w"]]
        acc.setdefault(pc["by"], []).append((pc["mx"], pc["my"], a))
    for by, lst in acc.items():
        m = np.zeros((H * T, W * T), bool)
        for mx, my, a in lst:
            hh, ww = a.shape
            m[my:my + hh, mx:mx + ww] |= a
        cov = m.reshape(H, T, W, T).mean((1, 3))
        box = cov.copy(); box[1:] = (cov[1:] + cov[:-1]) / 2
        for y in range(min(by, H)):
            out[y] = np.maximum(out[y], box[y])
    return out


WALL_POCKET_MAX = 6   # a closed wall tile may cut off at most this many tiles (the nook behind it), never a street


def _reach_count(g):
    from scipy.ndimage import label
    lab, _ = label(np.array([[c == "p" for c in r] for r in g]))
    k = lab[START[1], START[0]]
    return int((lab == k).sum()) if k else 0


def close_walls(g, obj, protect):
    T = 64
    cov = obj.reshape(H, T, W, T).mean((1, 3))
    occ = occluder_cover()
    posts = {(x, y - k) for x, y in [((b[1] + b[3] // 2) // T, (b[2] + b[4] - 8) // T) for b in POSTS] for k in range(0, 4)}
    out = []
    base = _reach_count(g)
    for y in range(H):
        for x in range(W):
            if g[y][x] != "p" or (x, y) in protect or (x, y) in posts: continue
            if cov[y, x] >= WALL_COVER and occ[y, x] < WALL_OCCL_MIN:
                g[y][x] = "T"
                if _reach_count(g) < base - 1 - WALL_POCKET_MAX: g[y][x] = "p"   # it carried a street / district: keep (report on the crops)
                else: base = _reach_count(g); out.append((x, y))
    for x0, y0, x1, y1 in GUILD_DECK_SOLID:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if g[y][x] == "p": g[y][x] = "T"; out.append((x, y))
    return out


def footprint_grid():
    """(grid with footprint collision, opened runs [(x, top, base, opened)])."""
    import sys
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from painted_map_footprints import footprint_open, load_chunks, object_mask
    from painted_map_footprints import detect_posts
    global POSTS
    g = grid()
    img = load_chunks(INSTALLED_CHUNKS, 4, 4)
    obj = object_mask(img, g)   # splits a column run where the picture shows ground between two objects
    POSTS = [b for b in detect_posts(img, LAMP_TEMPLATE, POST_THRESHOLD)]
    classified = [list(r) for r in g]
    fg, runs = footprint_open(g, protect=_protected(), no_open=NO_FOOTPRINT, max_open=FOOTPRINT_MAX_OPEN, obj=obj, start=START, keep_solid=KEEP_SOLID,
                              posts=POSTS, no_split=NO_SPLIT)
    global PROP_FEET
    fg = [list(r) for r in fg]
    PROP_FEET = close_prop_feet(fg, obj, _protected(), classified)
    global WALL_CLOSED
    WALL_CLOSED = close_walls(fg, obj, _protected())
    # pockets a closed prop foot cut off (the walk-behind tiles of that prop, a 1-tile nook between a planter and a bench) close too
    seen, st = set(), [START]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < W and 0 <= y < H) or fg[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(H):
        for x in range(W):
            if fg[y][x] == "p" and (x, y) not in seen: fg[y][x] = "T"
    return fg, runs


GRID, RUNS = footprint_grid()
PAINT = [(ch, x, y, x, y) for y, row in enumerate(GRID) for x, ch in enumerate(row) if ch != "T"]
