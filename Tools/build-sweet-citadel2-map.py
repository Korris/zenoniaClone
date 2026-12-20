"""Sweet Citadel map 2 "Royal Sugar Palace" (sweetCitadel2), V5.0 96 x 96 tiles, 64 px / tile (16/12/2026; replaces the V4.2 48 x 96 map).

Map rule 36 (docs/map-design-rules.md): the game map is the approved concept. Ground = the painted ground-only canvas, props = the existing sprites
placed where the approved overview draws them (Tools/data/sweet-citadel-v5/map2/placement.json, read off the overview on a tile grid and fitted to
the PAINTED ground, not to the overview's monster rows), fields = the dirt patches traced from the canvas (fields-from-art.json).

Reads  Assets/ArtLibrary/sweet-citadel/ground-v5/map2/canvas.png       6144 x 6144 ground only
       Assets/ArtLibrary/sweet-citadel/full-map-v5/map2/sc-v5-M2-overview-4.png   approved overview (flower density of the meadows)
       Tools/data/sweet-citadel-v5/map2/{placement.json, fields-from-art.json, layout.json}
       Tools/data/sweet-citadel1/prop-sizes.json                       scp* sprite sizes (tiles)
       Assets/ArtLibrary/sweet-citadel/castle-v4/                      castle-full / base / top + castle-meta.json (stairs, baseline)
Writes Assets/Resources/Sprites/village/tiles/sweet-citadel2-ground-r{0-3}c{0-3}.png + -minimap.png   (1536 px chunks = 24 tiles, minimap 3 px / tile)
       Assets/Resources/Data/maps/sweet-citadel2-props.json            blocking MapProps, render-only decor, the castle hook entry
       Assets/Scripts/Maps/SweetCitadel2Map.cs                         the rows between BEGIN / END PAINTED ROWS
       Tools/data/sweet-citadel-v5/map2/game/                          collision overlay, composite preview, side-by-side with the overview, report
Collision: painted ground (roads, plazas, fields, grass meadows) walks; solid = the outer ring (except the west lane), the HUD rows 93-95, the castle
(feet down to the lowest opaque pixel of each column, the stairs open), the grass under the tree / hedge masses (minus 2 rows at a mass top where only
crowns hang: the hero walks behind them), the feet of the props. East edge: the Archbaker Chronos pad is painted, the map does not exist -> no portal,
x 95 stays solid (dead end like every unbuilt exit).
Usage: python Tools/build-sweet-citadel2-map.py [--check] [--v5-ground]   (--check: no game files written, only the checks + previews;
       --v5-ground: chunks from the V5.1 canvas even when the V6 style canvas exists. Collision always comes from the V5.1 canvas.)
"""
import json, os, random, re, shutil, sys
from collections import deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = lambda *a: os.path.join(REPO, *a)
CANVAS = P('Assets/ArtLibrary/sweet-citadel/ground-v5/map2/canvas.png')
# V6 style repaint (approved sample sweet-citadel-style-sample-v1.png + palette V2.0, 16/12/2026): Tools/sweet-citadel-v4-ground-windows.py m2v6style
STYLE_CANVAS = P('Assets/ArtLibrary/sweet-citadel/ground-v6/map2/canvas.png')
CONCEPT = P('Assets/ArtLibrary/sweet-citadel/full-map-v5/map2/sc-v5-M2-overview-4.png')
DATA = P('Tools/data/sweet-citadel-v5/map2')
SIZES = json.load(open(P('Tools/data/sweet-citadel1/prop-sizes.json')))['props']
CASTLE_DIR = P('Assets/ArtLibrary/sweet-citadel/castle-v4')
TILES = P('Assets/Resources/Sprites/village/tiles')
PROPS_DIR = P('Assets/Resources/Sprites/village/props')
OUT_JSON = P('Assets/Resources/Data/maps/sweet-citadel2-props.json')
MAP_CS = P('Assets/Scripts/Maps/SweetCitadel2Map.cs')
OUT_DIR = os.path.join(DATA, 'game')
W, H, T = 96, 96, 64
ARRIVAL = (3, 65)                       # from map 1: the road through the west lane pad
WEST_LANE = range(62, 69)               # blue pad on the west edge (measured: x 0 fully blue rows 62-68)
EAST_PAD = range(34, 38)                # the checker portal pad on the east edge (rows 34-37, blue frame rows 33 / 38): unlinked
HUD_ROWS = range(93, 96)
BOSS = (47, 26)                         # Duchess Marzipan on the flower medallion
VERGE = 2                               # walkable grass verge along the painted roads / fields / plazas (tiles)
BLOCKING_WORDS = ('CottonTree', 'Lollipop', 'CandyCane', 'CandyLamp', 'CookieRockLarge')
MONSTERS = {'MacaronHopper': 'sweetMacaronHopper', 'SugarKnight': 'sweetSugarKnight', 'RoyalCakeGolem': 'sweetRoyalCakeGolem'}


