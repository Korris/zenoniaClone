"""Sweet Citadel map 1 (sweetCitadel1, 120 x 96): prop placement + prop table (14/12/2026).

Reads  Tools/data/sweet-citadel1/rows.txt                  collision (g walkable, R solid, w chocolate river), art agent, Master Layout V1.0
       Tools/data/sweet-citadel1/prop-sizes.json           size of every scp* PNG (64 px / tile, foot = bottom centre)
Writes Assets/Resources/Data/maps/sweet-citadel1-props.json  placements read by SweetCitadel1Map (blocking props) and SweetCitadelDecor (render only)
       Assets/Scripts/Maps/SweetCitadelPropDefs.cs           PropDef table (sprite size in tiles + blocking footprint)
       Tools/data/sweet-citadel1/props-preview.png            1 px... 8 px / tile check picture (red = blocking foot, blue = decor, yellow = lamp)

Rules (docs/map-design-rules.md): roads, bridges, stairs, fields, boss court, spawn and gate stay clear (1-2 tile margin); decor at road edges,
zone edges and corners; trees / lollipops / canes / lamps block only their foot tile (ellipse, PropCollisionShapeOverrides), every walkable tile
stays connected to the spawn (each blocking prop is rejected when it would cut any tile off). The tea set follows the layout footprints.
Deterministic (fixed seed). Usage: python Tools/place-sweet-citadel1-props.py [--check | --preview]
"""
import json
import math
import numpy as np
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
from sweet_citadel_terrain import road_tiles

LAYOUT = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel/sweet-citadel-1-layout.json')))
SPAWN = LAYOUT['spawn']
ROADS = road_tiles(LAYOUT)
PROFILE = LAYOUT['riverQuarterRows']
FIELDS = [f['rect'] for f in LAYOUT['fields']] + [LAYOUT['boss']['rect']]
KEEP_CLEAR = [LAYOUT['boss']['rect']] + [[a-3,b-1,c+3,d+1] for a,b,c,d in LAYOUT['bridges']]
KEEP_CLEAR += [(82,36,104,49), (21,84,40,92)] + [r[:4] for r in LAYOUT['rooms']] + [(48,35,67,54)]
ZONES = dict(zip(('garden','bakery','courtyard','tea','chess','gallery','throne'),
                 [LAYOUT['zones'][name] for name in ('Candy Rose Garden','Royal Bakery','Biscuit Courtyard',
                  'Mad Tea Plaza','Royal Chess Hall','Sugar Crystal Gallery','Sweet Crown Throne')]))


def near_path(x, y, margin=0):
    px, py, rx, ry = LAYOUT['plaza']
    if ((x-px)/(rx+margin))**2 + ((y-py)/(ry+margin))**2 <= 1:
        return True
    centre, half = PROFILE[y*4+2]
    if abs(x+.5-centre) < half+1.6+margin:
        return True
    return any((x+i,y+j) in ROADS for i in range(-margin,margin+1) for j in range(-margin,margin+1))


