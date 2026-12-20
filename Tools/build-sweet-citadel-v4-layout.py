"""Sweet Citadel map 1, layout V4.2 dual map (15/12/2026): ChatGPT master layout made to match the user's concept
(docs/reference/art-direction/sweet-citadel-map/concept-match/user-concept-target.png; spec text in
concept-match/v4-master-layout-chatgpt.txt). Everything here is ChatGPT's table, typed in as data.

Outputs (Tools/data/sweet-citadel-v4/):
  rows.txt            96 lines x 120 chars: g walkable, R solid, w chocolate river (same format as the V3 rows.txt)
  layout.json         V3-compatible keys (spawn, gates, bridges, roads, riverQuarterRows, fields, boss...) + V4 polygons
  material.png        120x96 material index per tile (debug)
  guide-16.png        1920x1536 colour blockout with labels (sent to ChatGPT as the master layout)
  guide-64.png        7680x6144 colour blockout at game scale, no labels (windows for painting are cut from it)

Rects in ChatGPT's table are half-open (x1,y1 inclusive, x2,y2 exclusive); polygons / polylines are in tile corners.
Usage: python Tools/build-sweet-citadel-v4-layout.py
"""
import json
import math
import os
from collections import deque

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, 'Tools/data/sweet-citadel-v4')
W, H = 120, 96

# ---- ChatGPT Master Layout V4.0 -------------------------------------------------------------------------------
RIVER = [(66, 0), (66, 8), (63, 15), (57, 21), (57, 30), (54, 34), (47, 38), (42, 43), (42, 51), (40, 54), (33, 59),
         (27, 65), (27, 74), (24, 78), (16, 82), (10, 88), (8, 96)]