def classify(px):
    """Per tile: r road / checker paving, d dirt field, p pink plaza / pad, b blue lane / ring, g grass (majority of the 64 x 64 pixels)."""
    R, G, B = px[..., 0], px[..., 1], px[..., 2]
    blue = (B > R + 25) & (B > G)
    grass = (G > R + 8) & ~blue
    pink = (R > 200) & (R - G > 45) & (B > 140)
    dirt = (R > 200) & (B < 125) & (R - G < 70) & ~grass
    road = (R > 190) & (B >= 125) & (R - G <= 45) & ~pink & ~blue
    f = [m.reshape(H, T, W, T).mean(axis=(1, 3)) for m in (road, dirt, pink, blue, grass)]
    return np.array(list('rdpbg'))[np.argmax(np.stack(f), axis=0)]


def inside(poly, x, y):
    c = False
    for (ax, ay), (bx, by) in zip(poly, poly[1:] + poly[:1]):
        if (ay > y) != (by > y) and x < ax + (y - ay) * (bx - ax) / (by - ay): c = not c
    return c


def largest_box(ok, min_side=4):
    """Largest axis-aligned box of True tiles (x0, y0, x1, y1 inclusive)."""
    best, box = 0, None
    ys = [y for y in range(H) if ok[y].any()]
    for y0 in ys:
        run = np.ones(W, bool)
        for y1 in range(y0, H):
            run &= ok[y1]
            if not run.any(): break
            x = 0
            while x < W:
                if run[x]:
                    x0 = x
                    while x < W and run[x]: x += 1
                    a = (x - x0) * (y1 - y0 + 1)
                    if a > best and min(x - x0, y1 - y0 + 1) >= min_side: best, box = a, (x0, y0, x - 1, y1)
                x += 1
    return box


def castle_layout(plan):
    """castle-v4 meta + the placement of the plan (uniform scale, picture top-left in tiles)."""
    meta = json.load(open(os.path.join(CASTLE_DIR, 'castle-meta.json')))
    c = plan['castle']
    w_px, h_px = meta['sizePx']
    k = c['widthTiles'] * T / w_px
    st = meta['stairsTrapezoidPx']
    stairs_cx = (st['bottom'][0] + st['bottom'][1]) / 2
    left = c['centerX'] - stairs_cx * k / T
    top = c['top']
    meta['recommendedScale'] = k
    meta['placementMap2LocalTiles'] = dict(left=left, top=top, right=left + w_px * k / T, bottom=top + h_px * k / T,
                                           baselineTileY=top + meta['baselineY'] * k / T)
    return meta


def castle_collision(rows, meta):
    """Solid: every tile above the castle top and, per column, every tile whose centre lies above the lowest opaque castle pixel of that column
    (walls, towers, rail posts); the stair run stays open down to the plaza. Returns the hook entry and the tiles the picture covers."""
    pl, k = meta['placementMap2LocalTiles'], float(meta['recommendedScale'])
    full = Image.open(os.path.join(CASTLE_DIR, 'castle-full.png')).convert('RGBA')
    tile_px = T / k
    alpha = np.asarray(full)[..., 3] > 128
    mask = np.zeros((H, W), bool)
    for y in range(H):
        for x in range(W):
            sx0, sx1 = (x - pl['left']) * tile_px, (x + 1 - pl['left']) * tile_px
            sy0, sy1 = (y - pl['top']) * tile_px, (y + 1 - pl['top']) * tile_px
            a = alpha[max(0, int(sy0)):max(0, int(sy1)), max(0, int(sx0)):max(0, int(sx1))]
            mask[y, x] = a.size > 0 and a.mean() > 0.25
    st = meta['stairsTrapezoidPx']
    stairs = set()
    for y in range(H):
        for x in range(W):
            cx, cy = (x + 0.5 - pl['left']) * tile_px, (y + 0.5 - pl['top']) * tile_px
            if st['top'][2] - tile_px * 0.5 <= cy <= st['bottom'][2]:
                f = min(1, max(0, (cy - st['top'][2]) / (st['bottom'][2] - st['top'][2])))
                lo = st['top'][0] + (st['bottom'][0] - st['top'][0]) * f
                hi = st['top'][1] + (st['bottom'][1] - st['top'][1]) * f
                if lo + tile_px * 0.3 <= cx <= hi - tile_px * 0.3: stairs.add((x, y))
    cols = {x for x, _ in stairs if sum(1 for xx, _ in stairs if xx == x) >= 2}
    stairs = {(x, y) for x, y in stairs if x in cols}
    for x in cols:
        y0 = min(y for xx, y in stairs if xx == x)
        for y in range(y0, max([y for y in range(H) if mask[y, x]], default=y0) + 1): stairs.add((x, y))
    top_row = int(pl['top'])
    for x in range(W):
        foot = max([y for y in range(H) if mask[y, x] and (x, y) not in stairs], default=-1)
        for y in range(0, max(foot, top_row) + 1):
            if (x, y) not in stairs and (foot >= 0 or y <= top_row): rows[y][x] = 'R'
    for x, y in stairs: rows[y][x] = 'g'
    hook = dict(base='scc2CastleBase', top='scc2CastleTop', x=round((pl['left'] + pl['right']) / 2, 3), y=round(pl['bottom'], 3),
                scale=round(k, 4), sortY=round(pl['baselineTileY'], 3))
    print('castle: x %.2f-%.2f, top %.2f, baseline %.2f, scale %.3f, stair tiles %d' % (pl['left'], pl['right'], pl['top'], pl['baselineTileY'], k, len(stairs)))
    return hook, mask, stairs


