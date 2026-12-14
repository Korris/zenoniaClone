"""Sweet Citadel map 1 (sweetCitadel1, 120 x 96): prop placement + prop table (14/12/2026).

Reads  Tools/data/sweet-citadel1/rows.txt                  collision (g walkable, R solid, w chocolate river), art agent, Master Layout V1.0
       Tools/data/sweet-citadel1/prop-sizes.json           size of every scp* PNG (64 px / tile, foot = bottom centre)
Writes Assets/Resources/Data/maps/sweet-citadel1-props.json  placements read by SweetCitadel1Map (blocking props) and SweetCitadelDecor (render only)
       Assets/Scripts/Maps/SweetCitadelPropDefs.cs           PropDef table (sprite size in tiles + blocking footprint)
       Tools/data/sweet-citadel1/props-preview.png            1 px... 8 px / tile check picture (red = blocking foot, blue = decor, yellow = lamp)

Rules (docs/map-design-rules.md): roads, bridges, stairs, fields, boss court, spawn and gate stay clear (1-2 tile margin); decor at road edges,
zone edges and corners; trees / lollipops / canes / lamps block only their foot tile (ellipse, PropCollisionShapeOverrides), every walkable tile
stays connected to the spawn (each blocking prop is rejected when it would cut any tile off). The tea set follows the layout footprints.
Deterministic (fixed seed). Usage: python Tools/place-sweet-citadel1-props.py [--check]
"""
import json
import os
import random
import sys
from collections import deque

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROWS = os.path.join(REPO, 'Tools/data/sweet-citadel1/rows.txt')
SIZES = os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json')
OUT_JSON = os.path.join(REPO, 'Assets/Resources/Data/maps/sweet-citadel1-props.json')
OUT_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SweetCitadelPropDefs.cs')
PREVIEW = os.path.join(REPO, 'Tools/data/sweet-citadel1/props-preview.png')
ARCH = os.path.join(REPO, 'Tools/data/sweet-citadel1/architecture.json')
W, H = 120, 96
SPAWN = (77, 88)

# Master Layout V1.0 (docs/reference/art-direction/sweet-citadel-map/sweet-citadel-master-layout-chatgpt.txt), inclusive rects x0, y0, x1, y1
ROADS = [(74, 8, 81, 92), (10, 8, 17, 83), (10, 78, 115, 83), (10, 48, 115, 53), (10, 18, 81, 22), (110, 48, 115, 83), (106, 30, 111, 53),
         (18, 15, 29, 17), (25, 14, 29, 17), (57, 29, 61, 33), (57, 30, 73, 33), (58, 45, 62, 47), (28, 84, 32, 85), (4, 38, 9, 42),
         (112, 37, 119, 42)]
FIELDS = [(54, 64, 71, 75), (92, 64, 107, 75), (83, 35, 100, 46), (20, 64, 37, 75), (54, 6, 69, 17), (20, 32, 37, 43)]
KEEP_CLEAR = [(87, 4, 114, 27), (42, 16, 49, 24), (42, 46, 49, 55), (42, 76, 49, 85), (104, 24, 113, 37), (68, 84, 87, 92),
              (20, 5, 34, 14), (52, 23, 65, 29), (24, 85, 35, 91), (53, 34, 69, 45),   # chest rooms, chess garden: their own dressing later
              (88, 54, 109, 63)]                                                       # the tea set (placed by hand below)
ZONES = {'garden': (0, 55, 41, 92), 'bakery': (0, 0, 41, 54), 'courtyard': (50, 55, 85, 92), 'tea': (86, 55, 119, 92),
         'chess': (50, 31, 119, 54), 'gallery': (50, 0, 84, 30), 'throne': (85, 0, 119, 30)}