RIVER_HALF, BANK = 3.0, 1.0                     # bed 6 tiles, biscuit bank 1 tile each side
BRIDGES = {'B1': (21, 68, 33, 72), 'B2': (36, 46, 48, 50), 'B3': (51, 24, 63, 28)}
ROADS = [  # (id, width, material, polyline)
    ('R01', 4, 'brick', [(43, 93), (43, 86), (46, 86), (46, 82), (47, 78), (47, 70), (53, 62), (58, 54), (58, 48),
                         (56, 46), (55, 42), (57, 38), (62, 36), (65, 33), (69, 26), (63, 26)]),  # V4.2: ends in map 1; bent west around the tea court chairs
    ('R02', 4, 'brick', [(19, 70), (21, 70), (33, 70), (40, 70), (47, 70)]),
    ('R03', 4, 'brick', [(21, 70), (20, 60), (22, 55), (30, 50), (36, 48), (48, 48), (58, 48)]),
    ('R04', 4, 'brick', [(36, 48), (35, 38), (42, 30), (49, 26), (51, 26), (63, 26), (69, 26)]),       # V4.2 map 1 part
    ('R04b', 4, 'brick', [(75, 26), (79, 28), (75, 38), (84, 38), (92, 38)]),                       # V4.2 map 2 part
    ('R20', 4, 'brick', [(92, 38), (99, 36)]),
    ('R05', 5, 'brick', [(92, 38), (105, 39), (113, 40), (120, 40)]),     # V4.1
    ('R06', 3, 'dirt', [(47, 78), (51, 81), (57, 81)]),
    ('R07', 3, 'dirt', [(30, 50), (26, 50)]),
    ('R08', 3, 'dirt', [(84, 70), (86, 64)]),                                              # V4.2 (map 2, to F4)
    ('R19', 3, 'dirt', [(117, 55), (114, 55)]),                                            # V4.2 to F5
    ('R09', 3, 'dirt', [(49, 26), (47, 22), (42, 22)]),
    ('R10', 3, 'dirt', [(79, 28), (78, 25), (78, 22)]),
    ('R11', 3, 'brick', [(35, 38), (27, 40), (18, 40), (18, 37)]),
    ('R12', 3, 'brick', [(43, 85), (38, 86), (37.5, 83)]),
    ('R13', 3, 'brick', [(58, 48), (59, 47)]),                            # V4.2
    # V4.1 additions (fill the empty south-east / north-west / west)
    ('R14', 4, 'brick', [(53, 62), (62, 67), (68, 70), (72, 70), (76, 70), (84, 70), (96, 73), (106, 70), (117, 63), (117, 48), (115, 40)]),  # V4.2
    ('R15', 3, 'brick', [(42, 30), (30, 29), (18, 26), (12, 20), (12, 10), (20, 6), (35, 6), (46, 8), (47, 15), (47, 22)]),
    ('R16', 3, 'brick', [(12, 39), (7, 40), (7, 51), (10, 59), (20, 60)]),
    ('R17', 3, 'brick', [(12, 20), (8, 27), (8, 33), (7, 40)]),
    ('R18', 3, 'brick', [(96, 73), (95, 82), (86, 86), (77, 84), (75, 76), (72, 70)]),
]
GARDENS = {  # V4.1 themed decoration zones (grass, dense sprite clusters; not collision)
    'D01 Cotton Candy Forest': [(2, 2), (10, 2), (10, 16), (6, 20), (2, 16)],
    'D02 Lollipop Garden': [(16, 10), (23, 9), (24, 18), (20, 23), (16, 20)],
    'D03 Strawberry Flower Garden': [(1, 31), (5, 34), (5, 49), (2, 54), (0, 48)],
    'D04 Candy Wonderland': [(79, 75), (93, 75), (92, 81), (86, 84), (79, 81)],
    'D05 Caramel Garden': [(100, 76), (113, 73), (118, 80), (117, 90), (104, 91), (99, 85)],
    'D06 Royal Candy Grove': [(99, 62), (105, 62), (107, 65), (104, 68), (98, 66)],              # V4.2
    'D08 Cotton Candy Garden': [(26, 13), (29, 10), (41, 10), (44, 13), (44, 22), (41, 25), (29, 25), (26, 22)],  # V4.2 old F5
    'D09 Royal Flower Garden': [(80, 41), (94, 41), (96, 45), (94, 49), (82, 49)],              # V4.2 old tea court
    'D07 Southern Flower Garden': [(77, 87), (85, 88), (98, 88), (100, 92), (76, 92)],
}
CHECKER = {  # G01-G06
    'G01': [(50, 49), (57, 41), (65, 38), (69, 38), (70, 43), (69, 51), (63, 55), (53, 54)],   # V4.2
    'G02': [(54, 39), (58, 36), (67, 36), (70, 40), (70, 46), (66, 49), (57, 49), (54, 46)],   # V4.2 tea court in map 1
    'G03': [(32, 77), (42, 77), (42, 83), (32, 83)],
    'G04': [(12, 37), (22, 37), (25, 40), (21, 42), (12, 41)],
    'G06': [(39, 86), (48, 86), (51, 89), (49, 93), (37, 93), (36, 89)],
    'G07': [(111, 38), (114, 35), (120, 35), (120, 45), (114, 45), (111, 42)],   # V4.1 east gate court
}
BOSS_RECT = (85, 12, 113, 36)                   # V4.1 (castle now as wide as the court)                    # G05 pink marble
FIELDS = [  # id, monster, lv, count, polygon
    ('F1', 'Pudding Puff', 19, 6, [(55, 78), (58, 76), (68, 76), (70, 79), (70, 86), (68, 89), (58, 89), (55, 86)]),
    ('F2', 'Gingerbread Guard', 20, 8, [(6, 67), (9, 64), (16, 64), (19, 67), (19, 75), (15, 77), (9, 77), (6, 75)]),
    ('F3', 'Teacup Mimic', 21, 8, [(12, 46), (15, 43), (25, 43), (28, 46), (28, 53), (25, 56), (15, 56), (12, 53)]),
    ('F4', 'Macaron Hopper', 22, 8, [(79, 55), (82, 52), (92, 52), (95, 55), (95, 61), (92, 64), (82, 64), (79, 61)]),
    ('F5', 'Sugar Knight', 23, 10, [(101, 50), (104, 48), (111, 48), (114, 51), (114, 58), (111, 61), (104, 61), (101, 58)]),  # V4.2
    ('F6', 'Royal Cake Golem', 24, 8, [(74, 11), (76, 8), (80, 8), (83, 11), (83, 20), (80, 23), (76, 23), (74, 20)]),
]
BOSS = {'id': 'BOSS', 'monster': 'Duchess Marzipan', 'lv': 25, 'rect': [85, 12, 112, 35], 'spawn': [99, 24]}
CASTLE, CASTLE_DOOR, CASTLE_STAIR = (85, 1, 113, 9), (98, 8, 100, 9), (96, 9, 102, 12)   # V4.1
TEA_RUG_CENTER, TEA_RUG_RECT = (62.5, 42), (55, 38, 70, 46)   # V4.2
TEA_TABLE = (60, 40, 65, 43)
TEA_CHAIRS = [(57, 39, 59, 41), (66, 39, 68, 41), (57, 43, 59, 45), (66, 43, 68, 45)]
BAKERY, BAKERY_DOOR = (13, 31, 21, 37), (16, 36, 19, 37)
CHESS_GARDEN, CHESS_ARCH = (31, 76, 43, 84), (36, 83, 39, 84)
CHESS_STATUES = [(35, 79, 36, 81), (39, 79, 40, 81)]
SUGAR_GATE, GATE_PILLARS = (39, 88, 48, 91), [(39, 88, 41, 91), (46, 88, 48, 91)]
EAST_CANDY_GATE, EAST_PILLARS = (116, 35, 118, 45), []   # V4.2: L13 structure dropped, plain portal
DECALS = {'L11 plaza flower': ((55, 49), 5), 'L12 royal star': ((99, 16), 8)}
SPAWN = (43, 85)
# V4.2 dual map (like Sunshore): master split at x = 72, open-edge portal rows 68-71 (4 wide) both ways
SPLIT_X, LINK_ROWS = 72, (68, 72)
ARRIVAL1, ARRIVAL2 = (68, 70), (75, 70)      # master coords: map 2 -> map 1 lands at (68,70); map 1 -> map 2 at local (3,70)
SOUTH_GATE = (41, 92, 46, 93)
EAST_GATE = (118, 37, 120, 43)
# ---------------------------------------------------------------------------------------------------------------