def dist_to(mask):
    """Chebyshev distance (tiles) of every tile to the nearest True tile of mask (BFS, 8-neighbourhood)."""
    d = np.full((H, W), 999, int); q = deque()
    for y, x in zip(*np.nonzero(mask)): d[y, x] = 0; q.append((x, y))
    while q:
        x, y = q.popleft()
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                nx, ny = x + dx, y + dy
                if 0 <= nx < W and 0 <= ny < H and d[ny, nx] > d[y, x] + 1: d[ny, nx] = d[y, x] + 1; q.append((nx, ny))
    return d


def mass_tiles(plan, cls, ground_dist):
    """Tiles of the tree / hedge masses (lead 16/12: the open grass must not be free-walk, "đi thẳng lên cái là xong map"): every grass tile farther than
    VERGE from the painted roads / fields / plazas, except the "open" areas (reward garden interior, the light-green clearings); plus the "anyGround"
    stray painted patches the concept covers with trees. The player has to follow the roads through the fields."""
    m = (cls == 'g') & (ground_dist > VERGE)
    for o in plan.get('open', []):
        for y in range(H):
            for x in range(W):
                if inside(o['poly'], x + 0.5, y + 0.5) and cls[y, x] in 'gb': m[y, x] = False
    for hd in plan.get('hedges', []):              # route control: grass solid even on a verge
        for y in range(H):
            for x in range(W):
                if inside(hd['poly'], x + 0.5, y + 0.5) and cls[y, x] == 'g': m[y, x] = True
    for ms in plan['masses']:
        for y in range(H):
            for x in range(W):
                if ms.get('anyGround') and inside(ms['poly'], x + 0.5, y + 0.5): m[y, x] = True
    return m


def fill_masses(mass, walk, taken_feet, rng, zones_hint):
    """V5.1 "Open Landscape" dressing of the solid grass (user 16/12 "mật độ cây cối đang nhiều quá", ChatGPT
    docs/reference/art-direction/sweet-citadel-map/concept-match/v5-map2-density-chatgpt.txt). Collision and decoration are separate:
    - the barrier is ONE low hedge row on the first solid row next to walkable ground (scpLeafyBush 0.75-0.9, one per tile, y-sorted), every other
      long straight stretch a candy fence instead (horizontal scpCandyFenceH, vertical scpCandyFenceV);
    - a few clumps of 2-3 cotton trees + low bushes in the big solid pockets (corners / dividers), 2+ tiles off the walkable verge, never near a field;
    - a light tree row along the map border; the rest of each pocket is open painted grass (it is enclosed by the hedge row, so no invisible wall)."""
    d = dist_to(walk)
    trees, bushes, fences = [], [], []
    feet = list(taken_feet)
    kinds = ['scpCottonTreeLargePink', 'scpCottonTreeLargeLilac', 'scpCottonTreeLargePink', 'scpCottonTreeSmallPink', 'scpCottonTreeSmallLilac']
    near_field = np.zeros((H, W), bool)
    for x0, y0, x1, y1 in zones_hint: near_field[max(0, y0 - 5):y1 + 6, max(0, x0 - 5):x1 + 6] = True

    def tree_ok(x, y, gap):
        fx, fy = x + 0.5, y + 1.0
        return mass[y, x] and not near_field[y, x] and not any((fx - a) ** 2 + ((fy - b) * 1.3) ** 2 < gap ** 2 for a, b in feet)

    def plant(x, y):
        trees.append(dict(type=kinds[rng.randrange(len(kinds))], x=x, y=y)); feet.append((x + 0.5, y + 1.0))

    border = [(x, y) for y in range(1, 93) for x in range(W) if mass[y, x] and min(x, W - 1 - x, y, 92 - y) <= 2 and d[y, x] >= 2]
    rng.shuffle(border)
    for x, y in border:
        if tree_ok(x, y, 7.5): plant(x, y)
    deep = [(x, y) for y in range(3, 92) for x in range(3, W - 3) if mass[y, x] and d[y, x] >= 4 and min(x, W - 1 - x, y, 92 - y) > 2]
    rng.shuffle(deep)
    centres = []
    for x, y in deep:                             # clump centres 18+ tiles apart, 2-3 trees 2-3 tiles apart + low bushes
        if any((x - cx) ** 2 + (y - cy) ** 2 < 18 ** 2 for cx, cy in centres) or not tree_ok(x, y, 7): continue
        centres.append((x, y)); plant(x, y)
        want = rng.randint(1, 2)
        for _ in range(16):
            if want == 0: break
            tx, ty = x + rng.choice((-3, -2, 2, 3)), y + rng.randint(-1, 1)
            if 0 <= tx < W and 0 <= ty < 92 and d[ty, tx] >= 2 and tree_ok(tx, ty, 2.4): plant(tx, ty); want -= 1
        for _ in range(4):
            bx, by = x + rng.uniform(-3.5, 3.5), y + rng.uniform(0.2, 1.6)
            bushes.append(dict(type=rng.choice(['scpLeafyBush', 'scpClump06', 'scpFlowerBushPink']), x=round(bx + 0.5, 2), y=round(by + 0.9, 2),
                               scale=round(rng.uniform(0.65, 0.75), 2), flip=rng.random() < 0.5, sortY=round(by + 0.9, 2)))
    # the barrier row: d == 1 solid tiles; straight runs alternate candy fence / hedge
    edge = mass & (d == 1)
    edge[93:] = False
    used = np.zeros((H, W), bool)
    for y in range(H):                            # horizontal runs (walkable directly north or south)
        x = 0
        while x < W:
            if edge[y, x] and ((y > 0 and walk[y - 1, x]) or (y + 1 < H and walk[y + 1, x])):
                x0 = x
                while x < W and edge[y, x] and ((y > 0 and walk[y - 1, x]) or (y + 1 < H and walk[y + 1, x])): x += 1
                run = x - x0
                k = x0 + 2
                while k + 4 <= x0 + run - 1:      # fence 4 tiles, then 6+ tiles of hedge
                    fences.append(dict(type='scpCandyFenceH', x=k + 2.0, y=y + 0.95, sortY=y + 0.95, scale=1.0))
                    used[y, k:k + 4] = True
                    k += 10
            else:
                x += 1
    for x in range(W):                            # vertical runs (walkable directly west or east)
        y = 0
        while y < H:
            if edge[y, x] and not used[y, x] and ((x > 0 and walk[y, x - 1]) or (x + 1 < W and walk[y, x + 1])):
                y0 = y
                while y < H and edge[y, x] and not used[y, x] and ((x > 0 and walk[y, x - 1]) or (x + 1 < W and walk[y, x + 1])): y += 1
                k = y0 + 2
                while k + 5 <= y:
                    fences.append(dict(type='scpCandyFenceV', x=x + 0.5, y=k + 4.6, sortY=k + 4.6, scale=1.0))
                    used[k:k + 5, x] = True
                    k += 12
            else:
                y += 1
    hedge = ['scpLeafyBush']    # green only: flowers in a barrier read as decoration (ChatGPT V5.1 P0-01)
    for y in range(H):
        for x in range(W):
            if not edge[y, x] or used[y, x]: continue
            if any(abs(t['x'] - x) < 1 and t['y'] == y for t in trees): continue
            bushes.append(dict(type=hedge[rng.randrange(len(hedge))], x=round(x + 0.5 + rng.uniform(-0.08, 0.08), 2), y=round(y + 0.95, 2),
                               scale=round(rng.uniform(0.85, 0.95), 2), flip=rng.random() < 0.5, sortY=round(y + 0.95, 2)))
            # 16/12 user: "tui thich bản 5.1 hơn bản 5.2 làm mấy cái cỏ màu tối quá làm xấu cả map": V5.2's 0.85 darkening and the doubled
            # half-tile-offset row (a dark green wall) are dropped; the hedge is one natural-colour row again like V5.1
    return trees, bushes + fences


