"""Sweet Citadel 2 world-building decor (16/12/2026, coordinator item 3 after the V6 ground repaint; reference sweet-citadel-style-sample-v1.png).

Render-only, walk-through decor added by Tools/build-sweet-citadel2-map.py (collision never changes):
  1. small clusters (grass tufts, tiny flowers, a pebble) around the feet of trees, lamps, lollipops, candy canes, cookie rocks;
  2. organic clusters on the grass side of the monster-field rims (fields themselves stay clear);
  3. a few "storytelling" corners on quiet grass far from roads (picnic, little treasure, crumb trail).
Everything sits on painted grass ('g'), away from roads / plazas / the castle and outside the monster zone boxes.
Deterministic (hash of the tile), so a rebuild places the same pieces.
"""
import math

TUFTS = ['scpClump01', 'scpClump02', 'scpClump03', 'scpClump04']
FLOWERS = ['scpFlowerSmallPink', 'scpFlowerSmallWhite', 'scpFlowerSmallYellow', 'scpFlowerPatchPink', 'scpFlowerPatchWhite']
PEBBLE = 'scpCookieRockSmall'
FOOT_TYPES = ('CottonTree', 'CandyLamp', 'Lollipop', 'CandyCane', 'CookieRock')
STORIES = [   # (name, [(type, dx, dy, scale, flat)]) offsets in tiles from the anchor
    ('snack', [('scpBreadBasket', 0.0, 0.0, 0.8, False), ('scpCrumbHeart', 0.7, 0.35, 1.0, True), ('scpCrumbMacaron', -0.6, 0.45, 1.0, True),
               ('scpFlowerBushPink', -1.2, -0.3, 0.7, False), ('scpClump01', 1.1, -0.2, 0.85, False)]),   # (the tea rug / cups are the giant map-1 set: too big here)
    ('treasure', [('scpChestPink', 0.0, 0.0, 0.55, False), ('scpCandyJarBalls', 1.0, -0.2, 0.8, False), ('scpClump02', -0.9, 0.3, 0.9, False),
                  ('scpFlowerSmallYellow', 0.6, 0.7, 0.9, False), ('scpCookieRockSmall', -0.4, -0.6, 0.8, False)]),
    ('crumbs', [('scpCrumbHeart', 0.0, 0.0, 0.9, True), ('scpCrumbStar', 0.9, 0.4, 0.9, True), ('scpCrumbMacaron', 1.8, 0.1, 0.9, True),
                ('scpCookieRockMedium', 2.7, -0.3, 0.85, False), ('scpClump03', 3.3, 0.4, 0.9, False)]),
]


def _h(x, y, salt=0):
    return ((x * 73856093) ^ (y * 19349663) ^ (salt * 83492791)) & 0xffffffff


def build(cls, solid, ground_dist, boxes, taken, castle_mask, props, W, H):
    """Returns the extra decor dicts (type, x, y, scale, flip[, flat]); `taken` (foot points) is extended in place."""
    out = []

    def free(fx, fy, gap=0.65, road_gap=1):
        x, y = int(fx), int(fy - 0.01)
        if not (1 <= x < W - 1 and 1 <= y < 92) or cls[y, x] != 'g' or castle_mask[max(0, y - 1):y + 2, x].any():
            return False
        if ground_dist[y, x] < road_gap:                                    # keep the verge next to roads / fields / plazas clean
            return False
        if any(x0 - 1 <= fx <= x1 + 2 and y0 - 1 <= fy <= y1 + 2 for x0, y0, x1, y1 in boxes):
            return False
        return not any(abs(fx - tx) < gap and abs(fy - ty) < gap * 0.8 for tx, ty in taken)

    def put(t, fx, fy, s, flat=False, flip=False):
        d = dict(type=t, x=round(fx, 2), y=round(fy, 2), scale=round(s, 2), flip=bool(flip))
        if flat:
            d['flat'] = 1
        out.append(d)
        taken.append((fx, fy))

    # 1. clusters at prop feet (front / sides, never behind where the crown hides them)
    for p in props:
        if not any(k in p['type'] for k in FOOT_TYPES):
            continue
        fx0, fy0 = p['x'] + 0.5, p['y'] + 1.0
        h = _h(p['x'], p['y'], 1)
        big = 'CottonTreeLarge' in p['type']
        n = (3 + h % 3) if 'CottonTree' in p['type'] else 2 + h % 3   # V6.4: a fuller grass transition ring at tree feet
        for i in range(n):
            a = math.radians(-20 + (h >> (3 + i * 4) & 15) * 14)         # -20..190 deg: right side, front, left side
            r = (1.0 if big else 0.75) + ((h >> (11 + i * 3)) & 7) / 10.0
            fx, fy = fx0 + math.cos(a) * r, fy0 + math.sin(a) * r * 0.55 + 0.15
            if not free(fx, fy, 0.55, 0):
                continue
            k = (h >> (i * 5)) & 7
            t = PEBBLE if k == 0 else TUFTS[k % 4] if k < 5 else FLOWERS[k % 5]
            put(t, fx, fy, 0.75 + (k % 4) * 0.07, flip=(h >> i) & 1)

    # 2. organic clusters on the grass side of field rims (8 % of rim tiles), 1-2 pieces each
    for y in range(1, 92):
        for x in range(1, W - 1):
            if cls[y, x] != 'd':
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                gx, gy = x + dx, y + dy
                if cls[gy, gx] != 'g':
                    continue
                h = _h(gx, gy, 2)
                if h % 100 >= 8:
                    continue
                fx, fy = gx + 0.5 + dx * 0.25, gy + 0.85
                if not free(fx, fy, 0.9, 0):
                    continue
                put(TUFTS[h % 4], fx, fy, 0.8 + (h >> 8) % 3 * 0.08, flip=(h >> 4) & 1)
                fx2, fy2 = fx + (0.6 if (h >> 5) & 1 else -0.6), fy + 0.25
                if (h >> 6) & 1 and free(fx2, fy2, 0.5, 0):
                    put(FLOWERS[(h >> 9) % 5], fx2, fy2, 0.8, flip=(h >> 7) & 1)

    # 3. storytelling corners: quiet grass (all 'g', 3+ tiles from any road / field), far apart, preferring the map's open middle and south
    cands = []
    for y in range(6, 90):
        for x in range(6, W - 6):
            if ground_dist[y, x] < 3 or solid[y - 2:y + 3, x - 2:x + 4].any() or (cls[y - 2:y + 3, x - 2:x + 4] != 'g').any():
                continue
            if any(x0 - 3 <= x <= x1 + 3 and y0 - 3 <= y <= y1 + 3 for x0, y0, x1, y1 in boxes):
                continue
            cands.append((ground_dist[y, x] + (_h(x, y, 3) % 100) / 100.0, x, y))
    cands.sort(reverse=True)
    anchors = []
    for _, x, y in cands:
        if len(anchors) == len(STORIES):
            break
        if all((x - ax) ** 2 + (y - ay) ** 2 >= 18 ** 2 for ax, ay in anchors):
            anchors.append((x, y))
    for (ax, ay), (name, items) in zip(anchors, STORIES):
        for t, dx, dy, s, flat in items:
            fx, fy = ax + 0.5 + dx, ay + 0.9 + dy
            if free(fx, fy, 0.35, 2):
                put(t, fx, fy, s, flat=flat)
        print('story', name, 'at tile', ax, ay)
    return out