MAT = {'grass': 0, 'dirt': 1, 'brick': 2, 'checker': 3, 'marble': 4, 'river': 5, 'bank': 6, 'bridge': 7, 'solid': 8, 'stair': 9, 'garden': 10}


def chaikin(pts, n=3, keep_ends=True):
    """Corner-cutting smoothing; long straight segments keep their middle exactly."""
    p = [tuple(map(float, q)) for q in pts]
    for _ in range(n):
        out = [p[0]] if keep_ends else []
        for a, b in zip(p, p[1:]):
            out += [(a[0]*.75+b[0]*.25, a[1]*.75+b[1]*.25), (a[0]*.25+b[0]*.75, a[1]*.25+b[1]*.75)]
        if keep_ends:
            out.append(p[-1])
        p = out
    return p


def seg_dist(px, py, pts):
    """Distance from points (arrays, tile units) to a polyline."""
    d = np.full(px.shape, np.inf)
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        vx, vy = bx-ax, by-ay
        t = np.clip(((px-ax)*vx + (py-ay)*vy) / max(vx*vx+vy*vy, 1e-9), 0, 1)
        d = np.minimum(d, np.hypot(px-(ax+t*vx), py-(ay+t*vy)))
    return d


def poly_mask(poly, s):
    m = Image.new('L', (W*s, H*s), 0)
    ImageDraw.Draw(m).polygon([(x*s, y*s) for x, y in poly], fill=255)
    return np.array(m) > 127