def meadow_flowers(cls, solid, ground_dist, zones_box, taken, castle_mask):
    """Flowers where the overview paints them on the open meadows (pink / yellow / white share of each tile), never on roads / fields / plazas."""
    c = Image.open(CONCEPT).convert('RGB').resize((W * 16, H * 16), Image.LANCZOS)
    a = np.asarray(c).astype(int); R, G, B = a[..., 0], a[..., 1], a[..., 2]
    masks = dict(pink=(R > 200) & (G < 190) & (B > 150) & (R - G > 40), yellow=(R > 215) & (G > 190) & (B < 110), white=(R > 228) & (G > 222) & (B > 212))
    f = {k: m.reshape(H, 16, W, 16).mean(axis=(1, 3)) for k, m in masks.items()}
    bush = dict(pink='scpFlowerBushPink', yellow='scpFlowerBushYellow', white='scpBushWhiteFlower')
    small = dict(pink=['scpFlowerSmallPink', 'scpFlowerPatchPink'], yellow=['scpFlowerSmallYellow'], white=['scpFlowerSmallWhite', 'scpFlowerPatchWhite'])
    out = []
    for y in range(1, 92):
        for x in range(1, W - 1):
            if cls[y, x] != 'g' or solid[y, x] or ground_dist[y, x] < 1 or castle_mask[max(0, y - 1):y + 2, x].any(): continue   # never on the castle stairs
            if any(x0 - 1 <= x <= x1 + 1 and y0 - 1 <= y <= y1 + 1 for x0, y0, x1, y1 in zones_box): continue
            fl = {k: f[k][y, x] for k in f}
            score = sum(fl.values())
            if score < 0.1: continue
            h = (x * 73856093 ^ y * 19349663) & 0xffff
            fx, fy = x + 0.5 + ((h & 255) / 255 - 0.5) * 0.6, y + 0.9 + (((h >> 8) & 255) / 255 - 0.5) * 0.4
            if any(abs(fx - tx) < 1.0 and abs(fy - ty) < 0.9 for tx, ty in taken): continue
            colour = max(fl, key=fl.get)
            if score >= 0.35 and ground_dist[y, x] >= 2:
                t, s = bush[colour], 0.9 + (h % 5) * 0.05
            else:
                t, s = small[colour][h % len(small[colour])], 0.8 + (h % 5) * 0.05
            out.append(dict(type=t, x=round(fx, 2), y=round(fy, 2), scale=round(s, 2), flip=bool(h & 1)))
            taken.append((fx, fy))
    return out