# type -> (FootW, FootH); everything else is walk-through (FootH 0). Footprints are 1 tile: the shape (ellipse) sits inside.
BLOCKING = {'scpCottonTreeLargePink': (1, 1), 'scpCottonTreeLargeLilac': (1, 1), 'scpCottonTreeSmallPink': (1, 1), 'scpCottonTreeSmallLilac': (1, 1),
            'scpLollipopPink': (1, 1), 'scpLollipopBlue': (1, 1), 'scpLollipopStar': (1, 1), 'scpCandyCanePink': (1, 1), 'scpCandyCaneLilac': (1, 1),
            'scpCandyLampTall': (1, 1), 'scpCandyLampShort': (1, 1), 'scpCookieRockLarge': (1, 1), 'scpBreadCart': (2, 1),
            'scpSugarGate': (16, 0),   # walk-through: its 16-wide footprint covers the gate lane (x 27-34, row 92); the rows block the pillars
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


def composite_preview(props, decor, sizes):
    """Overview at 16 px/tile, before runtime shadows and ambient effects."""
    from PIL import Image
    preview = os.path.join(REPO, 'Tools/data/sweet-citadel/ground-preview.jpg')
    painted = os.path.join(REPO, 'Assets/ArtLibrary/sweet-citadel/ground-v3-painted/joined-7680.png')
    layout_source = os.path.join(REPO, 'Tools/data/sweet-citadel/sweet-citadel-1-layout.json')
    source = painted if os.path.exists(painted) and os.path.getmtime(painted) >= os.path.getmtime(layout_source) else preview
    canvas = Image.open(source).convert('RGBA')
    if canvas.size != (W * 16, H * 16):
        canvas = canvas.resize((W * 16, H * 16), Image.Resampling.LANCZOS)
    objects = []
    for p in props:
        size = sizes[p['type']]
        foot = p['y'] + 1
        order = 0 if 'Bridge' in p['type'] else foot
        objects.append((order, p['x'] + size.get('footW',1)/2, foot, p))
    for d in decor:
        order = d.get('sortY',0) + d.get('layer',0)*.1
        objects.append((order, d['x'], d['y'], d))
    for _, x, y, p in sorted(objects, key=lambda item: item[0]):
        size = sizes[p['type']]
        k = 16*p.get('scale',1)
        path = os.path.join(REPO, 'Assets/Resources/Sprites/village/props', p['type']+'.png')
        sprite = Image.open(path).convert('RGBA').resize(
            (round(size['tilesW']*k), round(size['tilesH']*k)), Image.Resampling.LANCZOS)
        if p.get('flip'):
            sprite = sprite.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        canvas.alpha_composite(sprite, (round(x*16-sprite.width/2), round(y*16-sprite.height)))
    canvas.convert('RGB').save(os.path.join(os.path.dirname(PREVIEW), 'props-composite-preview.jpg'), quality=94)


def main():
    rows = [l.rstrip('\n') for l in open(ROWS) if l.strip()]
    assert len(rows) == H and all(len(r) == W for r in rows), 'rows.txt must be 120 x 96'
    sizes = json.load(open(SIZES))['props']
    solid = [[c != 'g' for c in r] for r in rows]
    base_reach = reach(solid)
    rnd = random.Random(1412)

    def clear_of_roads(x, y, m):
        return not near_path(x, y, m) and not any(inside(r, x, y, m) for r in FIELDS + KEEP_CLEAR) and (x - SPAWN[0]) ** 2 + (y - SPAWN[1]) ** 2 > 49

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

    # Move the approved tea arrangement as a single group, including steam and sorting.
    left, _, _, bottom = LAYOUT['footprints']['teaTable']
    for item in props + decor + emitters:
        item['x'] = round(item['x'] + left - 93, 2)
        item['y'] = round(item['y'] + bottom - 60, 2)
        if 'sortY' in item:
            item['sortY'] += bottom - 60
    decor.append(dict(type='scpPlazaDecalFlower', x=57, y=44, flat=1))

    # architecture modules from the art agent (walls, gate, stair, bridges, fences): Tools/data/sweet-citadel1/architecture.json
    # {"props": [{"type", "x", "y"}]} with x, y = bottom-left footprint tile; footW / footH per type in prop-sizes.json. They stand on the
    # layout's R tiles (walls) or lie flat on the walkable deck ("Bridge" in the name, footH 0), so rows and reachability do not change.
    if os.path.exists(ARCH):
        for a in json.load(open(ARCH))['props']:
            props.append(dict(type=a['type'], x=int(a['x']), y=int(a['y'])))
    # map edges: cotton-candy trees and lollipops on the solid border (x 0-1, 118-119, y 0-1), never under the HUD rows or by the east corridor
    edge = ['scpCottonTreeLargePink', 'scpCottonTreeSmallLilac', 'scpCottonTreeLargeLilac', 'scpCottonTreeSmallPink', 'scpLollipopPink']
    spots = [(x, 1) for x in range(3, W - 3, 4) if not 65 <= x <= 100]   # not along the castle facade + [(0, y) for y in range(5, H - 5, 4)] + [(W - 2, y) for y in range(5, H - 5, 4) if not 35 <= y <= 44]
    for i, (x, y) in enumerate(spots):
        if near_path(x, y) or not solid[y][x] or any(inside(r, x, y, 2) for r in KEEP_CLEAR[:1]): continue
        props.append(dict(type=edge[(i * 7) % len(edge)], x=x, y=y))

    # lamps along the main roads, both sides, every ~11 tiles, on the first tile outside the road
    lamp_kinds = ['scpCandyLampTall', 'scpCandyLampShort']
    for road in LAYOUT['roads'][:4]:
        points = road['points']
        for i in range(12, len(points)-1, 44):
            a, b = points[i-1], points[i+1]
            angle = math.atan2(b[1]-a[1], b[0]-a[0])
            for side in (-1, 1):
                radius = side * (road['width']/2+1)
                x = int(points[i][0]-radius*math.sin(angle))
                y = int(points[i][1]+radius*math.cos(angle))
                if not (1 < x < W-2 and 1 < y < H-4) or solid[y][x] or not clear_of_roads(x,y,0): continue
                if any(abs(x-fx)+abs(y-fy)<4 for fx,fy,_ in feet): continue
                solid[y][x] = True
                if reach(solid) != cur[0]-1:
                    solid[y][x] = False
                    continue
                cur[0] -= 1
                t = lamp_kinds[(i//44 + (side>0)) % 2]
                props.append(dict(type=t, x=x, y=y)); feet.append((x,y,t))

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
            near_road = near_path(x,y,2)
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
            if near_path(x,y) or any(inside(r, x, y) for r in FIELDS + KEEP_CLEAR[1:4] + KEEP_CLEAR[5:6]): continue
            decor.append(dict(type=rnd.choice(foot_sets[zone_of(x, y)]), x=round(fx, 2), y=round(fy, 2), flip=rnd.random() < 0.5))
    # Both the foot line and the centre of its tile must stay clear of arenas.
    decor = [d for d in decor if not any(inside(r,int(d['x']),int(d['y']-off)) for r in FIELDS for off in (0,.5))]
    # Measure the union of covered intervals along each bank, excluding mouths.
    for side in (-1,1):
        yy = np.arange(len(PROFILE)) / 4
        xx = np.array([x + side*h for x,h in PROFILE])
        arc = np.r_[0, np.cumsum(np.hypot(np.diff(xx), .25))]
        slopes = np.gradient(xx,arc)
        samples = np.arange(0,arc[-1],.02)
        ys = np.interp(samples,arc,yy)
        usable = (ys >= 2) & (ys < 92)
        for _, top, _, bottom in LAYOUT['bridges']:
            usable &= (ys < top-1) | (ys >= bottom+2)
        for plants, target in [(False,.90),(True,.37)]:
            covered = np.zeros(len(samples),bool)
            candidates = list(np.flatnonzero(usable)[::5])
            rnd.shuffle(candidates)
            for i in candidates:
                if covered[i]: continue
                name = rnd.choice(clumps if plants else stones)
                scale = rnd.uniform(.75,1.0)
                size = sizes[name]
                h, w = size['tilesH']*scale, size['tilesW']*scale
                y = ys[i]
                x = np.interp(samples[i],arc,xx)
                x += side*(rnd.uniform(.7,1.12) if plants else rnd.uniform(-.08,.12))
                foot = y+h*.5
                if any(inside(r,int(x),int(v)) for r in FIELDS for v in (foot,foot-.5,y)): continue
                if plants and ((int(x),int(y)) in ROADS or solid[int(y)][int(x)]): continue
                tangent = np.interp(samples[i],arc,slopes)
                span = math.hypot(w*tangent,h*math.sqrt(max(0,1-tangent*tangent)))
                lo, hi = max(0,i-round(span*25)), min(len(samples),i+round(span*25))
                if not usable[lo:hi].all() or covered[lo:hi].mean() > .42: continue
                covered[lo:hi] = True
                decor.append(dict(type=name,x=round(x,3),y=round(foot,3),scale=round(scale,3),flip=rnd.random()<.5))
                if covered.sum() >= target*usable.sum(): break
            ratio = covered.sum()/usable.sum()
            print('bank',side,'plants' if plants else 'stones',round(ratio,3))
            assert (.30 <= ratio <= .45 if plants else .85 <= ratio <= .95)
    final = reach(solid)
    for d in decor:
        assert not any(inside(r,int(d['x']),int(d['y'])) for r in FIELDS)
    assert final == sum(r.count(False) for r in solid)
    for a,b,c,d in FIELDS + LAYOUT['bridges'] + [LAYOUT['eastPortal']]:
        assert all(not solid[y][x] for y in range(b,d+1) for x in range(a,c+1))
    print('blocking props', len(props), 'decor', len(decor), 'emitters', len(emitters), 'reach', final, 'of', base_reach, '- blocked feet', base_reach - final)
    if '--preview' in sys.argv:
        composite_preview(props, decor, sizes)
        return
    if '--check' in sys.argv: return

    with open(OUT_JSON, 'w', encoding='utf-8') as f:
        f.write('{\n"note": "GENERATED by Tools/place-sweet-citadel1-props.py. props: blocking MapProp (x, y = bottom-left footprint tile); decor: render only (x = foot centre, y = foot line, tiles from the top-left); emitters: steam (x, y = source point)",\n')
        f.write('"river": ' + json.dumps([dict(x=x,half=h) for x,h in PROFILE]) + ',\n')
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
