"""Sweet Citadel map 2 V5.0 layout (96 x 96 tiles) from ChatGPT's layout JSON (16/12/2026, user: "map gì mà đi thẳng lên
cái là xong map"). Rule 36 step 1 of docs/map-design-rules.md: build rows + colour guide and check the layout in code.

  python Tools/build-sweet-citadel-v5-map2-layout.py [layout.json]

Input  docs/reference/art-direction/sweet-citadel-map/concept-match/v5-map2-layout-chatgpt.txt (JSON)
Output Tools/data/sweet-citadel-v5/map2/: rows.txt (g walkable, R solid), layout.json (input + check results),
       guide-16.png (16 px/tile), guide-64.png (64 px/tile)
Walkable = roads + field traversals + fields + safe / reward / boss / walkable-grass zones + castle stairs,
minus the castle solid footprint; every other tile (grass, dense groves) is solid, edges solid except the portals.
"""
import json
import os
import sys
from collections import deque

import numpy as np
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    REPO, 'docs/reference/art-direction/sweet-citadel-map/concept-match/v5-map2-layout-chatgpt.txt')
OUT = os.path.join(REPO, 'Tools/data/sweet-citadel-v5/map2')
SS = 4                                    # sub-samples per tile edge for the material raster

# material ids -> guide colours
MAT = {'grass': 0, 'decor': 1, 'road': 2, 'side': 3, 'dirt': 4, 'field': 5, 'safe': 6, 'boss': 7, 'reward': 8,
       'clearing': 9, 'castle': 10, 'stairs': 11, 'checker': 12}
COL = {0: (150, 196, 110), 1: (88, 140, 72), 2: (246, 222, 186), 3: (238, 214, 172), 4: (214, 170, 110),
       5: (236, 196, 120), 6: (180, 214, 236), 7: (240, 172, 194), 8: (178, 204, 196), 9: (206, 226, 166),
       10: (140, 92, 120), 11: (236, 170, 196), 12: (246, 214, 222)}
FIELD_COL = {'MacaronHopper': (246, 214, 130), 'SugarKnight': (232, 176, 110), 'RoyalCakeGolem': (214, 180, 230)}
WALK = {2, 3, 4, 5, 6, 7, 8, 9, 11, 12}


def poly_mask(poly, w, h, s):
    im = Image.new('L', (w*s, h*s), 0)
    ImageDraw.Draw(im).polygon([(x*s, y*s) for x, y in poly], fill=1)
    return np.asarray(im, bool)


def stroke_mask(pts, width, w, h, s):
    """pixels within width/2 of the polyline (sub-sample centres)."""
    yy, xx = np.mgrid[0:h*s, 0:w*s]
    px, py = (xx + .5) / s, (yy + .5) / s
    d = np.full(px.shape, 1e9)
    for (x0, y0), (x1, y1) in zip(pts[:-1], pts[1:]):
        vx, vy = x1 - x0, y1 - y0
        L = vx*vx + vy*vy or 1e-9
        t = np.clip(((px - x0)*vx + (py - y0)*vy) / L, 0, 1)
        d = np.minimum(d, np.hypot(px - (x0 + t*vx), py - (y0 + t*vy)))
    return d <= width / 2


def rect_mask(r, w, h, s):
    m = np.zeros((h*s, w*s), bool)
    x0, y0, x1, y1 = r
    m[int(round(y0*s)):int(round(y1*s)), int(round(x0*s)):int(round(x1*s))] = True
    return m


def build(L):
    W, H = L['map']['width'], L['map']['height']
    m = np.zeros((H*SS, W*SS), np.uint8)
    zk = {'safe': 6, 'boss': 7, 'reward': 8, 'walkable_grass': 9, 'decor': 1}
    for z in L['zones']:
        if z['kind'] == 'decor':
            m[poly_mask(z['polygon'], W, H, SS)] = 1
    for z in L['zones']:
        if z['kind'] != 'decor':
            m[poly_mask(z['polygon'], W, H, SS)] = zk[z['kind']]
    for f in L['fields']:
        m[poly_mask(f['polygon'], W, H, SS)] = 5
    for r in L['roads']:
        m[stroke_mask(r['polyline'], r['width'], W, H, SS)] = 2 if r['kind'] in ('main', 'exit') else 3
    for t in L.get('field_traversals', []):
        m[stroke_mask(t['polyline'], t['width'], W, H, SS)] = 4
    for lm in L['landmarks']:
        if lm.get('terrain') == 'checkerboard':
            cx, cy = lm['center']; rr = lm['radius']
            yy, xx = np.mgrid[0:H*SS, 0:W*SS]
            m[np.hypot((xx+.5)/SS - cx, (yy+.5)/SS - cy) <= rr] = 12
    castle = next(lm for lm in L['landmarks'] if lm['id'] == 'L01')
    vis = rect_mask(castle['visual_rect'], W, H, SS)
    sol = rect_mask(castle['solid_rect'], W, H, SS)
    m[vis & ~np.isin(m, [7])] = 10          # castle picture over grass; the arena keeps its marble
    m[sol] = 10
    m[rect_mask(castle['stairs_walkable_rect'], W, H, SS)] = 11
    return m