def flood(solid, start):
    seen = np.zeros_like(solid); q = deque([start]); seen[start[1], start[0]] = True
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < W and 0 <= ny < H and not seen[ny, nx] and not solid[ny, nx]: seen[ny, nx] = True; q.append((nx, ny))
    return seen


def path_len(solid, a, b, want_path=False):
    dist = {a: 0}; prev = {}; q = deque([a])
    while q:
        p = q.popleft()
        if p == b:
            if not want_path: return dist[p]
            path = [p]
            while path[-1] in prev: path.append(prev[path[-1]])
            return path[::-1]
        x, y = p
        for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= n[0] < W and 0 <= n[1] < H and not solid[n[1], n[0]] and n not in dist: dist[n] = dist[p] + 1; prev[n] = p; q.append(n)
    return -1


def sprite_at(comp, path, x, y, w_t, h_t, s, flip, k, tint=1.0):
    sp = Image.open(path).convert('RGBA')
    if tint < 1:
        r, g, b, a = sp.split(); sp = Image.merge('RGBA', [c.point(lambda v: int(v * tint)) for c in (r, g, b)] + [a])
    sp = sp.resize((max(1, round(w_t * k * s)), max(1, round(h_t * k * s))), Image.LANCZOS)
    if flip: sp = sp.transpose(Image.FLIP_LEFT_RIGHT)
    comp.alpha_composite(sp, (round(x * k - sp.width / 2), round(y * k - sp.height)))


