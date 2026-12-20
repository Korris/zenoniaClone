"""Sweet Citadel map 1 (120 x 96) tile layout V3.0 diagonal river, adapted from V1.0
(docs/reference/art-direction/sweet-citadel-map/sweet-citadel-master-layout-chatgpt.txt) + the map-2 portal corridor east of Royal Chess Hall.

Legend: '.' walkable ground, '#' blocked (wall / border / footprint / HUD rows), 'w' chocolate river (blocked), '=' bridge deck (walkable),
'S' castle stair (walkable), 'G' south gate portal (back to the previous map), 'P' east portal to Sweet Citadel map 2.
Outputs (Tools/data/sweet-citadel/): sweet-citadel-1-rows.txt, sweet-citadel-1-layout.json, sweet-citadel-1-solid-mask.png (1 px / tile,
white = walkable), sweet-citadel-1-layout-preview.png (8 px / tile). Prints a flood-fill check from the spawn.

Usage: python Tools/build-sweet-citadel-layout.py
"""
import json
import math
import numpy as np
from scipy.interpolate import CubicSpline
from scipy.interpolate import PchipInterpolator
import os
from collections import deque
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, 'Tools/data/sweet-citadel')
W, H = 120, 96
SPAWN = (53, 45)
g = [['.'] * W for _ in range(H)]


def fill(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            g[y][x] = c


def box(x0, y0, x1, y1, door):
    """1-tile wall ring around a side room; door = (side, a, b) opening on that side from a to b."""
    fill(x0, y0, x1, y0, '#'); fill(x0, y1, x1, y1, '#'); fill(x0, y0, x0, y1, '#'); fill(x1, y0, x1, y1, '#')
    side, a, b = door
    if side == 'S': fill(a, y1, b, y1, '.')
    if side == 'N': fill(a, y0, b, y0, '.')


# borders + HUD rows (map-design-rules 8)
fill(0, 0, W - 1, 1, '#'); fill(0, 0, 1, H - 1, '#'); fill(W - 2, 0, W - 1, H - 1, '#')
fill(0, 92, W - 1, H - 1, '#')
fill(27, 92, 34, 92, 'G')                       # south gate opening (8 wide), concept lower-left
# Shape-preserving spline, x at continuous y. Short shoulders keep the
# horizontal wafer decks perpendicular and within half a tile of both banks.
knots = [(0, 64), (7, 58), (12, 60), (18, 55.65), (20.5, 56), (23, 55.7),
         (31, 49), (35, 48), (41, 42.4), (43.5, 42), (46, 41.6),
         (55, 33), (58, 31.5), (64, 25.4), (66.5, 25), (69, 24.7),
         (79, 14), (85, 16), (96, 8)]
curve = PchipInterpolator(*zip(*knots))
bridges = [[x-4, y, x+3, y+4] for x, y in [(56,18), (42,41), (25,64)]]
# Centre lines in tiles. Clear the whole path width even where paving gives
# way to an open plaza or the last five tiles of a crossing.
paths = [
    (8, [(31,92),(24,86),(49,86),(49,83),(50,70),(52,56),(55,50),(55,44),(63,36),(75,34)]),
    (7, [(55,51),(44,52),(40,59),(34,63),(26,66),(18,68),(9,70)]),
    (7, [(7,43),(16,45),(29,42),(36,43.5),(49,43.5),(55,44)]),
    (7, [(7,43),(9,31),(19,21),(35,21),(49,20.5),(62,20.5),(62,29),(63,36)]),
    (5, [(9,70),(12,65),(8,57),(7,43)]),
    (5, [(50,57),(50,54),(52,52)]),
    (5, [(27,14),(27,18),(31,21)]),
    (5, [(9,10),(10,17),(17,23)]),
    (5, [(109,12),(105,20),(106,29),(112,40)]),
    (5, [(31,86),(43,87),(58,86),(74,82),(91,77),(107,68),(113,55),(112,40)]),
    (6, [(111,40),(120,40)]),
    (5, [(16,40),(16,45)]),
    (7, [(56,52),(68,52),(85,52),(99,52),(112,52)]),
    (6, [(75,30),(75,34),(80,36),(82,40),(82,45),(85,53)]),
    (5, [(35,70),(45,66),(52,56),(53,45)])]
roads = []
for width, points in paths:
    lengths = np.r_[0, np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=1))]
    line = CubicSpline(lengths, points, bc_type='natural')
    samples = line(np.linspace(0, lengths[-1], math.ceil(lengths[-1]*4)+1))
    roads.append(dict(width=width, points=samples.round(3).tolist()))
