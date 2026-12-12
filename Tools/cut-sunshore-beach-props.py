"""Sunshore Beach plants: cut the ChatGPT tree sheet (magenta key, base at the bottom) and place them per ChatGPT's coordinate table.

Sheet docs/reference/art-direction/beach-tone/sunshore-beach/sunshore-trees-sprite-sheet-chatgpt.png, 4 bands of 3 or 6 sprites:
  band 1: 3 tall palms (symbol 1), 3 low palms (2)     band 2: 3 palms on a rock (3), 3 big bushes (4)
  band 3: 3 low bushes (5), 3 grass tufts (6)          band 4: 3 flower clumps (7)
Each sprite: colour-to-alpha against the sheet's own magenta (minimal alpha, colour un-mixed, so the fringe keeps the leaf colour instead of a
pink halo), trimmed, scaled to its height in tiles (64 px / tile, MapScenery 4 px per unit), pivot = bottom centre (the PNG's bottom row).
-> Assets/Resources/Sprites/village/props/ssb<Kind><A|B|C>.png

Placement: sunshore-plant-coordinates.csv (104 rows, chunks 2-4; world_x_3072 / world_y_2048 = the plant's base on the joined picture).
The variant is picked by a hash of the id so neighbours differ. A plant whose base tile is water / rock in the rows is still placed when it
is a palm on a rock (they stand on the rock mesas by design), else it is reported and skipped.
-> Assets/Scripts/Maps/SunshoreBeachPropDefs.cs and SunshoreBeachProps.cs (generated, do not edit by hand).

Usage: python Tools/cut-sunshore-beach-props.py
"""
import csv
import os
import re
import numpy as np
from PIL import Image
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'docs/reference/art-direction/beach-tone/sunshore-beach')
SHEET = os.path.join(SRC, 'sunshore-trees-sprite-sheet-chatgpt.png')
CSV = os.path.join(SRC, 'sunshore-plant-coordinates.csv')
PROPS = os.path.join(REPO, 'Assets/Resources/Sprites/village/props')
DEFS_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SunshoreBeachPropDefs.cs')
PROPS_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SunshoreBeachProps.cs')
MAP_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SunshoreBeachMap.cs')
PX = 3072 / 72

# symbol -> (type stem, height in tiles, solid trunk?)  (names keep "Palm" / "Bush" / "Grass" / "Flower": StaticPropShadows.Classify)
KINDS = {
    1: ('ssbPalmTall', 4.75, True), 2: ('ssbPalmLow', 3.0, True), 3: ('ssbPalmRock', 4.0, True),
    4: ('ssbBushBig', 2.0, False), 5: ('ssbBushLow', 1.25, False), 6: ('ssbGrass', 1.4, False), 7: ('ssbFlowers', 1.0, False),
}
BANDS = [(0, 370, [1, 1, 1, 2, 2, 2]), (370, 690, [3, 3, 3, 4, 4, 4]), (690, 870, [5, 5, 5, 6, 6, 6]), (870, 1024, [7, 7, 7])]


def color_to_alpha(rgb, key):
    """Minimal alpha a and un-mixed colour F with rgb = a*F + (1-a)*key (per pixel)."""
    k = key[None, None, :]
    with np.errstate(divide='ignore', invalid='ignore'):
        ratio = np.where(rgb > k, (rgb - k) / np.maximum(1.0 - k, 1e-6), np.where(rgb < k, (k - rgb) / np.maximum(k, 1e-6), 0.0))
    a = ratio.max(axis=2)
    a = np.where(a < 0.12, 0.0, np.clip((a - 0.12) / 0.80, 0, 1))      # sheet noise -> 0, solid paint -> 1
    f = np.where(a[..., None] > 0, (rgb - (1 - a[..., None]) * k) / np.maximum(a[..., None], 1e-3), 0)
    return a, np.clip(f, 0, 1)