def tile_rows(m, L):
    W, H = L['map']['width'], L['map']['height']
    sub = m.reshape(H, SS, W, SS).transpose(0, 2, 1, 3).reshape(H, W, SS*SS)
    walk = np.isin(sub, list(WALK)).mean(2) >= .5
    castle = next(lm for lm in L['landmarks'] if lm['id'] == 'L01')
    x0, y0, x1, y1 = castle['solid_rect']
    walk[y0:y1, x0:x1] = False
    sx0, sy0, sx1, sy1 = castle['stairs_walkable_rect']
    walk[sy0:sy1, sx0:sx1] = True
    walk[0, :] = walk[-1, :] = False
    walk[:, 0] = walk[:, -1] = False
    for p in L['portals']:                    # reopen the portal edge tiles
        xs, ys = p['tile_range']['x'], p['tile_range']['y']
        walk[ys[0]:ys[1]+1, xs[0]:xs[1]+1] = True
    return walk


def flood(walk, start):
    H, W = walk.shape
    seen = np.zeros_like(walk)
    q = deque([start]); seen[start[1], start[0]] = True
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x+dx, y+dy
            if 0 <= nx < W and 0 <= ny < H and walk[ny, nx] and not seen[ny, nx]:
                seen[ny, nx] = True; q.append((nx, ny))
    return seen


def bfs_path(walk, a, b):
    H, W = walk.shape
    prev = {a: None}; q = deque([a])
    while q:
        c = q.popleft()
        if c == b:
            break
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (c[0]+dx, c[1]+dy)
            if 0 <= n[0] < W and 0 <= n[1] < H and walk[n[1], n[0]] and n not in prev:
                prev[n] = c; q.append(n)
    if b not in prev:
        return None
    p = [b]
    while prev[p[-1]] is not None:
        p.append(prev[p[-1]])
    return p[::-1]