plaza = [57, 44, 12, 10]

# Store quarter-tile samples for the smooth ground, mesh and drifting sprites.
def section(y):
    half = 4.05 + .32 * math.sin(y*.31) + .1 * math.sin(y*.67)
    centre = float(curve(y))
    for left, top, right, bottom in bridges:
        blend = max(0, 1 - max(top-y, y-bottom-1, 0)/2)
        half += (4-half)*blend
        # Ease into a vertical tangent under the horizontal deck. Keep the
        # entry/exit points and their derivatives unchanged at both lips.
        mid = (top+bottom+1)/2
        t = min(1, max(0, (abs(y-mid)-.25) / (mid-top-.25)))
        centre += ((left+right+1)/2-centre) * (1-t*t*(3-2*t))
    return [round(centre, 4), round(half, 4)]


profile = [section(i/4) for i in range(H*4+1)]
for y in range(2, 92):
    x, half = profile[4*y+2]
    fill(round(x-half), y, round(x+half)-1, y, 'w')
for rect in bridges:
    fill(*rect, '=')
# castle (Sweet Crown Throne): walls, south front stair
fill(67, 2, 98, 3, '#'); fill(67, 4, 68, 30, '#'); fill(97, 4, 98, 30, '#')
fill(69, 28, 71, 30, '#'); fill(78, 28, 96, 30, '#')
fill(72, 28, 77, 33, 'S')
rooms = [(20,5,34,14,('S',25,29)), (102,6,115,12,('S',107,111)),
         (28,70,47,84,('N',34,39)), (3,4,14,10,('S',7,11))]
for room in rooms:
    box(*room)
# footprints (feet only; tall parts are overlays)
fill(13, 33, 19, 40, '#'); fill(15, 40, 18, 40, '.')
table = [87, 40, 98, 44]
chairs = [[84,40,85,41], [100,40,101,41], [88,46,89,46], [96,46,97,46]]
statues = [[30,77,31,78], [41,77,42,78]]
for r in [table] + chairs + statues:
    fill(*r, '#')
# map-2 corridor: east of Royal Chess Hall (ChatGPT map-2 plan, near (117,39)), 6 wide, portal on the east edge
fill(112, 37, 117, 42, '.'); fill(118, 37, 119, 42, 'P')

FIELDS = [
    {'id': 'F1', 'monster': 'Pudding Puff', 'lv': 19, 'rect': [55, 70, 72, 81], 'count': 24},
    {'id': 'F2', 'monster': 'Gingerbread Guard', 'lv': 20, 'rect': [92, 67, 107, 78], 'count': 22},
    {'id': 'F3', 'monster': 'Teacup Mimic', 'lv': 21, 'rect': [68, 58, 85, 69], 'count': 20},
    {'id': 'F4', 'monster': 'Macaron Hopper', 'lv': 22, 'rect': [9, 49, 24, 60], 'count': 22},
    {'id': 'F5', 'monster': 'Sugar Knight', 'lv': 23, 'rect': [37, 5, 52, 16], 'count': 12},
    {'id': 'F6', 'monster': 'Royal Cake Golem', 'lv': 24, 'rect': [20, 26, 37, 37], 'count': 10},
]
BOSS = {'id': 'BOSS', 'monster': 'Duchess Marzipan', 'lv': 25, 'rect': [69, 4, 96, 27], 'spawn': [82, 15]}
ZONES = {
    'Sugar Gate': [18, 84, 43, 92], 'Biscuit Courtyard': [24, 55, 85, 83], 'Chocolate Canal': [3, 0, 73, 95],
    'Candy Rose Garden': [0, 46, 37, 92], 'Mad Tea Plaza': [78, 36, 119, 92], 'Royal Bakery': [0, 0, 60, 45],
    'Royal Chess Hall': [24, 62, 50, 90], 'Sugar Crystal Gallery': [38, 0, 84, 30], 'Sweet Crown Throne': [67, 0, 98, 30],
}
WALK = set('.=SGP')