def cut_sheet():
    im = np.asarray(Image.open(SHEET).convert('RGB'), np.float32) / 255
    key = np.median(np.concatenate([im[:8, :8].reshape(-1, 3), im[-8:, -8:].reshape(-1, 3), im[:8, -8:].reshape(-1, 3)]), axis=0)
    a, f = color_to_alpha(im, key)
    # the sheet's magenta is noisy (compression): colour-to-alpha alone leaves a 0.2-0.3 alpha haze everywhere. Solid paint = clearly not
    # magenta (green channel up, or red / blue well down); the soft edge is kept 2 px around it, everything else is cleared.
    core = (im[..., 1] > 0.22) | (im[..., 0] < 0.62) | (im[..., 2] < 0.62)
    core = ndimage.binary_opening(core, iterations=2)
    keep = ndimage.binary_dilation(core, iterations=2)
    # paint inside the core keeps its own colour at full alpha (un-mixing a brown trunk against magenta turned it green, first try);
    # only the 2 px edge ring is un-mixed, and pixels still pink after that are dropped
    edge = keep & ~core
    a = np.where(core, 1.0, np.where(edge, a, 0.0))
    f = np.where(core[..., None], im, f)
    # magenta spill on the outer 3 px of the paint (purple rims on the palm leaves): pull red / blue back to the green level
    ring = core & ~ndimage.binary_erosion(core, iterations=3)
    spill = np.clip(np.minimum(f[..., 0], f[..., 2]) - f[..., 1], 0, 1) * ring
    f = f.copy(); f[..., 0] -= spill * 0.85; f[..., 2] -= spill * 0.85
    pink = edge & (f[..., 1] < 0.45 * np.minimum(f[..., 0], f[..., 2]))
    a = np.where(pink, 0.0, a)
    lab, n = ndimage.label(ndimage.binary_dilation(core, iterations=4))   # 7 merged the third rock palm with the first big bush
    boxes = [s for s in ndimage.find_objects(lab) if (s[0].stop - s[0].start) * (s[1].stop - s[1].start) > 3000]
    out = {}
    for y0, y1, syms in BANDS:
        row = sorted([b for b in boxes if y0 <= (b[0].start + b[0].stop) / 2 < y1], key=lambda b: b[1].start)
        merged = []                                    # pieces of one sprite (grass blades, a loose seed head) overlap in x: one box
        for b in row:
            if merged and b[1].start < merged[-1][1].stop:
                m = merged[-1]
                merged[-1] = (slice(min(m[0].start, b[0].start), max(m[0].stop, b[0].stop)), slice(m[1].start, max(m[1].stop, b[1].stop)))
            else:
                merged.append(b)
        row = merged
        if len(row) != len(syms):
            raise SystemExit('band %d-%d: %d sprites, expected %d' % (y0, y1, len(row), len(syms)))
        for i, (b, sym) in enumerate(zip(row, syms)):
            stem, h_tiles, _ = KINDS[sym]
            name = stem + 'ABC'[i % 3]
            sa, sf = a[b], f[b]
            ys, xs = np.nonzero(sa > 0.02)
            sa, sf = sa[ys.min():ys.max() + 1, xs.min():xs.max() + 1], sf[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
            rgba = np.dstack([sf, sa])
            img = Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), 'RGBA')
            th = int(round(h_tiles * 64)); tw = max(8, int(round(img.width * th / img.height)))
            img = premul_resize(img, tw, th)
            img.save(os.path.join(PROPS, name + '.png'), optimize=True)
            out[name] = (tw / 64.0, th / 64.0)
    return out


def premul_resize(img, w, h):
    """Lanczos on premultiplied colour so transparent pixels do not bleed dark / pink into the edge."""
    a = np.asarray(img, np.float32) / 255
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4]
    r = np.dstack([np.asarray(Image.fromarray((pm[..., c] * 65535).astype(np.uint16) if False else (pm[..., c] * 255 + 0.5).astype(np.uint8)).resize((w, h), Image.LANCZOS), np.float32) / 255 for c in range(4)])
    out = r.copy()
    out[..., :3] = np.where(r[..., 3:4] > 1e-3, r[..., :3] / np.maximum(r[..., 3:4], 1e-3), 0)
    return Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA')