def cluster_flowers(decor, W, H):
    """V6.4 (ChatGPT review 16/12: flowers read as an even sprinkle): low-frequency noise thins the meadow flowers into large / medium / small
    groups with intentional empty gaps (about a third removed where the noise is low) and adds 1-2 extra blooms around the densest spots."""
    def noise(x, y):
        v = 0.0
        for k, (fx, fy, ph) in enumerate(((0.21, 0.17, 1.3), (0.11, 0.29, 4.1), (0.37, 0.07, 2.2))):
            v += math.sin(x * fx + ph) * math.cos(y * fy + ph * 0.7) / (k + 1)
        return 0.5 + v / 3.0
    out, extra = [], []
    for d in decor:
        small = 'sortY' not in d and not d.get('flat') and ('FlowerSmall' in d['type'] or 'FlowerPatch' in d['type'])
        if not small:
            out.append(d); continue
        n = noise(d['x'], d['y'])
        if n < 0.40:
            continue                                     # a gap
        out.append(d)
        if n > 0.68:                                     # a big group: one or two more blooms close by
            h = _h(int(d['x'] * 7), int(d['y'] * 7), 4)
            for i in range(1 + h % 2):
                a = (h >> (4 + i * 5)) % 360
                fx, fy = d['x'] + math.cos(math.radians(a)) * 0.55, d['y'] + math.sin(math.radians(a)) * 0.35
                extra.append(dict(type=FLOWERS[(h >> (9 + i)) % 5], x=round(fx, 2), y=round(fy, 2), scale=0.75, flip=bool((h >> i) & 1)))
    print('flower clusters: kept %d of %d small flowers, +%d in big groups' % (sum(1 for d in out if 'Flower' in d['type'] and 'sortY' not in d), sum(1 for d in decor if 'Flower' in d['type'] and 'sortY' not in d), len(extra)))
    return out + extra


CRUMBS = ['scpClumpCrumb01', 'scpClumpCrumb02', 'scpClumpCrumb03', 'scpClumpCrumb04', 'scpClumpCrumb05', 'scpClumpCrumb06']


def road_edge_crumbs(canvas_path, W, H, taken):
    """V6.4: breaks the regular scalloped edge of the cookie roads with flat crumb decals (6 shapes, random flip / scale) on ~40 % of the edge,
    sitting half on the road and half outside. Cookie road = the dark orange of the V5.1 canvas (R - G > 80)."""
    import numpy as np
    from PIL import Image
    Image.MAX_IMAGE_PIXELS = None
    q = 4                                              # samples per tile
    a = np.asarray(Image.open(canvas_path).convert('RGB').resize((W * q, H * q), Image.BOX)).astype(int)
    R, G, B = a[..., 0], a[..., 1], a[..., 2]
    road = (R - G > 80) & (R > 190) & (B < 95)
    import cv2
    road = cv2.morphologyEx(road.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
    edge = road & (cv2.erode(road, np.ones((3, 3), np.uint8)) == 0)
    ys, xs = np.nonzero(edge)
    out = []
    for y, x in zip(ys, xs):
        h = _h(int(x), int(y), 5)
        if h % 100 >= 9:                                 # ~9 % of edge samples (4 per tile) -> about every 2-3 tiles along an edge
            continue
        fx, fy = (x + 0.5) / q, (y + 0.5) / q + 0.2
        if any(abs(fx - tx) < 0.9 and abs(fy - ty) < 0.7 for tx, ty in taken):
            continue
        out.append(dict(type=CRUMBS[h % 6], x=round(fx, 2), y=round(fy, 2), scale=round(0.7 + (h >> 8) % 5 * 0.1, 2), flip=bool((h >> 4) & 1), flat=1))
        taken.append((fx, fy))
    print('cookie-road edge crumbs', len(out))
    return out
