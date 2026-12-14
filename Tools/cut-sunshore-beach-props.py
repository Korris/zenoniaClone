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

13/12/2026 depth pass (ChatGPT depth verdict P1, chat https://chatgpt.com/c/6b1e46c7-df58-83ec-919a-aa567897762b): + "Ground Cover V1.0" sheet
(docs/reference/art-direction/vivid-chibi/sunshore-map/v2/depth-plants/) -> ssc*.png, placed in clusters with sub-tile positions / scale / mirror
(Tools/sunshore_ground_cover.py) -> SunshoreBeachProps.Cover (drawn by Assets/Scripts/Sunshore/SunshoreGroundCover.cs, client only).

Usage: python Tools/cut-sunshore-beach-props.py
"""
import csv
import os
import re
import numpy as np
from PIL import Image
from scipy import ndimage
import sunshore_ground_cover as cover

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'docs/reference/art-direction/beach-tone/sunshore-beach')
SHEET = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2/v3-plants-sheet-chatgpt-1.png')   # v3 (13/12): Vivid repaint, no sticker look (old: SRC/sunshore-trees-sprite-sheet-chatgpt.png)
CSV = os.path.join(SRC, 'sunshore-plant-coordinates.csv')
PROPS = os.path.join(REPO, 'Assets/Resources/Sprites/village/props')
DEFS_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SunshoreBeachPropDefs.cs')
PROPS_CS = os.path.join(REPO, 'Tools/data/sunshore-beach-master/SunshoreBeachProps.master.txt')   # 13/12 split (Beach 1 / Beach 2): master data, Tools/split-sunshore-beach.py writes the two live maps
MAP_CS = os.path.join(REPO, 'Tools/data/sunshore-beach-master/rows.txt')
PX = 40.0                    # v2 (13/12): joined picture 5760 x 3840 = 144 x 96 tiles at 40 px / tile
MW, MH = 144, 96

# symbol -> (type stem, height in tiles, solid trunk?)  (names keep "Palm" / "Bush" / "Grass" / "Flower": StaticPropShadows.Classify)
KINDS = {
    1: ('ssbPalmTall', 3.5, True), 2: ('ssbPalmLow', 2.85, True), 3: ('ssbPalmRock', 2.4, True),   # v3 sheet: band 2 = young palms (name kept)   # v2: palm ~1.3x the hero drawn x1.5 on this map (2.4 tiles, MapUnitScale; ChatGPT 13/12: palm x0.9)
    4: ('ssbBushBig', 1.32, False), 5: ('ssbBushLow', 0.92, False), 6: ('ssbGrass', 0.7, False), 7: ('ssbFlowers', 0.75, False),   # v3: ChatGPT sizes (bush 0.38-0.48 H, low 0.22-0.32 H, grass 0.15-0.27 H, flowers 0.2-0.32 H; H = 2.4 tiles)   # x1.2 (flowers ~0.4 H as in tong-mau)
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
    lab, n = ndimage.label(ndimage.binary_dilation(core, iterations=2))   # 7 merged the third rock palm with the first big bush
    boxes = [s for s in ndimage.find_objects(lab) if (s[0].stop - s[0].start) * (s[1].stop - s[1].start) > 3000]
    out = {}
    for y0, y1, syms in BANDS:
        row = sorted([b for b in boxes if y0 <= (b[0].start + b[0].stop) / 2 < y1], key=lambda b: b[1].start)
        merged = []                                    # pieces of one sprite (grass blades, a loose seed head) overlap in x: one box
        for b in row:
            if merged and b[1].start < merged[-1][1].stop - 0.3 * min(b[1].stop - b[1].start, merged[-1][1].stop - merged[-1][1].start):   # real overlap, not leaf tips grazing (v3 sheet)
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
JOINED = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760-geometry.png')   # 13/12: un-thinned / un-toned picture so grass detection (placement) stays as approved
START = (32, 50)
KEEP_CLEAR = [   # (x0, y0, x1, y1) inclusive tiles: ways and their approaches, the pier, the start (v2 144 x 96, 13/12/2026)
    (83, 73, 88, 78), (18, 5, 23, 8),   # 13/12 split: Beach 1 exit lane approach, Beach 1 start north of the wreck (20,7)
    (60, 40, 77, 47),      # river bridge + both landings
    (58, 62, 76, 67), (56, 71, 74, 77),   # the two stepping-stone fords
    (15, 36, 23, 45),      # west mesa stairs + foot
    (102, 15, 114, 27),    # temple stairs + foot
    (100, 68, 135, 84),    # pier, stall, crane, pearl shells
    (27, 44, 38, 56),      # start (v3: west beach by the big sea)
    (112, 4, 134, 15),     # ruins court (pillars, arch, star ring)
]
PALM_FREE = [(84, 4, 140, 17), (18, 4, 42, 20)]   # temple plateau (a crown over the ruins), shipwreck + ribs (moved v3)
DEPTH = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2/depth-plants')
H_TILES = 2.4                 # hero height on this map (tiles): ChatGPT gives the plant heights in H
COVER_SHEET = os.path.join(DEPTH, 'sunshore-ground-cover-sheet-chatgpt-1.png')
# ChatGPT "Sunshore Beach - Ground Cover V1.0" (text table; the numbers printed in the picture are wrong, ChatGPT said so): heights per variant in H
COVER_ROWS = [
    (40, 270, 'sscBladeGrass', [0.42, 0.48, 0.55, 0.45, 0.60]),     # Tropical Blade Grass
    (270, 460, 'sscRoundleaf', [0.22, 0.28, 0.32, 0.25, 0.35]),     # Roundleaf Sprouts
    (460, 670, 'sscWildflower', [0.30, 0.38, 0.34, 0.26, 0.40]),    # Sunshore Wildflowers
    (670, 880, 'sscCreeper', [0.12, 0.18, 0.15, 0.20, 0.24]),       # Creeping Greens (stay under 0.24 H)
]
COVER_CROP = (320, 0, 1536, 880)                                    # left labels + bottom banner are not sprites
# ChatGPT: "+100 % plant density" and "25-35 % of the grass open between clusters"; doubling the 179 ground plants left the patches almost bare
# (offline preview 13/12), so the clusters fill the grass up to the open-space rule (cluster centres >= COVER_GAP tiles apart) instead.
COVER_DENSITY = None          # None = fill by the spacing rule; a number = that many times the ground plants already placed
COVER_GAP = 0.95             # + 0.25-0.60 random per cluster (centre distance), ChatGPT preview review
# ChatGPT "Sunshore Beach - Grass Edge Transition V1.0" (text table is the truth; the picture's labels / numbers / banner are ignored): heights in H
EDGE_SHEET = os.path.join(DEPTH, 'sunshore-grass-edge-sheet-chatgpt-1.png')
EDGE_ROWS = [
    (40, 240, 'sscEdgeTips', [0.06, 0.08, 0.10, 0.07, 0.11, 0.12]),      # Edge Grass Tips
    (240, 460, 'sscEdgeLeaflets', [0.05, 0.06, 0.07, 0.05, 0.08, 0.09]), # Creeping Leaflets
    (460, 690, 'sscEdgeTufts', [0.09, 0.12, 0.10, 0.14, 0.11, 0.13]),    # Wild Edge Tufts (drawn with flowers: ChatGPT says use sparsely)
]
EDGE_CROP = (370, 0, 1774, 700)
# (stem, pieces per tile of edge, scale range, share leaning toward the sand, foot inset into the grass in tiles): ChatGPT's placement table
# preview review (13/12): 3.6 -> 2.6 pieces per tile of edge (same 1.8 : 1.2 : 0.6 mix), 35-40 % of the edge bare, 20 % of the pieces deeper in
EDGE_K = 2.6 / 3.6
EDGE_RULES = [
    ('sscEdgeTips', 1.8 * EDGE_K, (0.70, 1.15), 0.70, (0.04, 0.08)),
    ('sscEdgeLeaflets', 1.2 * EDGE_K, (0.65, 1.20), 0.80, (0.02, 0.05)),
    ('sscEdgeTufts', 0.6 * EDGE_K, (0.75, 1.10), 0.50, (0.05, 0.10)),
]

PALM_SPACING, BUSH_SPACING, SMALL_SPACING = 4.0, 2.2, 1.5   # denser ground cover (ChatGPT 13/12: grass too empty vs tong-mau)


def grass_frac():
    a = np.asarray(Image.open(JOINED).convert('RGB'), np.float32) / 255
    g = (a[..., 1] > a[..., 0] + 0.02) & (a[..., 1] > a[..., 2] + 0.15)
    out = np.zeros((MH, MW))
    for ty in range(MH):
        for tx in range(MW):
            out[ty, tx] = g[int(ty * PX):int((ty + 1) * PX), int(tx * PX):int((tx + 1) * PX)].mean()
    return out


# 13/12/2026 user rule: "the flower, leaf/bush and palm sprites should only be on the green grass, not growing on bare ground/sand, because that's
# unrealistic". A plant is placed only when its foot point and most of its base footprint lie on painted green grass of the geometry picture.
GRASS_FOOT_MIN = 0.6           # share of the base footprint that must be grass
BASE_W = {'ssbPalm': 0.7, 'ssbBushBig': 1.0, 'ssbBushLow': 0.8, 'ssbGrass': 0.6, 'ssbFlowers': 0.6}   # base footprint width in tiles
BASE_H = 0.35                  # footprint height above the foot point (tiles)


def grass_mask():
    a = np.asarray(Image.open(JOINED).convert('RGB'), np.float32) / 255
    g = (a[..., 1] > a[..., 0] + 0.02) & (a[..., 1] > a[..., 2] + 0.15)
    return ndimage.binary_opening(g, iterations=2)          # painted grass patches, without single green specks


def foot_box(stem, x, y):
    w = next(v for k, v in BASE_W.items() if stem.startswith(k))
    cx, fy = (x + 0.5) * PX, (y + 1) * PX - 2               # foot point: bottom centre of the tile (MapProp anchor), 2 px up
    return int(cx - w * PX / 2), int(fy - BASE_H * PX), int(cx + w * PX / 2), int(fy), (int(cx), int(fy))


def on_grass(gm, stem, x, y):
    x0, y0, x1, y1, (fx, fy) = foot_box(stem, x, y)
    if gm[max(0, fy - 3):fy + 2, max(0, fx - 3):fx + 4].mean() < 0.5: return False   # the foot point itself
    return gm[max(0, y0):y1, max(0, x0):x1].mean() >= GRASS_FOOT_MIN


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
    gm = grass_mask()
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
    cand = [(x, y) for y in range(2, MH - 3) for x in range(1, MW - 1) if walk[y, x] and not clear[y, x]]
    rng.shuffle(cand)
    # 1. palms: on grass near cliff feet / grass edges / shore (edge distance 1-3); low palm near water. Grass only (user rule 13/12).
    for x, y in sorted(cand, key=lambda t: -grass[t[1], t[0]]):
        if len([p for p in props if p[0].startswith('ssbPalm')]) >= 64: break
        if not (1 <= edge_dist[y, x] <= 3) or not free(x, y, PALM_SPACING): continue
        if not on_grass(gm, 'ssbPalm', x, y): continue
        if any(a <= x <= c and b <= y <= d for a, b, c, d in PALM_FREE): continue
        if not keeps_connected(x, y): continue
        stem = 'ssbPalmLow' if near_water[y, x] and not near_rock[y, x] else 'ssbPalmTall'
        props.append((stem, x, y)); taken.append((x, y, PALM_SPACING)); blocked[y, x] = True
    # 2. big / low bushes: on grass, cliff feet and grass edges (walk-through)
    for x, y in cand:
        if len([p for p in props if p[0].startswith('ssbBush')]) >= 150: break   # 13/12 line-weight round 3 (ChatGPT): +35 % plant clumps (was 110)
        if edge_dist[y, x] > 3 or not free(x, y, BUSH_SPACING): continue
        stem = 'ssbBushBig' if rng.rand() < 0.45 else 'ssbBushLow'
        if not on_grass(gm, stem, x, y): continue
        props.append((stem, x, y)); taken.append((x, y, BUSH_SPACING))
    # 3. grass tufts + flowers on the painted grass patches only
    for x, y in cand:
        if len([p for p in props if p[0] in ('ssbGrass', 'ssbFlowers')]) >= 310: break   # 13/12 round 3: +35 % (was 230)
        if not free(x, y, SMALL_SPACING): continue   # walk-through and on grass only: anywhere on the painted grass patches
        stem = 'ssbFlowers' if rng.rand() < 0.4 else 'ssbGrass'
        if not on_grass(gm, stem, x, y): continue
        props.append((stem, x, y)); taken.append((x, y, SMALL_SPACING))
    out = []
    for i, (stem, x, y) in enumerate(sorted(props, key=lambda p: (p[2], p[1]))):
        name = stem + 'ABC'[(x * 7 + y * 13) % 3]
        out.append((name, x, y, 'auto%02d' % i, grid[y, x]))
    return out, []

COVER_SRC = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/ground-cover')        # single cut sprites (preview / review, not shipped)
COVER_ATLAS = os.path.join(PROPS, 'sunshore-ground-cover-atlas.png')                          # shipped: one texture so the cover batches
DECAL_SRC = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sand-decals')          # cut by Tools/cut-sunshore-beach-decor.py


def cut_cover():
    """Cuts the ChatGPT cover sheets, writes the single sprites to COVER_SRC and packs them into COVER_ATLAS (shelf packing, 2 px gaps).
    Returns sizes {name: (w_tiles, h_tiles)} and rects [(name, x, y_from_bottom, w, h)] in atlas pixels (Unity rect convention)."""
    os.makedirs(COVER_SRC, exist_ok=True)
    rows = [(y0, y1, [(stem + 'ABCDE'[i], h * H_TILES) for i, h in enumerate(hs)]) for y0, y1, stem, hs in COVER_ROWS]
    out = cover.cut_blue_sheet(COVER_SHEET, COVER_CROP, rows, premul_resize)
    if os.path.exists(EDGE_SHEET):
        erows = [(y0, y1, [(stem + 'ABCDEF'[i], h * H_TILES) for i, h in enumerate(hs)]) for y0, y1, stem, hs in EDGE_ROWS]
        out.update(cover.cut_blue_sheet(EDGE_SHEET, EDGE_CROP, erows, premul_resize, join=14))
    for name, (w, h, img) in out.items():
        img.save(os.path.join(COVER_SRC, name + '.png'), optimize=True)
    # Sand Scatter V2.0 (13/12): the shells / starfish / pebbles of Tools/cut-sunshore-beach-decor.py are drawn from this atlas too (sub-tile, rotated)
    for f in sorted(os.listdir(DECAL_SRC)) if os.path.isdir(DECAL_SRC) else []:
        if f.endswith('.png'):
            im = Image.open(os.path.join(DECAL_SRC, f)).convert('RGBA')
            out[f[:-4]] = (im.width / 64.0, im.height / 64.0, im)
    for n, im in cover.make_grains().items():                 # sand micro detail (ChatGPT palette, P1.4)
        out[n] = (im.width / 64.0, im.height / 64.0, im)
    names = sorted(out, key=lambda n: -out[n][2].height)
    aw, x, y, shelf, place = 512, 2, 2, 0, {}
    for n in names:
        im = out[n][2]
        if x + im.width + 2 > aw: x, y, shelf = 2, y + shelf + 2, 0
        place[n] = (x, y); x += im.width + 2; shelf = max(shelf, im.height)
    ah = 1
    while ah < y + shelf + 2: ah *= 2
    atlas = Image.new('RGBA', (aw, ah), (0, 0, 0, 0))
    rects = []
    for n in sorted(place):
        im = out[n][2]; px, py = place[n]
        atlas.paste(im, (px, py))
        rects.append((n, px, ah - py - im.height, im.width, im.height))
    atlas.save(COVER_ATLAS, optimize=True)
    global COVER_IMAGES
    COVER_IMAGES = {n: img for n, (_, _, img) in out.items()}
    return {n: (w, h) for n, (w, h, _) in out.items()}, rects


def place_cover(props, cov_sizes):
    """Ground Cover V1.1 clusters + their dark patches, Grass Edge V1.1 pieces, palm-foot clumps, sand grains (ChatGPT in-game review V2.0, 13/12)."""
    gm = grass_mask()
    ground = [p for p in props if not p[0].startswith('ssbPalm')]
    feet = [(x + 0.5, y + 1.0) for _, x, y, _, _ in ground]
    n = int(round(len(ground) * COVER_DENSITY)) if COVER_DENSITY else 10 ** 6
    plain = {k: v for k, v in cov_sizes.items() if k[3:].startswith(('BladeGrass', 'Roundleaf', 'Wildflower', 'Creeper'))}
    plants, patches = cover.place_cover(gm, plain, KEEP_CLEAR, feet, n, np.random.RandomState(1313), COVER_GAP)
    edges = cover.place_edges(gm, {k: v for k, v in cov_sizes.items() if k.startswith('sscEdge')}, {k: v for k, v in COVER_IMAGES.items() if k.startswith('sscEdge')},
                              KEEP_CLEAR, EDGE_RULES, np.random.RandomState(1414))
    palms = [(x, y) for name, x, y, _, _ in props if name.startswith('ssbPalm')]
    foot = cover.place_palm_foot(gm, cov_sizes, palms, np.random.RandomState(1515))
    # sand micro detail: open walkable sand tiles (rows 'g', painted grass < 15 % of the tile, not a way / pier); "near" = next to rock / water / grass
    grid = np.array([list(r) for r in read_rows()])
    gf = grass_frac()
    sand = (grid == 'g') & (gf < 0.15)
    for x0, y0, x1, y1 in KEEP_CLEAR: sand[y0:y1 + 1, x0:x1 + 1] = False
    near = ndimage.binary_dilation((grid == 'R') | (gf > 0.3), iterations=1)
    grains = cover.place_grains(sand, near, [k for k in cov_sizes if k.startswith('sscGrain')], np.random.RandomState(1616))
    print('cover plants %d (%d patches), edge pieces %d, palm-foot clumps %d, sand grains %d' % (len(plants), len(patches), len(edges), len(foot), len(grains)))
    return plants + edges, patches, foot, grains


COVER_DATA = os.path.join(REPO, 'Tools/data/sunshore-beach-master/sunshore-ground-cover.txt')   # 13/12 split (Beach 1 / Beach 2): master data, Tools/split-sunshore-beach.py writes the two live maps


def data_line(tag, c):
    """One plant line: TAG type x y scale flip rot shade warm sort (fractional tiles, y down)."""
    name, x, y, sc, fl = c[:5]
    rot, shade, warm, sort = (list(c[5:]) + [0.0, 1.0, 0.0, 0.0][len(c) - 5:])[:4]
    return '%s %s %.2f %.2f %.2f %d %.1f %.3f %.3f %d' % (tag, name, x, y, sc, 1 if fl else 0, rot, shade, warm, sort)


def write_cover_data(cover_plants, rects, patches, foot, grains):
    """Resources/Data/maps/sunshore-ground-cover.txt (read by SunshoreGroundCover, client only): S atlas rects, C cover + edge pieces, M sand grains,
    F palm-foot clumps, P cluster dark patches. NOT C# initializers: ~9000 `new` in one static constructor overflowed Mono's stack (build 15:38)."""
    lines = ['# Sunshore ground cover (GENERATED by Tools/cut-sunshore-beach-props.py). S name x y w h | C/M/F type x y scale flip rot shade warm sort | P x y rx ry']
    lines += ['S %s %d %d %d %d' % r for r in rects]
    lines += [data_line('C', c) for c in sorted(cover_plants, key=lambda c: (c[2], c[1]))]
    lines += [data_line('M', c) for c in sorted(grains, key=lambda c: (c[2], c[1]))]
    lines += [data_line('F', c) for c in foot]
    lines += ['P %.2f %.2f %.2f %.2f' % q for q in patches]
    open(COVER_DATA, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')


def write_cs(sizes, props, cover_plants=(), cover_rects=(), patches=(), foot=(), grains=()):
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
    /// SunshoreAmbience makes them sway in the wind (2D only). The ground cover / grass-edge / sand-grain / palm-foot layers (13/12 depth pass) are
    /// NOT here: Resources/Data/maps/sunshore-ground-cover.txt, read by SunshoreGroundCover (client only, the server never needs them).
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
    write_cover_data(cover_plants, cover_rects, patches, foot, grains)



def main():
    sizes = cut_sheet()
    props, skipped = place(sizes)
    cov_sizes, cov_rects = cut_cover()
    cover_plants, patches, foot, grains = place_cover(props, cov_sizes)
    write_cs(sizes, props, cover_plants, cov_rects, patches, foot, grains)
    print('%d sprites, %d props placed, %d atlas sprites, %d cover plants' % (len(sizes), len(props), len(cov_sizes), len(cover_plants)))
    for s in skipped: print('skipped', s)


if __name__ == '__main__':
    main()