def read_rows():
    s = open(MAP_CS, encoding='utf-8').read()
    a = s.index('// BEGIN PAINTED ROWS'); b = s.index('// END PAINTED ROWS')
    return re.findall(r'"([A-Za-z]+)"', s[a:b])


# Vivid repaint (12/12 night): the layout changed, so the CSV positions no longer fit. Plants are placed by rule on the new rows instead
# (docs/map-design-rules.md rules 1-5): along cliff feet, river banks, shore edges and on the painted grass patches; never on the bridge,
# stairs, their approaches, the pier or the start; big open sand (>= 4 tiles from any edge) stays clear for fighting. Palms block a small
# trunk ellipse, so a palm is only kept when blocking its tile does not cut off any walkable tile (flood fill).
JOINED = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-3072.png')
START = (19, 29)
KEEP_CLEAR = [   # (x0, y0, x1, y1) inclusive tiles: ways and their approaches, the pier, the start
    (24, 21, 40, 27),      # river bridge + both landings
    (6, 16, 12, 24),       # west mesa stairs + foot
    (47, 8, 56, 19),       # ruins stairs + foot
    (48, 30, 71, 42),      # pier, stall, crane
    (15, 25, 23, 33),      # start
    (48, 2, 51, 8),        # the way under the arch (a bush stood in it, in-game shot 12/12)
]
PALM_FREE = [(42, 0, 71, 9), (1, 2, 17, 12)]   # temple plateau (a crown over the star ring / pillars), shipwreck + ribs
PALM_SPACING, BUSH_SPACING, SMALL_SPACING = 4.5, 3.0, 2.2


def grass_frac():
    a = np.asarray(Image.open(JOINED).convert('RGB'), np.float32) / 255
    g = (a[..., 1] > a[..., 0] + 0.02) & (a[..., 1] > a[..., 2] + 0.15)
    out = np.zeros((48, 72))
    for ty in range(48):
        for tx in range(72):
            out[ty, tx] = g[int(ty * PX):int((ty + 1) * PX), int(tx * PX):int((tx + 1) * PX)].mean()
    return out