# type -> (FootW, FootH); everything else is walk-through (FootH 0). Footprints are 1 tile: the shape (ellipse) sits inside.
BLOCKING = {'scpCottonTreeLargePink': (1, 1), 'scpCottonTreeLargeLilac': (1, 1), 'scpCottonTreeSmallPink': (1, 1), 'scpCottonTreeSmallLilac': (1, 1),
            'scpLollipopPink': (1, 1), 'scpLollipopBlue': (1, 1), 'scpLollipopStar': (1, 1), 'scpCandyCanePink': (1, 1), 'scpCandyCaneLilac': (1, 1),
            'scpCandyLampTall': (1, 1), 'scpCandyLampShort': (1, 1), 'scpCookieRockLarge': (1, 1), 'scpBreadCart': (2, 1),
            'scpSugarGate': (16, 0),   # walk-through: its 16-wide footprint covers the gate lane (x 74-81, row 92); the rows block the pillars
            'scpTeaTable': (12, 5), 'scpTeaChairBackL': (2, 2), 'scpTeaChairBackR': (2, 2), 'scpTeaChairFrontL': (2, 1), 'scpTeaChairFrontR': (2, 1)}

# per zone: (blocking set, count, min spacing), (decor set, count)
THEMES = {
    'garden': (['scpCottonTreeLargePink'] * 3 + ['scpCottonTreeSmallPink'] * 3 + ['scpCottonTreeLargeLilac'] * 2 + ['scpCottonTreeSmallLilac', 'scpLollipopPink', 'scpLollipopStar', 'scpCandyCanePink'], 30,
               ['scpFlowerBushPink', 'scpFlowerBushViolet', 'scpFlowerBushYellow', 'scpBushPinkFlower', 'scpBushWhiteFlower', 'scpFlowerSmallPink',
                'scpFlowerSmallWhite', 'scpFlowerPatchPink', 'scpFlowerPatchWhite', 'scpGumdropPlantPink', 'scpCreamBulbPlant'], 150),
    'bakery': (['scpCottonTreeSmallLilac'] * 3 + ['scpCottonTreeLargeLilac'] * 3 + ['scpCottonTreeLargePink', 'scpCookieRockLarge', 'scpCookieRockLarge', 'scpBreadCart', 'scpCandyCaneLilac', 'scpLollipopBlue'], 26,
               ['scpBreadBasket', 'scpCookieRockMedium', 'scpCookieRockSmall', 'scpCookieCrumbs', 'scpCrumbStar', 'scpLeafyBush', 'scpGumdropPlantPurple',
                'scpFlowerSmallYellow'], 110),
    'courtyard': (['scpCottonTreeSmallPink'] * 3 + ['scpLollipopPink', 'scpLollipopBlue', 'scpCandyCanePink'], 8,
                  ['scpCandyJarBalls', 'scpCandyJarStars', 'scpCookieCrumbs', 'scpCrumbHeart', 'scpCrumbMacaron', 'scpFlowerBushPink', 'scpBushWhiteFlower'], 70),
    'tea': (['scpCottonTreeLargePink'] * 2 + ['scpCottonTreeSmallPink'] * 3 + ['scpLollipopStar', 'scpCandyCanePink'], 12,
            ['scpFlowerBushPink', 'scpFlowerSmallPink', 'scpGumdropPlantPink', 'scpCandyJarStars', 'scpCrumbHeart', 'scpBushPinkFlower'], 70),
    'chess': (['scpCottonTreeSmallLilac'] * 3 + ['scpLollipopBlue', 'scpCandyCaneLilac'], 10,
              ['scpCandyJarBalls', 'scpCookieRockSmall', 'scpCrumbStar', 'scpFlowerBushViolet', 'scpGumdropPlantPurple'], 60),
    'gallery': (['scpCottonTreeSmallLilac'] * 3 + ['scpLollipopBlue', 'scpLollipopStar'], 10,
                ['scpCandyJarStars', 'scpCreamBulbPlant', 'scpFlowerSmallWhite', 'scpCookieCrumbs', 'scpBushWhiteFlower'], 50),
    'throne': ([], 0, ['scpFlowerSmallPink'], 0),
}