def checks(L, m, walk):
    W, H = L['map']['width'], L['map']['height']
    res = {}
    pw = next(p for p in L['portals'] if p['edge'] == 'west')
    pe = next(p for p in L['portals'] if p['edge'] == 'east')
    start = (0, 70)
    seen = flood(walk, start)
    res['walkableTiles'] = int(walk.sum())
    res['unreachableWalkable'] = int((walk & ~seen).sum())
    if res['unreachableWalkable']:
        ys, xs = np.nonzero(walk & ~seen)
        res['unreachableSample'] = [[int(x), int(y)] for x, y in list(zip(xs, ys))[:12]]
    # main road continuity: only main/exit roads + traversals + boss arena + stairs
    main_ids = L['navigation']['main_path_order']
    mm = np.zeros((H*SS, W*SS), bool)
    for r in L['roads'] + L.get('field_traversals', []):
        if r['id'] in main_ids:
            mm |= stroke_mask(r['polyline'], r['width'], W, H, SS)
    for z in L['zones']:
        if z['id'] in main_ids:
            mm |= poly_mask(z['polygon'], W, H, SS)
    mt = mm.reshape(H, SS, W, SS).mean((1, 3)) >= .5
    mt &= walk
    boss = tuple(L['boss']['spawn'])
    east = (pe['tile_range']['x'][1], (pe['tile_range']['y'][0] + pe['tile_range']['y'][1]) // 2)
    p1 = bfs_path(mt | _portal_tiles(L, W, H), start, boss)
    p2 = bfs_path(mt | _portal_tiles(L, W, H), boss, east)
    res['mainRouteWestToBoss'] = len(p1) if p1 else None
    res['mainRouteBossToEast'] = len(p2) if p2 else None
    full = bfs_path(walk, start, east)
    res['shortestWalkWestToEastTiles'] = len(full) if full else None
    # fields: free walkable tiles inside each polygon >= 2 x count
    res['fields'] = []
    for f in L['fields']:
        pm = poly_mask(f['polygon'], W, H, SS).reshape(H, SS, W, SS).mean((1, 3)) >= .5
        free = int((pm & walk).sum())
        sp_ok = all(walk[int(y), int(x)] and pm[int(y), int(x)] for x, y in f['spawn'])
        res['fields'].append({'id': f['id'], 'monster': f['monster'], 'count': f['count'], 'freeTiles': free,
                              'ok': free >= 2*f['count'] and sp_ok, 'spawnsInsideWalkable': sp_ok})
    # 5-tile clearance around the entries: no solid tile within 5 tiles of the portal edge cells, inside the map
    res['entries'] = []
    for p in (pw, pe):
        xs, ys = p['tile_range']['x'], p['tile_range']['y']
        bad = []
        for y in range(max(1, ys[0]-5), min(H-1, ys[1]+6)):
            for x in range(max(1, xs[0]-5), min(W-1, xs[1]+6)):
                dx = max(xs[0]-x, 0, x-xs[1]); dy = max(ys[0]-y, 0, y-ys[1])
                if np.hypot(dx, dy) <= 5 and not walk[y, x] and ys[0] <= y <= ys[1]:
                    bad.append([x, y])            # the corridor straight in from the portal must be open
        res['entries'].append({'id': p['id'], 'blockedInFrontRows': bad[:10], 'ok': not bad})
    c = next(lm for lm in L['landmarks'] if lm['id'] == 'L01')
    sx0, sy0, sx1, sy1 = c['stairs_walkable_rect']
    arena = poly_mask(next(z for z in L['zones'] if z['id'] == 'Z03')['polygon'], W, H, SS).reshape(H, SS, W, SS).mean((1, 3)) >= .5
    res['castle'] = {'visual_rect': c['visual_rect'], 'expected': [27, 4, 69, 18], 'rectOk': c['visual_rect'] == [27, 4, 69, 18],
                     'stairsTouchArena': bool(arena[sy1, sx0:sx1].any() or arena[sy1-1, sx0:sx1].any()),
                     'stairsReachable': bool(seen[sy0:sy1, sx0:sx1].all())}
    return res


def _portal_tiles(L, W, H):
    m = np.zeros((H, W), bool)
    for p in L['portals']:
        xs, ys = p['tile_range']['x'], p['tile_range']['y']
        m[ys[0]:ys[1]+1, xs[0]:xs[1]+1] = True
    return m


def guide(L, m, walk, px):
    W, H = L['map']['width'], L['map']['height']
    s = px // SS if px >= SS else 1
    rgb = np.zeros(m.shape + (3,), np.uint8)
    for k, c in COL.items():
        rgb[m == k] = c
    for f in L['fields']:                       # fields by monster colour
        pm = poly_mask(f['polygon'], W, H, SS) & (m == 5)
        rgb[pm] = FIELD_COL.get(f['monster'], COL[5])
    im = Image.fromarray(rgb).resize((W*px, H*px), Image.NEAREST)
    d = ImageDraw.Draw(im)
    for f in L['fields']:
        for x, y in f['spawn']:
            d.ellipse((x*px-px*.35, y*px-px*.35, x*px+px*.35, y*px+px*.35), fill=(80, 50, 40))
    bx, by = L['boss']['spawn']
    d.ellipse((bx*px-px, by*px-px, bx*px+px, by*px+px), fill=(200, 30, 90))
    for lm in L['landmarks']:
        for x, y in lm.get('positions', []) + ([lm['position']] if 'position' in lm else []):
            d.rectangle((x*px-px*.4, y*px-px*.4, x*px+px*.4, y*px+px*.4), fill=(120, 80, 40))
    for p in L['portals']:
        xs, ys = p['tile_range']['x'], p['tile_range']['y']
        d.rectangle((xs[0]*px, ys[0]*px, (xs[1]+1)*px, (ys[1]+1)*px), fill=(40, 120, 230))
    return im


def main():
    L = json.load(open(SRC, encoding='utf-8'))
    os.makedirs(OUT, exist_ok=True)
    m = build(L)
    walk = tile_rows(m, L)
    rows = [''.join('g' if v else 'R' for v in r) for r in walk]
    open(os.path.join(OUT, 'rows.txt'), 'w').write('\n'.join(rows) + '\n')
    res = checks(L, m, walk)
    L['check'] = res
    json.dump(L, open(os.path.join(OUT, 'layout.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    guide(L, m, walk, 16).save(os.path.join(OUT, 'guide-16.png'))
    guide(L, m, walk, 64).save(os.path.join(OUT, 'guide-64.png'))
    print(json.dumps(res, indent=1))


if __name__ == '__main__':
    main()