def place(sizes):
    rows = read_rows()
    grid = np.array([list(r) for r in rows])
    walk = grid == 'g'
    lab, _ = ndimage.label(walk)
    walk &= lab == lab[START[1], START[0]]
    edge_dist = ndimage.distance_transform_edt(walk)          # 1 = next to rock / water / map edge
    near_rock = ndimage.binary_dilation(grid == 'R', iterations=1)
    near_water = ndimage.binary_dilation(grid == 'w', iterations=1)
    grass = grass_frac()
    clear = np.zeros_like(walk)
    for x0, y0, x1, y1 in KEEP_CLEAR: clear[y0:y1 + 1, x0:x1 + 1] = True
    rng = np.random.RandomState(1212)
    taken = []                                                # (x, y, spacing)
    blocked = ~walk.copy()

    def free(x, y, sp):
        return all((x - px) ** 2 + (y - py) ** 2 >= sp ** 2 for px, py, ps in taken)   # spacing of the new kind to everything placed

    def keeps_connected(x, y):
        w = walk & ~blocked; w[y, x] = False
        l2, _ = ndimage.label(w)
        return (w & (l2 != l2[START[1], START[0]])).sum() == 0

    props = []
    cand = [(x, y) for y in range(2, 45) for x in range(1, 71) if walk[y, x] and not clear[y, x] and y < 44]
    rng.shuffle(cand)
    # 1. palms: cliff feet / shore edge, edge distance 1-2, tall on sand, low near water
    for x, y in sorted(cand, key=lambda t: -grass[t[1], t[0]]):
        if len([p for p in props if p[0].startswith('ssbPalm')]) >= 22: break
        if not (1 <= edge_dist[y, x] <= 2) or not free(x, y, PALM_SPACING): continue
        if not (near_rock[y, x] or near_water[y, x] or grass[y, x] > 0.25): continue
        if any(a <= x <= c and b <= y <= d for a, b, c, d in PALM_FREE): continue
        if not keeps_connected(x, y): continue
        stem = 'ssbPalmLow' if near_water[y, x] and not near_rock[y, x] else 'ssbPalmTall'
        props.append((stem, x, y)); taken.append((x, y, PALM_SPACING)); blocked[y, x] = True
    # 2. big / low bushes: cliff feet and grass edges (walk-through)
    for x, y in cand:
        if len([p for p in props if p[0].startswith('ssbBush')]) >= 24: break
        if edge_dist[y, x] > 2 or not (near_rock[y, x] or grass[y, x] > 0.3) or not free(x, y, BUSH_SPACING): continue
        props.append(('ssbBushBig' if rng.rand() < 0.45 else 'ssbBushLow', x, y)); taken.append((x, y, BUSH_SPACING))
    # 3. grass tufts + flowers on the painted grass patches, a few at cliff feet
    for x, y in cand:
        if len([p for p in props if p[0] in ('ssbGrass', 'ssbFlowers')]) >= 46: break
        if not (grass[y, x] > 0.35 or (near_rock[y, x] and edge_dist[y, x] <= 1)) or not free(x, y, SMALL_SPACING): continue
        if edge_dist[y, x] > 3: continue
        props.append(('ssbFlowers' if rng.rand() < 0.4 else 'ssbGrass', x, y)); taken.append((x, y, SMALL_SPACING))
    out = []
    for i, (stem, x, y) in enumerate(sorted(props, key=lambda p: (p[2], p[1]))):
        name = stem + 'ABC'[(x * 7 + y * 13) % 3]
        out.append((name, x, y, 'auto%02d' % i, grid[y, x]))
    return out, []

def write_cs(sizes, props):
    defs = '\n'.join('            { "%s", new PropDef(%.2ff, %.2ff, 1, %d) },' % (n, w, h, 1 if KINDS[next(k for k, v in KINDS.items() if n.startswith(v[0]))][2] else 0)
                     for n, (w, h) in sorted(sizes.items()))
    open(DEFS_CS, 'w', encoding='utf-8').write('''using System.Collections.Generic;

namespace ZenoniaProto
{
    /// <summary>
    /// PropDefs of Sunshore Beach (GENERATED by Tools/cut-sunshore-beach-props.py from the ChatGPT tree sheet, art in Sprites/village/props/ssb*.png).
    /// Palms block their trunk tile (a small ellipse, PropCollisionShapeOverrides) so the hero walks behind the crown; bushes, grass and flowers are
    /// walk-through (FootH 0) and lie under the hero like ground. VillagePropDefs.TryGet falls back to this table.
    /// </summary>
    public static class SunshoreBeachPropDefs
    {
        static readonly Dictionary<string, PropDef> Defs = new Dictionary<string, PropDef>
        {
%s
        };

        public static bool TryGet(string type, out PropDef def) { return Defs.TryGetValue(type, out def); }
    }
}
''' % defs)
    body = '\n'.join('            new MapProp("%s", %d, %d), // %s%s' % (n, x, y, i, ' (on rock)' if c == 'R' else '') for n, x, y, i, c in props)
    open(PROPS_CS, 'w', encoding='utf-8').write('''namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach plants (GENERATED by Tools/cut-sunshore-beach-props.py: rule placement on the Vivid repaint's rows, base tile).
    /// SunshoreAmbience makes them sway in the wind (2D only).
    /// </summary>
    public static class SunshoreBeachProps
    {
        public static readonly MapProp[] All =
        {
%s
        };
    }
}
''' % body)


def main():
    sizes = cut_sheet()
    props, skipped = place(sizes)
    write_cs(sizes, props)
    print('%d sprites, %d props placed' % (len(sizes), len(props)))
    for s in skipped: print('skipped', s)


if __name__ == '__main__':
    main()