def rect_mask(r, s):
    x0, y0, x1, y1 = r
    m = np.zeros((H*s, W*s), bool)
    m[int(y0*s):int(y1*s), int(x0*s):int(x1*s)] = True
    return m


def stroke_mask(pts, width, s):
    """Thick polyline with round joints and caps (PIL, fast)."""
    img = Image.new('L', (W*s, H*s), 0)
    d = ImageDraw.Draw(img)
    q = [(x*s, y*s) for x, y in pts]
    r = width*s/2
    d.line(q, fill=255, width=max(1, int(round(width*s))))
    for x, y in q:
        d.ellipse((x-r, y-r, x+r, y+r), fill=255)
    return np.array(img) > 127


def materials(s):
    """Material index map at s px per tile. Order = paint order."""
    m = np.full((H*s, W*s), MAT['grass'], np.uint8)
    for poly in GARDENS.values():
        m[poly_mask(chaikin(poly + [poly[0]], 2), s)] = MAT['garden']
    for f in FIELDS:
        m[poly_mask(chaikin(f[4] + [f[4][0]], 2), s)] = MAT['dirt']
    for rid, width, mat, line in ROADS:
        m[stroke_mask(chaikin(line, 3), width, s)] = MAT[mat]
    for poly in CHECKER.values():
        m[poly_mask(chaikin(poly + [poly[0]], 2), s)] = MAT['checker']
    m[rect_mask(BOSS_RECT, s)] = MAT['marble']
    river = chaikin(RIVER, 3)
    m[stroke_mask(river, 2*(RIVER_HALF + BANK), s)] = MAT['bank']
    m[stroke_mask(river, 2*RIVER_HALF, s)] = MAT['river']
    for r in BRIDGES.values():
        m[rect_mask(r, s)] = MAT['bridge']
    for r in [CASTLE, BAKERY] + [TEA_TABLE] + TEA_CHAIRS + CHESS_STATUES + GATE_PILLARS + EAST_PILLARS:
        m[rect_mask(r, s)] = MAT['solid']
    x0, y0, x1, y1 = CHESS_GARDEN
    fence = rect_mask(CHESS_GARDEN, s) & ~rect_mask((x0+1, y0+1, x1-1, y1-1), s) & ~rect_mask(CHESS_ARCH, s)
    m[fence] = MAT['solid']
    for r in [CASTLE_DOOR, BAKERY_DOOR]:
        m[rect_mask(r, s)] = MAT['checker']
    m[rect_mask(CASTLE_STAIR, s)] = MAT['stair']
    return m


def build_rows(m1):
    rows = []
    for y in range(H):
        r = []
        for x in range(W):
            k = m1[y, x]
            r.append('w' if k in (MAT['river'],) else 'R' if k in (MAT['bank'], MAT['solid']) else 'g')
        rows.append(r)
    for y in range(H):                           # outer ring solid, except the east portal
        rows[y][0] = rows[y][W-1] = 'R'
    rows[0] = ['R']*W
    for y in range(EAST_GATE[1], EAST_GATE[3]):
        rows[y][W-1] = 'g'
    for y in range(93, 96):
        rows[y] = ['R']*W
    for y in range(H):                           # split edge: map 1 column 71 / map 2 column 0 solid except the link
        open_ = LINK_ROWS[0] <= y < LINK_ROWS[1]
        rows[y][SPLIT_X-1] = rows[y][SPLIT_X] = 'g' if open_ else 'R'
    for x in range(SOUTH_GATE[0], SOUTH_GATE[2]):    # the south portal row stays open
        rows[92][x] = 'g'
    # castle door tiles open onto the stair, but the castle itself is not enterable: keep the door solid in collision
    for y in range(CASTLE_DOOR[1], CASTLE_DOOR[3]):
        for x in range(CASTLE_DOOR[0], CASTLE_DOOR[2]):
            rows[y][x] = 'R'
    for y in range(BAKERY_DOOR[1], BAKERY_DOOR[3]):
        for x in range(BAKERY_DOOR[0], BAKERY_DOOR[2]):
            rows[y][x] = 'R'
    return rows


