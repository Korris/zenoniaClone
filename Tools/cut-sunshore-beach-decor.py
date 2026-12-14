"""Sunshore v3 beach decor (13/12/2026, user: "bãi biển gì không có vỏ sò, không có ghế bãi biển, không có sao biển"; design + counts by ChatGPT,
docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v3-design-chatgpt.txt section 2).

Sheet (ChatGPT, magenta key) docs/reference/art-direction/vivid-chibi/sunshore-map/v2/v3-beach-decor-sheet-chatgpt.png, 4 rows left to right:
  row 1: deck chairs (ROWS[0] names)   row 2: umbrellas   row 3: shells   row 4: starfish then pebble clusters
Sprites are colour-keyed like the palms (Tools/cut-sunshore-beach-props.py: color_to_alpha + premultiplied resize), scaled to their height in
tiles (64 px / tile sprites; hero drawn 2.4 tiles on this map) -> Assets/Resources/Sprites/village/props/ssd<Name>.png.

Placement on the rows (SunshoreBeachMap.cs): chairs + umbrellas in 10 clusters near ChatGPT's centres, moved to the nearest open sand that is >= 2
tiles from a path / bridge / stairs (KEEP_CLEAR of the palm tool), >= 3 from a monster camp rect and 6 from the start; solid (small ellipse,
PropCollisionShapeOverrides). Shells / starfish / pebbles: walk-through decals (FootH 0, drawn under units), 55 % along the shore (0.5-5 tiles from
water), the rest on open sand, in loose clusters. Every solid prop must keep all walkable tiles connected (flood fill).
-> Assets/Scripts/Maps/SunshoreBeachDecor.cs (PropDefs + MapProp list, generated). SunshoreBeachMap adds them to its Props.

13/12/2026 "Sand Scatter V2.0" (ChatGPT in-game review, docs/reference/art-direction/vivid-chibi/sunshore-map/v2/depth-plants/
sunshore-depth-ingame-review-v2-chatgpt.txt P1.3): the shells / starfish / pebbles left the whole-tile MapProp grid (it read as even, loot-like):
their sprites go to Assets/ArtLibrary/maps/sunshore-beach/sand-decals/ (packed into the ground-cover atlas by Tools/cut-sunshore-beach-props.py)
and they are placed in mixed groups with sub-tile positions, per-kind scale / rotation, mirror and terrain density weights ->
Resources/Data/maps/sunshore-sand-scatter.txt (drawn by Assets/Scripts/Sunshore/SunshoreGroundCover.cs). Run this, then cut-sunshore-beach-props.py.

Usage: python Tools/cut-sunshore-beach-decor.py
"""
import importlib.util
import os
import re
import numpy as np
from PIL import Image
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHEET = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2/v3-beach-decor-sheet-chatgpt.png')
PROPS = os.path.join(REPO, 'Assets/Resources/Sprites/village/props')
SCATTER_DATA = os.path.join(REPO, 'Tools/data/sunshore-beach-master/sunshore-sand-scatter.txt')   # 13/12 split (Beach 1 / Beach 2): master data, Tools/split-sunshore-beach.py writes the two live maps
DECAL_SRC = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sand-decals')   # shells / stars / pebbles (atlas source, not shipped alone)
OUT_CS = os.path.join(REPO, 'Tools/data/sunshore-beach-master/SunshoreBeachDecor.master.txt')
MAP_CS = os.path.join(REPO, 'Tools/data/sunshore-beach-master/rows.txt')
SPAWN_CS = os.path.join(REPO, 'Assets/Scripts/MapSpawnTable.cs')
W, H = 144, 96
# per row: (name stem, height in tiles, solid) for each sprite left to right; a row may hold more sprites than names (extra ones skipped)
ROWS = [
    [('ssdChairRedA', 1.75, 1), ('ssdChairRedB', 1.75, 1), ('ssdChairBlueA', 1.75, 1), ('ssdChairBlueB', 1.75, 1)],
    [('ssdUmbrellaBlueA', 2.55, 1), ('ssdUmbrellaBlueB', 2.55, 1), ('ssdUmbrellaYellowA', 2.55, 1), ('ssdUmbrellaYellowB', 2.55, 1)],
    [('ssdShellPink%s' % c, 0.46, 0) for c in 'ABCD'] + [('ssdShellCream%s' % c, 0.44, 0) for c in 'ABC'] + [('ssdShellSpiral%s' % c, 0.58, 0) for c in 'ABC'],
    [('ssdStarRed%s' % c, 0.57, 0) for c in 'ABCD'] + [('ssdStarPink%s' % c, 0.5, 0) for c in 'AB'] + [('ssdPebbles%s' % c, 0.42, 0) for c in 'ABCDEF'],
]
CLUSTERS = [(28, 22), (30, 32), (31, 45), (38, 55), (43, 62), (46, 72), (53, 78), (99, 76), (112, 73), (126, 48)]   # ChatGPT V3 (tile x, y)
START = (32, 50)
DECALS = {'ssdShell': 230, 'ssdStar': 80, 'ssdPebbles': 180}   # ChatGPT review 13/12: shells +20 %, pebbles +30 %


