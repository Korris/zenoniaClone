"""Sweet Citadel map 1 (120 x 96) tile layout from ChatGPT's Master Layout V1.0 coordinates
(docs/reference/art-direction/sweet-citadel-map/sweet-citadel-master-layout-chatgpt.txt) + the map-2 portal corridor east of Royal Chess Hall.

Legend: '.' walkable ground, '#' blocked (wall / border / footprint / HUD rows), 'w' chocolate river (blocked), '=' bridge deck (walkable),
'S' castle stair (walkable), 'G' south gate portal (back to the previous map), 'P' east portal to Sweet Citadel map 2.
Outputs (Tools/data/sweet-citadel/): sweet-citadel-1-rows.txt, sweet-citadel-1-layout.json, sweet-citadel-1-solid-mask.png (1 px / tile,
white = walkable), sweet-citadel-1-layout-preview.png (8 px / tile). Prints a flood-fill check from the spawn.

Usage: python Tools/build-sweet-citadel-layout.py
"""
import json
import os
from collections import deque
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, 'Tools/data/sweet-citadel')
W, H = 120, 96
SPAWN = (77, 88)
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
fill(74, 92, 81, 92, 'G')                       # south gate opening (8 wide), portal row
# chocolate canal + 3 wafer bridges
fill(42, 2, 49, 91, 'w')
for y0, y1 in ((18, 22), (48, 53), (78, 83)):
    fill(42, y0, 49, y1, '=')
# castle (Sweet Crown Throne): walls, south front stair
fill(85, 2, 116, 3, '#'); fill(85, 4, 86, 30, '#'); fill(115, 4, 116, 30, '#')
fill(87, 28, 105, 30, '#'); fill(112, 28, 114, 30, '#')
fill(117, 2, 117, 30, '#')                      # no 1-tile dead strip behind the east castle wall
fill(106, 28, 111, 33, 'S')
# side rooms (1-tile walls, doors per layout)
box(20, 5, 34, 14, ('S', 25, 29))               # Chest A, bakery storeroom
box(52, 23, 65, 29, ('S', 57, 61))              # Chest B, crystal room
box(53, 34, 69, 45, ('S', 58, 62))              # Chess Garden
box(24, 85, 35, 91, ('N', 28, 32))              # Chest C, garden secret
# footprints (feet only; tall parts are overlays)
fill(2, 30, 8, 37, '#'); fill(4, 37, 7, 37, '.')    # Royal Bakery house + front door step
fill(93, 56, 104, 60, '#')                          # giant tea table
for r in ((90, 56, 91, 57), (106, 56, 107, 57), (94, 62, 95, 62), (102, 62, 103, 62)):
    fill(*r, '#')                                   # 4 tea chairs
fill(55, 36, 56, 37, '#'); fill(66, 36, 67, 37, '#')  # chess-horse statues
# map-2 corridor: east of Royal Chess Hall (ChatGPT map-2 plan, near (117,39)), 6 wide, portal on the east edge
fill(112, 37, 117, 42, '.'); fill(118, 37, 119, 42, 'P')

FIELDS = [
    {'id': 'F1', 'monster': 'Pudding Puff', 'lv': 19, 'rect': [54, 64, 71, 75], 'count': 24},
    {'id': 'F2', 'monster': 'Gingerbread Guard', 'lv': 20, 'rect': [92, 64, 107, 75], 'count': 22},
    {'id': 'F3', 'monster': 'Teacup Mimic', 'lv': 21, 'rect': [83, 35, 100, 46], 'count': 20},
    {'id': 'F4', 'monster': 'Macaron Hopper', 'lv': 22, 'rect': [20, 64, 37, 75], 'count': 22},
    {'id': 'F5', 'monster': 'Sugar Knight', 'lv': 23, 'rect': [54, 6, 69, 17], 'count': 12},
    {'id': 'F6', 'monster': 'Royal Cake Golem', 'lv': 24, 'rect': [20, 32, 37, 43], 'count': 10},
]
BOSS = {'id': 'BOSS', 'monster': 'Duchess Marzipan', 'lv': 25, 'rect': [87, 4, 114, 27], 'spawn': [100, 15]}
ZONES = {
    'Sugar Gate': [50, 84, 85, 92], 'Biscuit Courtyard': [50, 55, 85, 83], 'Chocolate Canal': [42, 0, 49, 92],
    'Candy Rose Garden': [0, 55, 41, 92], 'Mad Tea Plaza': [86, 55, 119, 92], 'Royal Bakery': [0, 0, 41, 54],
    'Royal Chess Hall': [50, 31, 119, 54], 'Sugar Crystal Gallery': [50, 0, 84, 30], 'Sweet Crown Throne': [85, 0, 119, 30],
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
    bad_fields = [f['id'] for f in FIELDS if any(rows[y][x] not in WALK for y in range(f['rect'][1], f['rect'][3] + 1)
                                                for x in range(f['rect'][0], f['rect'][2] + 1))]
    open(os.path.join(OUT, 'sweet-citadel-1-rows.txt'), 'w').write('\n'.join(rows) + '\n')
    json.dump({'map': 'sweetCitadel1', 'width': W, 'height': H, 'tilePx': 64,
               'legend': {'.': 'ground', '#': 'blocked', 'w': 'chocolate river (blocked)', '=': 'bridge deck', 'S': 'castle stair',
                          'G': 'south gate portal (previous map)', 'P': 'east portal (Sweet Citadel map 2)'},
               'spawn': list(SPAWN), 'southGate': [74, 92, 81, 92], 'eastPortal': [118, 37, 119, 42],
               'bridges': [[42, 18, 49, 22], [42, 48, 49, 53], [42, 78, 49, 83]], 'castleStair': [106, 28, 111, 33],
               'fields': FIELDS, 'boss': BOSS, 'zones': ZONES,
               'footprints': {'bakery': [2, 30, 8, 37], 'teaTable': [93, 56, 104, 60],
                              'teaChairs': [[90, 56, 91, 57], [106, 56, 107, 57], [94, 62, 95, 62], [102, 62, 103, 62]],
                              'chessStatues': [[55, 36, 56, 37], [66, 36, 67, 37]]},
               'engineScale': {'tileUnits': 16, 'heroTiles': 2.228, 'defaultViewTiles': [22.22, 12.5]},
               'check': {'walkable': len(walk), 'unreachable': len(unreach), 'fieldsBlocked': bad_fields}},
              open(os.path.join(OUT, 'sweet-citadel-1-layout.json'), 'w'), indent=1)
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