def flood(rows, start, x0=0, x1=None):
    x1 = W if x1 is None else x1
    seen = {start}
    q = deque([start])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x+dx, y+dy
            if x0 <= nx < x1 and 0 <= ny < H and (nx, ny) not in seen and rows[ny][nx] == 'g':
                seen.add((nx, ny))
                q.append((nx, ny))
    return seen


def river_quarter_rows(m4):
    """[centre, half] of the river bed per quarter row (V3 format, used by the river mesh / candies)."""
    out = []
    last = None
    for i in range(H*4+1):
        y = min(H*4-1, i)
        xs = np.nonzero(m4[y] == MAT['river'])[0]
        if len(xs) == 0:                         # under a bridge deck: interpolate later
            out.append(None)
            continue
        last = [round((xs[0]+xs[-1]+1)/8, 4), round((xs[-1]-xs[0]+1)/8, 4)]
        out.append(last)
    for i, v in enumerate(out):                  # fill bridge gaps linearly
        if v is None:
            a = next((j for j in range(i, -1, -1) if out[j] is not None), None)
            b = next((j for j in range(i, len(out)) if out[j] is not None), None)
            if a is None or b is None:
                out[i] = out[a if a is not None else b]
            else:
                t = (i-a)/(b-a)
                out[i] = [round(out[a][k]*(1-t)+out[b][k]*t, 4) for k in (0, 1)]
    return out


COLOURS = {0: (126, 196, 96), 1: (236, 200, 132), 2: (246, 226, 196), 3: (244, 206, 196), 4: (240, 182, 196),
           5: (112, 66, 48), 6: (214, 160, 102), 7: (236, 196, 140), 8: (92, 80, 96), 9: (222, 140, 156), 10: (96, 170, 84)}