def main():
    os.makedirs(OUT, exist_ok=True)
    rows = [''.join(r) for r in g]
    # flood fill from the spawn
    seen = {SPAWN}; q = deque([SPAWN])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and rows[ny][nx] in WALK:
                seen.add((nx, ny)); q.append((nx, ny))
    walk = [(x, y) for y in range(H) for x in range(W) if rows[y][x] in WALK]
    unreach = [p for p in walk if p not in seen]
    bad_fields = [f['id'] for f in FIELDS + [BOSS] if any(rows[y][x] not in WALK for y in range(f['rect'][1], f['rect'][3] + 1)
                                                for x in range(f['rect'][0], f['rect'][2] + 1))]
    assert not unreach and not bad_fields, (unreach[:5], bad_fields)
    for ri, road in enumerate(roads):
        for x,y in road['points']:
            if x < W and y < 93:
                assert g[int(y)][int(x)] in WALK, (ri, x, y, g[int(y)][int(x)])
    for y in range(2,92):
        assert 6 <= rows[y].count('w') + rows[y].count('=') <= 9, (y, rows[y].count('w'), rows[y].count('='))
    with open(os.path.join(OUT+'1', 'rows.txt'), 'w') as file:
        for row in rows:
            print(''.join('g' if c in WALK else 'R' if c == '#' else c for c in row), file=file)
    open(os.path.join(OUT, 'sweet-citadel-1-rows.txt'), 'w').write('\n'.join(rows) + '\n')
    data = {'map': 'sweetCitadel1', 'width': W, 'height': H, 'tilePx': 64,
               'legend': {'.': 'ground', '#': 'blocked', 'w': 'chocolate river (blocked)', '=': 'bridge deck', 'S': 'castle stair',
                          'G': 'south gate portal (previous map)', 'P': 'east portal (Sweet Citadel map 2)'},
               'spawn': list(SPAWN), 'southGate': [27, 92, 34, 92], 'eastPortal': [118, 37, 119, 42],
               'bridges': bridges, 'roads': roads, 'rooms': rooms, 'plaza': plaza, 'riverQuarterRows': profile, 'castleStair': [72, 28, 77, 33],
               'fields': FIELDS, 'boss': BOSS, 'zones': ZONES,
               'footprints': {'bakery': [13,33,19,40], 'teaTable': table, 'teaChairs': chairs, 'chessStatues': statues},
               'engineScale': {'tileUnits': 16, 'heroTiles': 2.228, 'defaultViewTiles': [22.22, 12.5]},
               'check': {'walkable': len(walk), 'unreachable': len(unreach), 'fieldsBlocked': bad_fields}}
    with open(os.path.join(OUT, 'sweet-citadel-1-layout.json'), 'w') as file:
        file.write('{\n' + ',\n'.join('  '+json.dumps(k)+': '+json.dumps(v) for k,v in data.items()) + '\n}\n')
    m = Image.new('L', (W, H), 0)
    for (x, y) in walk: m.putpixel((x, y), 255)
    m.save(os.path.join(OUT, 'sweet-citadel-1-solid-mask.png'))
    col = {'.': (246, 226, 190), '#': (80, 70, 82), 'w': (137, 81, 59), '=': (230, 190, 120), 'S': (220, 140, 150), 'G': (90, 170, 220), 'P': (150, 110, 220)}
    p = Image.new('RGB', (W * 8, H * 8)); d = ImageDraw.Draw(p)
    for y in range(H):
        for x in range(W):
            d.rectangle((x * 8, y * 8, x * 8 + 7, y * 8 + 7), fill=col[rows[y][x]])
    for f in FIELDS + [BOSS]:
        x0, y0, x1, y1 = f['rect']; d.rectangle((x0 * 8, y0 * 8, x1 * 8 + 7, y1 * 8 + 7), outline=(40, 120, 80), width=2)
    d.ellipse((SPAWN[0] * 8 - 2, SPAWN[1] * 8 - 2, SPAWN[0] * 8 + 9, SPAWN[1] * 8 + 9), fill=(20, 120, 200))
    p.save(os.path.join(OUT, 'sweet-citadel-1-layout-preview.png'))
    print('walkable', len(walk), 'unreachable', len(unreach), unreach[:10], 'fields blocked', bad_fields)


if __name__ == '__main__':
    main()