def inside(r, x, y, m=0):
    return r[0] - m <= x <= r[2] + m and r[1] - m <= y <= r[3] + m


def reach(solid):
    seen = [[False] * W for _ in range(H)]
    q = deque([SPAWN]); seen[SPAWN[1]][SPAWN[0]] = True
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < W and 0 <= ny < H and not seen[ny][nx] and not solid[ny][nx]:
                seen[ny][nx] = True; q.append((nx, ny))
    return sum(r.count(True) for r in seen)


def main():
    rows = [l.rstrip('\n') for l in open(ROWS) if l.strip()]
    assert len(rows) == H and all(len(r) == W for r in rows), 'rows.txt must be 120 x 96'
    sizes = json.load(open(SIZES))['props']
    solid = [[c != 'g' for c in r] for r in rows]
    base_reach = reach(solid)
    rnd = random.Random(1412)

    def clear_of_roads(x, y, m):
        return not any(inside(r, x, y, m) for r in ROADS + FIELDS + KEEP_CLEAR) and (x - SPAWN[0]) ** 2 + (y - SPAWN[1]) ** 2 > 49

    def open_around(x, y, rad):
        return all(0 <= x + dx < W and 0 <= y + dy < H and not solid[y + dy][x + dx] for dy in range(-rad, rad + 1) for dx in range(-rad, rad + 1))

    props, decor, feet = [], [], []
    cur = [base_reach]   # walkable tiles reachable from the spawn after the last accepted blocking prop

    # tea set (layout footprints): table x93-104 y56-60, back chairs y56-57, front chairs y62; table-top pieces sort with the table (sortY 61 = its foot line)
    props += [dict(type='scpTeaTable', x=93, y=60), dict(type='scpTeaChairBackL', x=90, y=57), dict(type='scpTeaChairBackR', x=106, y=57),
              dict(type='scpTeaChairFrontL', x=94, y=62), dict(type='scpTeaChairFrontR', x=102, y=62)]
    decor += [dict(type='scpTeaRug', x=99.0, y=62.6, flat=1),
              dict(type='scpTeapot', x=97.6, y=58.2, sortY=61.0, layer=2),
              dict(type='scpDessertStand', x=102.4, y=57.6, sortY=61.0, layer=1),
              dict(type='scpTeaVase', x=93.9, y=57.7, sortY=61.0, layer=1),
              dict(type='scpTeacupA', x=94.6, y=59.3, sortY=61.0, layer=3),
              dict(type='scpTeacupB', x=103.2, y=59.4, sortY=61.0, layer=3)]
    # steam: teapot spout (+3.7 tiles east, 4.3 up of its foot), the two cups (1.3 up)
    emitters = [dict(kind='steam', x=100.7, y=53.2, rate=4.0, size=1.0, sortY=61.0), dict(kind='steam', x=94.8, y=58.0, rate=0.9, size=0.45, sortY=61.0),
                dict(kind='steam', x=103.4, y=58.1, rate=0.7, size=0.45, sortY=61.0)]

    # architecture modules from the art agent (walls, gate, stair, bridges, fences): Tools/data/sweet-citadel1/architecture.json
    # {"props": [{"type", "x", "y"}]} with x, y = bottom-left footprint tile; footW / footH per type in prop-sizes.json. They stand on the
    # layout's R tiles (walls) or lie flat on the walkable deck ("Bridge" in the name, footH 0), so rows and reachability do not change.
    if os.path.exists(ARCH):
        for a in json.load(open(ARCH))['props']:
            props.append(dict(type=a['type'], x=int(a['x']), y=int(a['y'])))
    # map edges: cotton-candy trees and lollipops on the solid border (x 0-1, 118-119, y 0-1), never under the HUD rows or by the east corridor
    edge = ['scpCottonTreeLargePink', 'scpCottonTreeSmallLilac', 'scpCottonTreeLargeLilac', 'scpCottonTreeSmallPink', 'scpLollipopPink']
    spots = [(x, 1) for x in range(3, W - 3, 4) if not 83 <= x <= 118]   # not along the castle facade + [(0, y) for y in range(5, H - 5, 4)] + [(W - 2, y) for y in range(5, H - 5, 4) if not 35 <= y <= 44]
    for i, (x, y) in enumerate(spots):
        if not solid[y][x] or any(inside(r, x, y, 2) for r in KEEP_CLEAR[:1]): continue
        props.append(dict(type=edge[(i * 7) % len(edge)], x=x, y=y))

    # lamps along the main roads, both sides, every ~11 tiles, on the first tile outside the road
    lamp_kinds = ['scpCandyLampTall', 'scpCandyLampShort']
    for (x0, y0, x1, y1) in ROADS[:7]:
        vertical = (y1 - y0) > (x1 - x0)
        span = range(y0 + 3, y1 - 2, 11) if vertical else range(x0 + 3, x1 - 2, 11)
        for i, s in enumerate(span):
            for side in (0, 1):
                x, y = ((x0 - 1, s) if side == 0 else (x1 + 1, s)) if vertical else ((s, y0 - 1) if side == 0 else (s, y1 + 1))
                if not (0 < x < W - 1 and 0 < y < H - 4) or solid[y][x]: continue
                if any(inside(r, x, y) for r in ROADS + FIELDS + KEEP_CLEAR): continue
                if any(abs(x - fx) + abs(y - fy) < 4 for fx, fy, _ in feet): continue
                solid[y][x] = True
                r = reach(solid)
                if r != cur[0] - 1: solid[y][x] = False; continue
                cur[0] = r
                t = lamp_kinds[(i + side) % 2]
                props.append(dict(type=t, x=x, y=y)); feet.append((x, y, t))

    for zone, (bset, bcount, dset, dcount) in THEMES.items():
        z = ZONES[zone]
        placed, tries = 0, 0
        while placed < bcount and tries < 4000:
            tries += 1
            t = rnd.choice(bset)
            fw = BLOCKING[t][0]
            x, y = rnd.randint(z[0] + 1, z[2] - 1 - fw), rnd.randint(z[1] + 2, min(z[3], H - 5))
            tree = 'Tree' in t
            if not clear_of_roads(x, y, 1) or not open_around(x, y, 1): continue
            if any(abs(x - fx) < (5 if tree else 3) and abs(y - fy) < (4 if tree else 3) for fx, fy, _ in feet): continue
            cells = [(x + i, y) for i in range(fw)]
            for cx, cy in cells: solid[cy][cx] = True
            r = reach(solid)
            if r != cur[0] - len(cells):
                for cx, cy in cells: solid[cy][cx] = False
                continue
            cur[0] = r
            props.append(dict(type=t, x=x, y=y)); feet.append((x, y, t)); placed += 1
        placed, tries = 0, 0
        while placed < dcount and tries < 6000:
            tries += 1
            fx, fy = rnd.uniform(z[0] + 1, z[2]), rnd.uniform(z[1] + 1.5, min(z[3] + 1, H - 3.2))
            x, y = int(fx), int(fy - 0.5)
            if not (0 <= x < W and 0 <= y < H) or solid[y][x]: continue
            if not clear_of_roads(x, y, 0): continue
            # decor hugs edges: near a wall / river / blocking prop, or near a road edge (within 2 tiles of a road but not on it)
            near_solid = any(solid[y + dy][x + dx] for dy in (-2, -1, 0, 1, 2) for dx in (-2, -1, 0, 1, 2) if 0 <= x + dx < W and 0 <= y + dy < H)
            near_road = any(inside(r, x, y, 2) for r in ROADS)
            if not (near_solid or near_road) and rnd.random() > 0.15: continue
            if any(abs(fx - d['x']) < 1.2 and abs(fy - d['y']) < 0.9 for d in decor): continue
            decor.append(dict(type=rnd.choice(dset), x=round(fx, 2), y=round(fy, 2), flip=rnd.random() < 0.5)); placed += 1

    # grounding (ChatGPT in-game review P0-06, 14/12): small flowers / grass / crumbs at the feet of trees, lollipops, canes, lamps, fences, walls and the
    # tea set, so nothing stands on bare floor like a sticker. Render-only decor; never on the river, a road, a field, the spawn or the gate.
    clumps = ['scpClump%02d' % i for i in range(1, 7) if 'scpClump%02d' % i in sizes]
    crumbs = ['scpClumpCrumb%02d' % i for i in range(1, 7) if 'scpClumpCrumb%02d' % i in sizes]
    stones = ['scpBankStone%02d' % i for i in range(1, 11) if 'scpBankStone%02d' % i in sizes]
    foot_sets = {'grass': clumps * 2 + ['scpFlowerSmallPink', 'scpFlowerSmallWhite', 'scpFlowerPatchPink', 'scpLeafyBush'],
                 'floor': crumbs * 2 + ['scpCookieCrumbs', 'scpCrumbStar', 'scpCrumbHeart', 'scpFlowerPatchPink'] + clumps[:2]}
    def zone_of(x, y):
        return 'grass' if inside(ZONES['garden'], x, y) or inside(ZONES['bakery'], x, y) else 'floor'
    grounded = 0
    for p in props:
        t = p['type']
        if not any(k in t for k in ('Tree', 'Lollipop', 'CandyCane', 'Lamp', 'Fence', 'CandyWall', 'CandyTower', 'TeaTable', 'TeaChair', 'RoyalBakery', 'ChessHorse')): continue
        fw = BLOCKING.get(t, (int(sizes.get(t, {}).get('footW', 1)), 0))[0]
        n = 3 if ('Tree' in t or 'TeaTable' in t or 'RoyalBakery' in t) else 2
        if 'TeaTable' in t or 'RoyalBakery' in t: n = 6
        for _ in range(n):
            fx = p['x'] + fw / 2 + rnd.uniform(-0.6 - fw / 2, 0.6 + fw / 2)
            fy = p['y'] + 1 + rnd.uniform(-0.15, 0.55)
            x, y = int(fx), int(fy - 0.5)
            if not (1 <= x < W - 1 and 1 <= y < H - 4) or rows[y][x] == 'w': continue
            if any(inside(r, x, y) for r in ROADS + FIELDS + KEEP_CLEAR[1:4] + KEEP_CLEAR[5:6]): continue
            decor.append(dict(type=rnd.choice(foot_sets[zone_of(x, y)]), x=round(fx, 2), y=round(fy, 2), flip=rnd.random() < 0.5)); grounded += 1
    # river banks (ChatGPT P0-04): cookie bank stones half over the 'w' edge (they hide the straight tile border) + clumps / gumdrops on the land side
    for y in range(3, H - 4):
        for x in range(1, W - 1):
            if rows[y][x] != 'w': continue
            for dx in (-1, 1):
                nx = x + dx
                if rows[y][nx] != 'g' or any(inside(r, nx, y) for r in ROADS + KEEP_CLEAR[1:4]): continue
                if stones and rnd.random() < 0.8:   # a stone on the edge line (x between the tiles), most rows
                    decor.append(dict(type=rnd.choice(stones), x=round(nx + (0.5 - dx * 0.5) + rnd.uniform(-0.2, 0.2), 2), y=round(y + rnd.uniform(0.5, 1.0), 2),
                                      flip=rnd.random() < 0.5)); grounded += 1
                if rnd.random() < 0.45:
                    decor.append(dict(type=rnd.choice((clumps or ['scpFlowerPatchPink']) + ['scpGumdropPlantPink', 'scpCreamBulbPlant']),
                                      x=round(nx + 0.5 + dx * rnd.uniform(0.1, 0.45), 2), y=round(y + rnd.uniform(0.6, 1.0), 2), flip=rnd.random() < 0.5)); grounded += 1
    print('grounding decor', grounded)

    final = reach(solid)
    print('blocking props', len(props), 'decor', len(decor), 'emitters', len(emitters), 'reach', final, 'of', base_reach, '- blocked feet', base_reach - final)
    if '--check' in sys.argv: return

    with open(OUT_JSON, 'w', encoding='utf-8') as f:
        f.write('{\n"note": "GENERATED by Tools/place-sweet-citadel1-props.py. props: blocking MapProp (x, y = bottom-left footprint tile); decor: render only (x = foot centre, y = foot line, tiles from the top-left); emitters: steam (x, y = source point)",\n')
        f.write('"props": [\n' + ',\n'.join(json.dumps(p) for p in props) + '\n],\n')
        f.write('"decor": [\n' + ',\n'.join(json.dumps(d) for d in decor) + '\n],\n')
        f.write('"emitters": [\n' + ',\n'.join(json.dumps(e) for e in emitters) + '\n]\n}\n')

    lines = []
    for t in sorted(sizes):
        s = sizes[t]
        fw, fh = BLOCKING.get(t, (int(s.get('footW', 1)), int(s.get('footH', 0))))
        lines.append('            { "%s", new PropDef(%.2ff, %.2ff, %d, %d) },' % (t, s['tilesW'], s['tilesH'], fw, fh))
    cs = '''using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>
    /// PropDefs of Sweet Citadel map 1 (GENERATED by Tools/place-sweet-citadel1-props.py from Tools/data/sweet-citadel1/prop-sizes.json; art
    /// Sprites/village/props/scp*.png at 64 px / tile, foot at the bottom centre). Trees, lollipops, canes, lamps, the big cookie rock and the cart block
    /// their foot (ellipse in PropCollisionShapeOverrides); the tea table and chairs block the layout footprints; the rest is walk-through decor.
    /// VillagePropDefs.TryGet falls back to this table.
    /// </summary>
    public static class SweetCitadelPropDefs
    {
        static readonly Dictionary<string, PropDef> Defs = new Dictionary<string, PropDef>
        {
%s
        };

        public static bool TryGet(string type, out PropDef def) { return Defs.TryGetValue(type, out def); }
    }
}
''' % '\n'.join(lines)
    open(OUT_CS, 'w', encoding='utf-8', newline='\n').write(cs)

    try:
        from PIL import Image, ImageDraw
        S = 8
        im = Image.new('RGB', (W * S, H * S))
        d = ImageDraw.Draw(im)
        for y in range(H):
            for x in range(W):
                c = rows[y][x]
                d.rectangle([x * S, y * S, x * S + S - 1, y * S + S - 1], fill=(240, 220, 190) if c == 'g' else (110, 60, 40) if c == 'w' else (70, 60, 70))
        for r in FIELDS: d.rectangle([r[0] * S, r[1] * S, (r[2] + 1) * S - 1, (r[3] + 1) * S - 1], outline=(40, 120, 60), width=2)
        for dd in decor: d.ellipse([dd['x'] * S - 2, dd['y'] * S - 2, dd['x'] * S + 2, dd['y'] * S + 2], fill=(60, 120, 230))
        for p in props:
            fw, fh = BLOCKING.get(p['type'], (int(sizes.get(p['type'], {}).get('footW', 1)), int(sizes.get(p['type'], {}).get('footH', 0))))
            col = (240, 200, 0) if 'Lamp' in p['type'] else (220, 30, 30)
            fh = max(1, fh)
            d.rectangle([p['x'] * S, (p['y'] - fh + 1) * S, (p['x'] + fw) * S - 1, (p['y'] + 1) * S - 1], fill=col)
        im.save(PREVIEW)
    except ImportError:
        pass
    print('wrote', OUT_JSON, OUT_CS)


if __name__ == '__main__':
    main()