def guide(m, s):
    rgb = np.zeros(m.shape + (3,), np.uint8)
    for k, c in COLOURS.items():
        rgb[m == k] = c
    ys, xs = np.mgrid[0:m.shape[0], 0:m.shape[1]]
    chk = ((xs // s + ys // s) % 2 == 0)        # 1-tile checker on checker floor
    sel = (m == MAT['checker']) & chk
    rgb[sel] = (252, 236, 222)
    return Image.fromarray(rgb)


def main():
    os.makedirs(OUT, exist_ok=True)
    m1 = materials(1)
    rows = build_rows(m1)
    seen = flood(rows, SPAWN, 0, SPLIT_X) | flood(rows, ARRIVAL2, SPLIT_X, W)   # each map on its own
    walk = [(x, y) for y in range(H) for x in range(W) if rows[y][x] == 'g']
    unreach = [p for p in walk if p not in seen]
    # close unreachable pockets (rule 6)
    for x, y in unreach:
        rows[y][x] = 'R'
    issues = []
    for rid, width, mat, line in ROADS:
        for x, y in chaikin(line, 3):
            xi, yi = min(W-1, int(x)), min(H-1, int(y))
            if yi < 93 and rows[yi][xi] != 'g':
                issues.append('%s blocked at (%d,%d)' % (rid, xi, yi))
                break
    fields_out = []
    for fid, mon, lv, count, poly in FIELDS:
        pm = poly_mask(poly, 1)
        free = sum(1 for y in range(H) for x in range(W) if pm[y, x] and rows[y][x] == 'g' and (x, y) in seen)
        xs = [p[0] for p in poly]; ys = [p[1] for p in poly]
        entry = SPAWN if max(xs) <= SPLIT_X else ARRIVAL2
        d = math.hypot((min(xs)+max(xs))/2 - entry[0], (min(ys)+max(ys))/2 - entry[1])
        if free < 2*count:
            issues.append('%s only %d free tiles for %d monsters' % (fid, free, count))
        fields_out.append({'id': fid, 'monster': mon, 'lv': lv, 'rect': [min(xs), min(ys), max(xs)-1, max(ys)-1],
                           'count': count, 'polygon': poly, 'freeTiles': free, 'spawnDist': round(d, 1)})
    for f in fields_out:
        x0, y0, x1, y1 = f['rect']
        for e in (SPAWN, ARRIVAL1, ARRIVAL2):
            if x0-5 <= e[0] <= x1+5 and y0-5 <= e[1] <= y1+5:
                issues.append('%s within 5 tiles of entry %s' % (f['id'], e))
    m4 = materials(4)
    data = {
        'map': 'sweetCitadel1', 'version': 'V4.2', 'width': W, 'height': H, 'tilePx': 64,
        'legend': {'g': 'walkable', 'R': 'solid', 'w': 'chocolate river (solid)'},
        'spawn': list(SPAWN), 'southGate': [SOUTH_GATE[0], 92, SOUTH_GATE[2]-1, 92],
        'eastPortal': [118, EAST_GATE[1], 119, EAST_GATE[3]-1],
        'bridges': [[r[0], r[1], r[2]-1, r[3]-1] for r in BRIDGES.values()],
        'roads': [{'id': rid, 'width': w, 'material': mat, 'points': [list(map(lambda v: round(v, 3), p)) for p in chaikin(line, 3)]}
                  for rid, w, mat, line in ROADS],
        'riverPolyline': [list(map(lambda v: round(v, 3), p)) for p in chaikin(RIVER, 3)],
        'riverHalf': RIVER_HALF, 'bankWidth': BANK,
        'riverQuarterRows': river_quarter_rows(m4),
        'checker': CHECKER, 'bossCourt': list(BOSS_RECT),
        'castle': list(CASTLE), 'castleStair': [CASTLE_STAIR[0], CASTLE_STAIR[1], CASTLE_STAIR[2]-1, CASTLE_STAIR[3]-1],
        'teaRug': list(TEA_RUG_RECT), 'teaTable': list(TEA_TABLE), 'teaChairs': [list(c) for c in TEA_CHAIRS],
        'bakery': list(BAKERY), 'chessGarden': list(CHESS_GARDEN), 'chessArch': list(CHESS_ARCH),
        'chessStatues': [list(c) for c in CHESS_STATUES], 'sugarGate': list(SUGAR_GATE),
        'gardens': GARDENS, 'eastCandyGate': list(EAST_CANDY_GATE),
        'decals': {k: {'centre': list(c), 'width': w} for k, (c, w) in DECALS.items()},
        'fields': fields_out, 'boss': BOSS,
        'split': {'x': SPLIT_X, 'linkRows': [LINK_ROWS[0], LINK_ROWS[1]-1], 'arrivalMap1': list(ARRIVAL1),
                  'arrivalMap2Local': [ARRIVAL2[0]-SPLIT_X, ARRIVAL2[1]], 'map2EastPortalLocal': [46, EAST_GATE[1], 47, EAST_GATE[3]-1]},
        'engineScale': {'tileUnits': 16, 'heroTiles': 2.228, 'cameraViewTilesTall': 24},
        'check': {'walkable': len(walk) - len(unreach), 'closedUnreachable': len(unreach), 'issues': issues},
    }
    with open(os.path.join(OUT, 'layout.json'), 'w', encoding='utf-8') as f:
        f.write('{\n' + ',\n'.join('  ' + json.dumps(k) + ': ' + json.dumps(v, ensure_ascii=False) for k, v in data.items()) + '\n}\n')
    with open(os.path.join(OUT, 'rows.txt'), 'w') as f:
        f.write('\n'.join(''.join(r) for r in rows) + '\n')
    Image.fromarray((m1*28).astype(np.uint8)).save(os.path.join(OUT, 'material.png'))
    g64 = guide(materials(64), 64)
    g64.save(os.path.join(OUT, 'guide-64.png'))
    g16 = guide(materials(16), 16)
    d = ImageDraw.Draw(g16)
    try:
        font = ImageFont.truetype('arialbd.ttf', 22)
        small = ImageFont.truetype('arial.ttf', 14)
    except OSError:
        font = small = ImageFont.load_default()
    for i in range(0, W+1, 24):
        d.line([(i*16, 0), (i*16, H*16)], fill=(255, 255, 255), width=1)
    for j in range(0, H+1, 16):
        d.line([(0, j*16), (W*16, j*16)], fill=(255, 255, 255), width=1)
    for i in range(0, W, 8):
        d.text((i*16+2, 2), str(i), fill=(60, 60, 60), font=small)
    for j in range(8, H, 8):
        d.text((2, j*16+2), str(j), fill=(60, 60, 60), font=small)
    for f in fields_out:
        cx = sum(p[0] for p in f['polygon'])/len(f['polygon']); cy = sum(p[1] for p in f['polygon'])/len(f['polygon'])
        d.text((cx*16-40, cy*16-12), '%s Lv%d' % (f['id'], f['lv']), fill=(90, 50, 30), font=font)
    labels = {'CASTLE': (99, 5), 'BOSS Lv25': (99, 28), 'TEA': (62.5, 41.5), 'BAKERY': (17, 34), 'CHESS': (37, 80),
              'SUGAR GATE': (43.5, 89.5), 'S': SPAWN, 'B1': (27, 70), 'B2': (42, 48), 'B3': (57, 26), 'EAST >': (115, 40)}
    for k, poly in GARDENS.items():
        labels[k.split(' ')[0]] = (sum(p[0] for p in poly)/len(poly), sum(p[1] for p in poly)/len(poly))
    for t, (x, y) in labels.items():
        d.text((x*16-len(t)*6, y*16-12), t, fill=(30, 30, 60), font=font)
    for t, x in (('-> MAP 2', 66), ('MAP 1 <-', 73)):
        d.text((x*16, 66*16), t, fill=(160, 20, 60), font=font)
    d.line([(SPLIT_X*16, 0), (SPLIT_X*16, H*16)], fill=(200, 30, 80), width=3)
    g16.save(os.path.join(OUT, 'guide-16.png'))
    for name, a, b in (('map1', 0, SPLIT_X), ('map2', SPLIT_X, W)):   # split outputs (map 2 local x = master x - 72)
        os.makedirs(os.path.join(OUT, name), exist_ok=True)
        with open(os.path.join(OUT, name, 'rows.txt'), 'w') as f:
            f.write('\n'.join(''.join(r[a:b]) for r in rows) + '\n')
        g16.crop((a*16, 0, b*16, H*16)).save(os.path.join(OUT, name, 'guide-16.png'))
        g64.crop((a*64, 0, b*64, H*64)).save(os.path.join(OUT, name, 'guide-64.png'))
        n = sum(1 for r in rows for c in r[a:b] if c == 'g')
        print('%s: %d x %d, walkable %d' % (name, b-a, H, n))
    print('walkable %d (%.1f %%), closed unreachable %d' % (len(walk)-len(unreach), 100*(len(walk)-len(unreach))/(W*H), len(unreach)))
    for f in fields_out:
        print('  %s Lv%d free %d / %d monsters, dist from spawn %.1f' % (f['id'], f['lv'], f['freeTiles'], f['count'], f['spawnDist']))
    print('issues:', issues or 'none')


if __name__ == '__main__':
    main()