def palm_tool():
    spec = importlib.util.spec_from_file_location('palms', os.path.join(REPO, 'Tools/cut-sunshore-beach-props.py'))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    return m


def cut(pt):
    im = np.asarray(Image.open(SHEET).convert('RGB'), np.float32) / 255
    key = np.median(np.concatenate([im[:8, :8].reshape(-1, 3), im[-8:, -8:].reshape(-1, 3), im[:8, -8:].reshape(-1, 3)]), axis=0)
    a, f = pt.color_to_alpha(im, key)
    core = (np.abs(im - key[None, None, :]).max(axis=2) > 0.28)
    core = ndimage.binary_opening(core, iterations=1)
    keep = ndimage.binary_dilation(core, iterations=2)
    edge = keep & ~core
    a = np.where(core, 1.0, np.where(edge, a, 0.0)); f = np.where(core[..., None], im, f)
    lab, n = ndimage.label(ndimage.binary_dilation(core, iterations=5))
    boxes = [s for s in ndimage.find_objects(lab) if (s[0].stop - s[0].start) * (s[1].stop - s[1].start) > 300]
    # rows: cluster box centres by y gaps
    boxes.sort(key=lambda b: (b[0].start + b[0].stop) / 2)
    rows, cur, last = [], [], None
    for b in boxes:
        cy = (b[0].start + b[0].stop) / 2
        if last is not None and cy - last > 60 and cur: rows.append(cur); cur = []
        cur.append(b); last = cy
    if cur: rows.append(cur)
    print('sheet rows:', [len(r) for r in rows])
    sizes = {}
    for spec_row, boxes_row in zip(ROWS, rows):
        boxes_row = sorted(boxes_row, key=lambda b: b[1].start)
        for (name, h_tiles, solid), b in zip(spec_row, boxes_row):
            sa, sf = a[b], f[b]
            ys, xs = np.nonzero(sa > 0.02)
            sa, sf = sa[ys.min():ys.max() + 1, xs.min():xs.max() + 1], sf[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
            img = Image.fromarray((np.dstack([sf, sa]) * 255 + 0.5).astype(np.uint8), 'RGBA')
            th = int(round(h_tiles * 64)); tw = max(8, int(round(img.width * th / img.height)))
            decal = solid == 0
            if decal: os.makedirs(DECAL_SRC, exist_ok=True)
            pt.premul_resize(img, tw, th).save(os.path.join(DECAL_SRC if decal else PROPS, name + '.png'), optimize=True)
            if decal and os.path.exists(os.path.join(PROPS, name + '.png')):
                os.remove(os.path.join(PROPS, name + '.png'))                     # V2.0: decals live in the atlas only
                if os.path.exists(os.path.join(PROPS, name + '.png.meta')): os.remove(os.path.join(PROPS, name + '.png.meta'))
            sizes[name] = (tw / 64.0, th / 64.0, solid)
    return sizes


def camps():
    s = open(SPAWN_CS, encoding='utf-8').read()
    out = []   # 13/12 split: Beach 1 keeps the master x, Beach 2 tables are local (master x - 90)
    for table, dx in (('Zone[] SunshoreBeach1 =', 0), ('Zone[] SunshoreBeach2 =', 90)):
        a = s.index(table); b = s.index('};', a)
        out += [(int(m.group(1)) + dx, int(m.group(2)), int(m.group(3)), int(m.group(4))) for m in re.finditer(r'Zone\("\w+", \d+, (\d+), (\d+), (\d+), (\d+),', s[a:b])]
    return out


def place(pt, sizes):
    rows = pt.read_rows(); grid = np.array([list(r) for r in rows])
    walk = grid == 'g'; lab, _ = ndimage.label(walk); walk &= lab == lab[START[1], START[0]]
    water = grid == 'w'
    dist_water = ndimage.distance_transform_edt(~water)
    clear = np.zeros_like(walk)
    for x0, y0, x1, y1 in pt.KEEP_CLEAR: clear[max(0, y0 - 2):y1 + 3, max(0, x0 - 2):x1 + 3] = True
    for x, y, w, h in camps(): clear[max(0, y - 3):y + h + 3, max(0, x - 3):x + w + 3] = True
    yy, xx = np.mgrid[0:H, 0:W]; clear |= (xx - START[0]) ** 2 + (yy - START[1]) ** 2 < 36
    edge = ndimage.distance_transform_edt(walk)
    blocked = ~walk.copy(); props = []
    rng = np.random.RandomState(1313)

    def connected_without(x, y):
        w2 = walk & ~blocked; w2[y, x] = False; l2, _ = ndimage.label(w2)
        return (w2 & (l2 != l2[START[1], START[0]])).sum() == 0

    chairs = [n for n in sizes if 'Chair' in n]; umbrellas = [n for n in sizes if 'Umbrella' in n]
    # ChatGPT review 13/12: clusters of 2 chairs side by side + 1 umbrella behind them (north, 1 tile), clusters 6+ tiles apart, never in a line
    shapes = [((0, 0), (2, 0), (1, -1)), ((0, 0), (1, 1), (0, -1)), ((0, 0), (2, 1), (1, -1)), ((0, 1), (2, 0), (2, -1))]   # chair, chair, umbrella
    anchors = []
    for ci, (cx, cy) in enumerate(CLUSTERS):
        cand = sorted([(abs(x - cx) + abs(y - cy), x, y) for y in range(max(2, cy - 8), min(H - 5, cy + 9)) for x in range(max(1, cx - 8), min(W - 4, cx + 9))])
        for _, x, y in cand:
            if any((x - ax) ** 2 + (y - ay) ** 2 < 36 for ax, ay in anchors): continue
            shape = shapes[ci % len(shapes)]
            cells = [(x + dx, y + dy) for dx, dy in shape]
            if not all(0 <= cx2 < W and 0 <= cy2 < H and walk[cy2, cx2] and not clear[cy2, cx2] and edge[cy2, cx2] >= 2 and not blocked[cy2, cx2] for cx2, cy2 in cells): continue
            ok = True
            for cx2, cy2 in cells:
                if not connected_without(cx2, cy2): ok = False; break
                blocked[cy2, cx2] = True
            if not ok:
                for cx2, cy2 in cells: blocked[cy2, cx2] = False
                continue
            (c1, c2, u) = cells
            props += [(chairs[(ci * 2) % len(chairs)], c1[0], c1[1]), (chairs[(ci * 2 + 1) % len(chairs)], c2[0], c2[1]), (umbrellas[ci % len(umbrellas)], u[0], u[1])]
            anchors.append((x, y)); break
    solid_n = len(props)
    plant_tiles = set((int(m.group(1)), int(m.group(2))) for m in re.finditer(r'new MapProp\("ssb\w+", (\d+), (\d+)\)', open(pt.PROPS_CS, encoding='utf-8').read()))
    used = set((x, y) for _, x, y in props)
    deck = np.zeros_like(walk)
    for x0, y0, x1, y1 in pt.KEEP_CLEAR:
        if not (x0 <= START[0] <= x1 and y0 <= START[1] <= y1): deck[y0:y1 + 1, x0:x1 + 1] = True   # ways / pier / ruins court (not the start beach)
    scatter = scatter_v2(pt, sizes, walk, blocked, deck, plant_tiles, used, dist_water, grid, props)
    return props, solid_n, scatter


# Sand Scatter V2.0 (ChatGPT 13/12): scale range, rotation range per kind; ~10 % at the top size
KIND = {   # prefix: (scale lo, hi, rotation +-deg (360 = free))
    'ssdShellPink': (0.72, 0.95, 35), 'ssdShellCream': (0.68, 0.92, 40), 'ssdShellSpiral': (0.75, 1.00, 30),
    'ssdStar': (0.78, 1.05, 360), 'ssdPebbles': (0.65, 1.00, 45),
}
GROUPS = [   # mixed group templates (75 % of the groups mix kinds)
    ['ssdShellPink', 'ssdPebbles', 'ssdPebbles'], ['ssdStar', 'ssdShellCream', 'ssdPebbles'], ['ssdShellSpiral', 'ssdPebbles', 'ssdPebbles', 'ssdPebbles'],
    ['ssdShellPink', 'ssdShellCream', 'ssdPebbles'], ['ssdPebbles', 'ssdPebbles', 'ssdPebbles'], ['ssdShellCream', 'ssdPebbles'],
    ['ssdStar', 'ssdPebbles'], ['ssdShellPink', 'ssdShellSpiral', 'ssdPebbles', 'ssdStar', 'ssdPebbles'],
]


def scatter_v2(pt, sizes, walk, blocked, deck, plant_tiles, used, dist_water, grid, props):
    """Returns [(name, x, y, scale, flip, rot)]: 92 % of the old decal count, 35 % single / 45 % in groups of 2-3 / 20 % in 4-5 (by object),
    group radius 0.30-0.55 / 0.55-0.90 tile, group centres >= 1.8 tiles apart, density weights by terrain, never on grass / ways / pier."""
    rng = np.random.RandomState(2024)
    total = int(round(sum(DECALS.values()) * 0.92))
    names = {k: sorted(n for n in sizes if n.startswith(k)) for k in KIND}
    gm = pt.grass_mask()
    gf = pt.grass_frac()
    rock = grid == 'R'
    near_rock = ndimage.distance_transform_edt(~rock) <= 1.5
    rim = ndimage.binary_dilation(gf > 0.3, iterations=1) & ~(gf > 0.3)
    chairs = np.zeros_like(walk)
    for n, x, y in props: chairs[max(0, y - 2):y + 3, max(0, x - 2):x + 3] = True
    ways = np.zeros_like(walk)
    for x0, y0, x1, y1 in pt.KEEP_CLEAR: ways[max(0, y0 - 1):y1 + 2, max(0, x0 - 1):x1 + 2] = True
    temple = np.zeros_like(walk); temple[27:34, 100:117] = True               # before the temple stairs
    ok = walk & ~blocked & ~deck & (gf < 0.15)
    for x, y in plant_tiles: ok[y, x] = False
    weight = np.where(ok, 0.70, 0.0)                                           # open sand
    weight = np.where(ok & (dist_water <= 2), 1.35, weight)                   # by the water
    weight = np.where(ok & near_rock & (dist_water > 2), 1.25, weight)        # rock feet
    weight = np.where(ok & rim & (dist_water > 2) & ~near_rock, 1.15, weight) # grass rims
    weight = np.where(ok & chairs, 0.85, weight)
    weight = np.where(ok & ways, 0.45, weight)
    weight = np.where(ok & temple, 0.40, weight)
    tiles = np.argwhere(weight > 0)
    prob = weight[weight > 0]; prob = prob / prob.sum()

    def size_of(k):   # V2.1: 40 / 45 / 15 % BY OBJECT = groups 0.40/1 : 0.45/2.5 : 0.15/4.5 -> 65 / 29 / 6 % of the groups
        r = rng.rand()
        return 1 if r < 0.65 else (rng.randint(2, 4) if r < 0.94 else rng.randint(4, 6))

    out, centres, tries = [], [], 0
    while len(out) < total and tries < 50000:
        tries += 1
        ty, tx = tiles[rng.choice(len(tiles), p=prob)]
        cx, cy = tx + rng.rand(), ty + rng.rand()
        if any((cx - a) ** 2 + (cy - b) ** 2 < 1.8 ** 2 for a, b in centres): continue
        n = size_of(None)
        if n == 1: kinds = [list(KIND)[rng.randint(len(KIND))]]
        else:
            t = GROUPS[rng.randint(len(GROUPS))]
            kinds = (t * 2)[:n] if rng.rand() < 0.75 else [t[0]] * n
            # V2.1: at most 2 main objects (shells / starfish) and 2 pebble sprites (= ~5 visible pebbles) per group; 2 starfish in <= 8 % of groups
            mains = [k for k in kinds if k != 'ssdPebbles'][:2]
            if mains.count('ssdStar') > 1 and rng.rand() > 0.08: mains = [m if i == 0 or m != 'ssdStar' else 'ssdShellCream' for i, m in enumerate(mains)]
            kinds = mains + ['ssdPebbles'] * min(2, kinds.count('ssdPebbles'))
        radius = rng.uniform(0.38, 0.65) if len(kinds) <= 3 else rng.uniform(0.65, 1.00)   # V2.1 radii
        placed = 0
        members = []   # (x, y, half width in tiles)
        used_names = []
        for i, k in enumerate(kinds):
            for _ in range(10):
                ang, rr = rng.uniform(0, 2 * np.pi), (0 if (i == 0 and len(kinds) > 1 and rng.rand() < 0.5) else radius * np.sqrt(rng.rand()))
                x, y = cx + rr * np.cos(ang), cy + rr * np.sin(ang) * 0.8
                ix, iy = int(x), int(y)
                if not (0 <= ix < W and 0 <= iy < H) or not ok[iy, ix]: continue
                if gm[min(gm.shape[0] - 1, int(y * 40)), min(gm.shape[1] - 1, int(x * 40))]: continue   # never on painted grass
                lo, hi, rot = KIND[k]
                sc = hi if rng.rand() < 0.10 else rng.uniform(lo, hi - 0.05)
                choices = [nm for nm in names[k] if nm not in used_names] if rng.rand() > 0.2 else names[k]   # same sprite twice in <= 20 % of groups
                nm = (choices or names[k])[rng.randint(len(choices or names[k]))]
                hw = sizes[nm][0] * sc * 0.5
                # V2.1: 3-9 px gap at 720p between sprites (0.05-0.16 tile); 15 % of pairs may overlap up to 10 % of the smaller width
                gap = rng.uniform(0.05, 0.16) if rng.rand() > 0.15 else -0.1 * 2 * min([hw] + [m[2] for m in members])
                if any(np.hypot(x - mx, (y - my) / 0.8) < hw + mh + gap for mx, my, mh in members): continue
                r = rng.uniform(0, 360) if rot == 360 else rng.uniform(-rot, rot)
                sink = round(rng.uniform(1.0, 2.0), 1) if (k != 'ssdStar' and rng.rand() < 0.30) else 0.0   # 30 %: bottom 1-2 px under the sand
                out.append((nm, round(x, 2), round(y, 2), round(sc, 2), bool(rng.rand() < 0.5), round(r, 1), sink))
                members.append((x, y, hw)); used_names.append(nm)
                placed += 1
                break
        if placed: centres.append((cx, cy))
    return out
    return props, solid_n


def write(sizes, props, scatter):
    defs = '\n'.join('            { "%s", new PropDef(%.2ff, %.2ff, 1, %d) },' % (n, w, h, s) for n, (w, h, s) in sorted(sizes.items()) if s)
    data = ['# Sunshore Sand Scatter V2.1 (GENERATED by Tools/cut-sunshore-beach-decor.py). D type x y scale flip rot shade warm sink_px (fractional tiles, y down)']
    data += ['D %s %.2f %.2f %.2f %d %.1f 1.000 0.000 %.1f' % (n, x, y, k, 1 if f else 0, r, sk) for n, x, y, k, f, r, sk in sorted(scatter, key=lambda c: (c[2], c[1]))]
    open(SCATTER_DATA, 'w', encoding='utf-8', newline='\n').write('\n'.join(data) + '\n')   # text asset: no huge C# initializer (Mono stack, 15:38)
    body = '\n'.join('            new MapProp("%s", %d, %d),' % p for p in sorted(props, key=lambda p: (p[2], p[1])))
    open(OUT_CS, 'w', encoding='utf-8').write('''using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach v3 beach decor (GENERATED by Tools/cut-sunshore-beach-decor.py, 13/12/2026): deck chairs and umbrellas (solid, small ellipse in
    /// PropCollisionShapeOverrides) in clusters at the side of open sand; shells / starfish / pebbles: Resources/Data/maps/sunshore-sand-scatter.txt (Sand Scatter V2.0, drawn by SunshoreGroundCover).
    /// </summary>
    public static class SunshoreBeachDecor
    {
        static readonly Dictionary<string, PropDef> Defs = new Dictionary<string, PropDef>
        {
%s
        };

        public static bool TryGet(string type, out PropDef def) { return Defs.TryGetValue(type, out def); }

        public static readonly MapProp[] All =
        {
%s
        };
    }
}
''' % (defs, body))


def main():
    pt = palm_tool()
    sizes = cut(pt)
    props, solid_n, scatter = place(pt, sizes)
    write(sizes, props, scatter)
    print('%d sprites, %d decor props (%d chairs / umbrellas), %d sand scatter decals' % (len(sizes), len(props), solid_n, len(scatter)))


if __name__ == '__main__':
    main()