def main():
    check = '--check' in sys.argv
    os.makedirs(OUT_DIR, exist_ok=True)
    rng = random.Random(9616)
    plan = json.load(open(os.path.join(DATA, 'placement.json')))
    layout = json.load(open(os.path.join(DATA, 'layout.json')))
    def load_patched(path):
        im = Image.open(path).convert('RGB')
        assert im.size == (W * T, H * T), im.size
        for gp in plan.get('groundPatches', []):  # clone-patch painted blemishes from clean neighbouring ground (feathered); the canvas file stays as painted
            x0, y0, x1, y1 = (int(v * T) for v in gp['rect']); dx, dy = (int(v * T) for v in gp['from']); f = 14
            m = Image.new('L', (x1 - x0, y1 - y0), 0); m.paste(255, (f, f, x1 - x0 - f, y1 - y0 - f)); m = m.filter(ImageFilter.GaussianBlur(f / 2))
            im.paste(im.crop((x0 + dx, y0 + dy, x1 + dx, y1 + dy)), (x0, y0), m)
        return im
    img = load_patched(CANVAS)
    # collision + fields are classified from the V5.1 canvas ONLY (its colour thresholds); the V6 style repaint (palette V2.0) is picture only,
    # so restyling the ground can never move a wall, field or road (16/12/2026)
    cls = classify(np.asarray(img).astype(int))
    if os.path.exists(STYLE_CANVAS) and '--v5-ground' not in sys.argv:
        img = load_patched(STYLE_CANVAS)
        print('ground picture: V6 style canvas', os.path.relpath(STYLE_CANVAS, REPO))
    ground = np.isin(cls, list('rdpb'))           # painted walk surfaces other than grass
    ground_dist = dist_to(ground)

    rows = [['g'] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            if x in (0, W - 1) or y == 0 or y in HUD_ROWS: rows[y][x] = 'R'
    for y in WEST_LANE: rows[y][0] = 'g'
    meta = castle_layout(plan)
    hook, castle_mask, stairs = castle_collision(rows, meta)

    mass = mass_tiles(plan, cls, ground_dist) & ~castle_mask
    hedge = np.zeros((H, W), bool)
    for hd in plan.get('hedges', []):
        for y in range(H):
            for x in range(W): hedge[y, x] = inside(hd['poly'], x + 0.5, y + 0.5)
    for x in range(W):                            # deep mass tops with walkable ground just north: open 2 crown-only rows (walk behind, rule 11);
        for y in range(1, H - 6):                 # never in a route hedge, only where 4+ solid rows stay below (no new shortcut through a thin hedge)
            if mass[y, x] and not mass[y - 1, x] and rows[y - 1][x] == 'g' and mass[y:y + 6, x].all() and not hedge[y:y + 2, x].any():
                for yy in (y, y + 1):
                    if rows[yy][x] == 'g': rows[yy][x] = 'o'
    for y in range(H):
        for x in range(W):
            if mass[y, x] and rows[y][x] == 'g': rows[y][x] = 'R'
            elif rows[y][x] == 'o': rows[y][x] = 'g'

    props, decor = [], []
    for grp in plan['props']:
        for fx, fy in grp['feet']:
            props.append(dict(type=grp['type'], x=int(fx), y=int(fy - 0.01)))
    for grp in plan['pillars']:
        s = grp['scale']
        for fx, fy in grp['feet']:
            decor.append(dict(type=grp['type'], x=fx, y=fy, sortY=fy, scale=s))
            for tx in range(int(fx - 0.55 * s * 2), int(fx + 0.55 * s * 2) + 1): rows[int(fy - 0.01)][tx] = 'R'   # feet only
    for fc in plan.get('fences', []):             # candy fences across a side path: visible, solid on their feet row
        fx, fy = fc['feet']; w = SIZES[fc['type']]['tilesW'] * fc['scale']
        decor.append(dict(type=fc['type'], x=fx, y=fy, sortY=fy, scale=fc['scale']))
        for tx in range(int(fx - w / 2), int(fx + w / 2) + 1): rows[int(fy - 0.01)][tx] = 'R'
    g = plan.get('gate')
    if g:                                         # the east pad arch: y-sorted on its feet line, feet row solid across its width (the pad itself stays open)
        fx, fy = g['feet']; w = SIZES[g['type']]['tilesW'] * g['scale']
        decor.append(dict(type=g['type'], x=fx, y=fy, sortY=fy, scale=g['scale']))
        for tx in range(int(fx - w / 2 + 0.3), min(W, int(fx + w / 2 - 0.3) + 1)): rows[int(fy - 0.01)][tx] = 'R'
    for a in plan.get('accents', []):            # flat walk-through accents (rest areas, crossroads medallion)
        decor.append(dict(type=a['type'], x=a['x'], y=a['y'], scale=a.get('scale', 1.0), flat=1))
    for p in props:
        assert cls[p['y'], p['x']] in 'gp' or rows[p['y']][p['x']] == 'R', 'prop on a road / field %s' % p   # lamps stand on the plaza corners
    solid_mass = mass & np.array([[c == 'R' for c in row] for row in rows])   # the opened crown rows stay free of trunks / bushes
    walk_now = np.array([[c == 'g' for c in row] for row in rows])
    lay_fields = json.load(open(os.path.join(DATA, 'fields-from-art.json')))['fields']
    hint = [tuple(int(v) for v in f['rect']) for f in lay_fields]
    trees, carpet = fill_masses(solid_mass, walk_now, [(p['x'] + 0.5, p['y'] + 1) for p in props], rng, hint)
    props += trees
    decor += carpet

    # flood fill from the arrival (rows + 1-tile feet of the blocking props)
    solid = np.array([[c != 'g' for c in row] for row in rows])
    for p in props: solid[p['y'], p['x']] = True
    seen = flood(solid, ARRIVAL)
    cut = [(x, y) for y in range(H) for x in range(W) if not solid[y, x] and not seen[y, x]]
    for x, y in cut: rows[y][x] = 'R'; solid[y, x] = True
    walk = int(seen.sum())
    east = (94, 35)
    checks = dict(westToBoss=path_len(solid, ARRIVAL, BOSS), bossToEastPad=path_len(solid, BOSS, east), castleDoor=path_len(solid, BOSS, (48, 14)))
    for k, v in checks.items(): assert v > 0, k
    route = path_len(solid, ARRIVAL, BOSS, True)
    arts = json.load(open(os.path.join(DATA, 'fields-from-art.json')))['fields']
    crossed = [f['id'] for f in arts if any(inside(f['polygon'], x + 0.5, y + 0.5) for x, y in route)]
    checks['westToBossFields'] = crossed
    for t in [BOSS, east, (48, 14), (81, 18), (60, 92), (60, 46), (22, 52)]:
        assert seen[t[1], t[0]], 'unreachable %s' % (t,)
    for y in range(H):                            # roads / plazas / fields never solid by props or masses (rule 1)
        for x in range(W):
            if ground[y, x] and solid[y, x] and not castle_mask[y, x] and 0 < x < W - 1 and 16 < y < 93 and (x, y) not in [(p['x'], p['y']) for p in props]:
                if any(abs(d['x'] - x - 0.5) < 1.5 and abs(d['y'] - y - 1) < 1.2 for d in decor if 'sortY' in d): continue   # pillar feet on a rim
                print('PROBLEM solid painted ground', x, y, cls[y, x])

    # fields: the largest open box inside each painted dirt patch (F5B: two lobes -> two boxes)
    lay = {f['id']: f for f in layout['fields']}
    zones = []
    for f in json.load(open(os.path.join(DATA, 'fields-from-art.json')))['fields']:
        ok = np.array([[inside(f['polygon'], x + 0.5, y + 0.5) and seen[y, x] and cls[y, x] in 'dr' for x in range(W)] for y in range(H)])
        for d in decor:
            if 'sortY' in d: ok[max(0, int(d['y']) - 1):int(d['y']) + 1, max(0, int(d['x']) - 1):int(d['x']) + 2] = False
        n, lobes = lay[f['id']]['count'], 2 if f['id'] == 'F5B' else 1
        for i in range(lobes):
            x0, y0, x1, y1 = largest_box(ok)
            ok[y0:y1 + 1, x0:x1 + 1] = False
            ok[max(0, y0 - 1):y1 + 2, max(0, x0 - 1):x1 + 2] = False
            c = n // lobes + (n % lobes if i == 0 else 0)
            zones.append(dict(type=MONSTERS[f['monster']], field=f['id'] + ('' if lobes == 1 else '-%d' % (i + 1)), lv=f['lv'], count=c,
                              x=x0, y=y0, w=x1 - x0 + 1, h=y1 - y0 + 1))
    for z in zones:
        assert z['w'] * z['h'] >= 2 * z['count'], z
        assert (z['x'] - ARRIVAL[0]) ** 2 + (z['y'] - ARRIVAL[1]) ** 2 >= 25, z
    boxes = [(z['x'], z['y'], z['x'] + z['w'] - 1, z['y'] + z['h'] - 1) for z in zones]
    taken = [(d['x'], d['y']) for d in decor] + [(p['x'] + 0.5, p['y'] + 1) for p in props]
    decor += meadow_flowers(cls, solid, ground_dist, boxes, taken, castle_mask)
    # world-building clusters (16/12/2026): prop feet, field rims, storytelling corners; render-only, walk-through (Tools/sweet_citadel2_world_building.py)
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import sweet_citadel2_world_building as wb
    decor = wb.cluster_flowers(decor, W, H)
    extra = wb.build(cls, solid, ground_dist, boxes, taken, castle_mask, props, W, H)
    # extra += wb.road_edge_crumbs(CANVAS, W, H, taken)   # OFF (16/12 A/B): the candy crumbs read as dropped loot on the fields; the road edge needs a repaint
    print('world-building decor', len(extra))
    decor += extra
    for d in decor:   # fields stay clear of decor (render-only pieces inside a zone box would sit under the monsters)
        assert d.get('flat') or not any(x0 <= d['x'] < x1 + 1 and y0 <= d['y'] < y1 + 1 for x0, y0, x1, y1 in boxes), d   # flat decals (road-edge crumbs) may lie under monsters
    # V5.1 density report: counts by kind and the share of painted grass left open (not under a bush / hedge / fence / tree crown)
    kinds = {'trees': [p for p in props if 'CottonTree' in p['type']]}
    kinds['hedgeBushes'] = [x for x in decor if 'sortY' in x and x['type'] in ('scpLeafyBush', 'scpClump06', 'scpClump05', 'scpFlowerBushPink', 'scpBushPinkFlower', 'scpBushWhiteFlower')]
    kinds['fences'] = [x for x in decor if 'Fence' in x['type']]
    kinds['meadowFlowers'] = [x for x in decor if 'sortY' not in x]
    cover = np.zeros((H, W), np.uint8)            # 1 bush / fence, 2 tree crown
    for x in kinds['hedgeBushes']: cover[min(H - 1, int(x['y'] - 0.01)), min(W - 1, int(x['x']))] = 1
    for x in kinds['fences']:
        if x['type'] == 'scpCandyFenceH': cover[int(x['y'] - 0.01), int(x['x'] - 2):int(x['x'] + 2)] = 1
        else: cover[int(x['y'] - 4.6):int(x['y']), int(x['x'])] = 1
    for t in kinds['trees']:
        r = 2 if 'Large' in t['type'] else 1
        cover[max(0, t['y'] - 2 * r - 1):t['y'] + 1, max(0, t['x'] - r):t['x'] + r + 1] = 2
    grass = (cls == 'g') & ~castle_mask
    grass[93:] = False
    def open_share(x0, y0, x1, y1):
        g = grass[y0:y1, x0:x1]
        return round(100.0 * float((g & (cover[y0:y1, x0:x1] == 0)).sum()) / max(1, g.sum()), 1)
    density = dict(counts={k: len(v) for k, v in kinds.items()}, decorTotal=len(decor), blockingProps=len(props),
                   openGrassPct=open_share(0, 0, W, 93), bushPct=round(100.0 * float((grass & (cover == 1)).sum()) / grass.sum(), 1),
                   treePct=round(100.0 * float((grass & (cover == 2)).sum()) / grass.sum(), 1),
                   areas={'bossPlazaCastle': open_share(24, 14, 72, 40), 'rewardGarden': open_share(74, 9, 94, 25), 'golemFieldsW': open_share(0, 4, 30, 50),
                          'macaronS': open_share(0, 60, 44, 93), 'knightFields': open_share(40, 58, 90, 93), 'mainRoadCorridor': open_share(10, 40, 70, 60),
                          'restClearings': open_share(48, 86, 70, 93)})
    print('density', json.dumps(density))
    checks['density'] = density
    print('walkable (reachable from the arrival):', walk, '| closed unreachable:', len(cut), '| blocking props', len(props), '| decor', len(decor), '| checks', checks)
    for z in zones: print('zone', z)

    # previews: collision overlay (16 px / tile), composite with every sprite at 32 px / tile, side by side with the overview
    small = img.resize((W * 16, H * 16), Image.LANCZOS).convert('RGBA')
    ov = Image.new('RGBA', small.size); d = ImageDraw.Draw(ov)
    for y in range(H):
        for x in range(W):
            box = [x * 16, y * 16, x * 16 + 15, y * 16 + 15]
            if rows[y][x] == 'R': d.rectangle(box, fill=(230, 30, 30, 110))
    for p in props: d.rectangle([p['x'] * 16, p['y'] * 16, p['x'] * 16 + 15, p['y'] * 16 + 15], fill=(200, 0, 220, 170))
    for z in zones: d.rectangle([z['x'] * 16, z['y'] * 16, (z['x'] + z['w']) * 16 - 1, (z['y'] + z['h']) * 16 - 1], outline=(30, 90, 255, 255), width=2)
    for x, y in route: d.rectangle([x * 16 + 5, y * 16 + 5, x * 16 + 10, y * 16 + 10], fill=(255, 255, 0, 255))
    for x, y in [ARRIVAL, BOSS, east]: d.ellipse([x * 16, y * 16, x * 16 + 15, y * 16 + 15], fill=(0, 255, 255, 255))
    Image.alpha_composite(small, ov).convert('RGB').save(os.path.join(OUT_DIR, 'collision-overlay.png'))
    K = 32
    comp = img.resize((W * K, H * K), Image.LANCZOS).convert('RGBA')
    items = [(-1 if 'sortY' not in dd else dd['sortY'], dd['x'], dd['y'], dd['type'], dd.get('scale', 1), dd.get('flip'), dd.get('tint', 1.0)) for dd in decor]
    items += [(p['y'] + 1, p['x'] + 0.5, p['y'] + 1, p['type'], 1, False, 1.0) for p in props]
    items += [(hook['sortY'], hook['x'], hook['y'], 'CASTLE', hook['scale'], False, 1.0)]
    mon = []
    for z in zones:
        r2 = random.Random(z['x'] * 100 + z['y'])
        for i in range(z['count']): mon.append((z['x'] + r2.uniform(0.5, z['w'] - 0.5), z['y'] + r2.uniform(1, z['h'])))
    for key, x, y, t, s, flip, tint in sorted(items, key=lambda i: i[0]):
        if t == 'CASTLE':
            full = Image.open(os.path.join(CASTLE_DIR, 'castle-full.png'))
            sprite_at(comp, os.path.join(CASTLE_DIR, 'castle-full.png'), x, y, full.width * s / T, full.height * s / T, 1, False, K); continue
        path = os.path.join(PROPS_DIR, t + '.png')
        sz = SIZES.get(t)
        if sz: sprite_at(comp, path, x, y, sz['tilesW'], sz['tilesH'], s, flip, K, tint)
    dd = ImageDraw.Draw(comp)
    for x, y in mon + [(BOSS[0] + 0.5, BOSS[1] + 1)]: dd.ellipse([x * K - 14, y * K - 34, x * K + 14, y * K], fill=(255, 60, 60, 230), outline=(80, 0, 0))
    comp = comp.convert('RGB')
    os.makedirs(P('plans/reports/sweet-citadel2-v5'), exist_ok=True)
    comp.save(P('plans/reports/sweet-citadel2-v5/full-map-ingame.png'))   # 3072 px, game y-sort order (red dots = monster spawns)
    comp.resize((W * 16, H * 16), Image.LANCZOS).save(os.path.join(OUT_DIR, 'composite-preview.jpg'), quality=90)
    side = Image.new('RGB', (W * 16 * 2 + 16, H * 16), (40, 40, 40))
    side.paste(comp.resize((W * 16, H * 16), Image.LANCZOS), (0, 0))
    side.paste(Image.open(CONCEPT).convert('RGB').resize((W * 16, H * 16), Image.LANCZOS), (W * 16 + 16, 0))
    side.save(os.path.join(OUT_DIR, 'side-by-side-vs-overview.jpg'), quality=88)
    json.dump(dict(walkable=walk, closed=len(cut), checks=checks, zones=zones, props=len(props), decor=len(decor), castle=hook),
              open(os.path.join(OUT_DIR, 'report.json'), 'w'), indent=1)
    if check: return

    for src, dst in (('castle-base.png', 'scc2CastleBase'), ('castle-top.png', 'scc2CastleTop'), ('pillar.png', 'scc2PinkPillar')):
        shutil.copyfile(os.path.join(CASTLE_DIR, src), os.path.join(PROPS_DIR, dst + '.png'))
    for f in os.listdir(TILES):                   # drop the V4 2 x 4 chunks before writing the 4 x 4 set
        if re.match(r'sweet-citadel2-ground-r\dc\d\.png$', f): os.remove(os.path.join(TILES, f))
    for r in range(4):
        for c in range(4):
            img.crop((c * 1536, r * 1536, (c + 1) * 1536, (r + 1) * 1536)).save(os.path.join(TILES, 'sweet-citadel2-ground-r%dc%d.png' % (r, c)))
    img.resize((W * 3, H * 3), Image.LANCZOS).save(os.path.join(TILES, 'sweet-citadel2-ground-minimap.png'))
    with open(OUT_JSON, 'w', encoding='utf-8', newline='\n') as f:
        f.write('{\n"note": "GENERATED by Tools/build-sweet-citadel2-map.py (V5.0 96 x 96) from Tools/data/sweet-citadel-v5/map2/placement.json. props: blocking MapProp (x, y = foot tile); '
                'decor: render only (x = foot centre, y = foot line, tiles from the top-left; sortY = y-sorted standing piece)",\n')
        f.write('"castleHook": [' + json.dumps(hook) + '],\n')
        f.write('"props": [\n' + ',\n'.join(json.dumps(p) for p in props) + '\n],\n')
        f.write('"decor": [\n' + ',\n'.join(json.dumps(x) for x in decor) + '\n],\n"emitters": []\n}\n')
    src = open(MAP_CS, encoding='utf-8').read()
    body = ''.join('            "%s",\n' % ''.join(r) for r in rows)
    src = re.sub(r'(// BEGIN PAINTED ROWS[^\n]*\n\s*static readonly string\[\] Rows =\n\s*\{\n)(.*?)(\s*\};\n\s*// END PAINTED ROWS)',
                 lambda m: m.group(1) + body.rstrip('\n') + m.group(3), src, flags=re.S)
    open(MAP_CS, 'w', encoding='utf-8', newline='\n').write(src)
    print('wrote chunks, minimap,', OUT_JSON, MAP_CS)


if __name__ == '__main__':
    main()
