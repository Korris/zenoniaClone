"""Sunshore Beach rows (72 x 48): collision read from the joined picture (Tools/build-sunshore-beach-ground.py), then hand overrides.

Classes per pixel (HSV on the 3072 x 2048 joined picture, 42.67 px / tile):
  water  cyan / blue (sea, river, waterfall);  foam = bright, unsaturated (wave wash on the shore, counted as water only next to water)
  rock   every other pixel that is not sand / wood / light stone, in connected blobs >= ROCK_MIN_AREA px (stepping stones and pebbles on
         the sand are smaller, so they stay walk-through: docs/map-design-rules.md rule 3)
Tile = 'w' when water+foam >= 55 %, 'R' when big rock >= 42 %, else 'g' (sand, path, bridge, pier, plateau paving).
Then FORCE_OPEN / FORCE_SOLID (read on the zoomed grid crops), the 3 HUD rows and the map border are solid, and every walkable tile
that the start tile cannot reach is closed (rule 6) and listed so it can be checked.

Writes the rows between `// BEGIN PAINTED ROWS` / `// END PAINTED ROWS` of Assets/Scripts/Maps/SunshoreBeachMap.cs and two review
pictures (solid overlay, full map + 4 zoomed quarters with tile numbers) to plans/261212-2120-sunshore-beach-map/review/.

Usage: python Tools/build-sunshore-beach-rows.py [--no-write]
"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
JOINED = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760-geometry.png')   # 13/12: the un-thinned picture (the game shows the outline-thinned one, Tools/thin-sunshore-ground-outlines.py); the outline pass needs the thick outlines
MAP_CS = os.path.join(REPO, 'Tools/data/sunshore-beach-master/rows.txt')   # 13/12 split (Beach 1 / Beach 2): master data, Tools/split-sunshore-beach.py writes the two live maps
REVIEW = os.path.join(REPO, 'plans/261213-0251-sunshore-v2-scale-repaint/review')
W, H = 144, 96
PX = 40.0                     # v2 (13/12): 144 x 96 tiles at 40 px / tile (5760 x 3840)
START = (32, 50)              # SunshoreBeachMap.StartTx / StartTy (v3 13/12: the west beach by the new big sea)
GROUND_MIN_AREA = int(os.environ.get('GROUND_MIN_AREA', '60000'))
DARK_GROW = int(os.environ.get('DARK_GROW', '3'))
CAP_FRAC = float(os.environ.get('CAP_FRAC', '0.35'))

# (x0, y0, x1, y1) inclusive tile rects, applied in order after the colour pass (read on the zoomed review crops)
FORCE_OPEN = [   # v2 (13/12/2026) 144 x 96, read on plans/261213-0251-sunshore-v2-scale-repaint/review/zoom-*.jpg
    (87, 37, 88, 37),                     # 13/12 split: a lone pebble on open sand read as rock; it was the only way into Beach 1's north-east (east bank under the waterfall) without the Beach 2 columns
    (64, 43, 73, 44),                     # river bridge deck (row 42 back rail / water, row 45 front rail stay solid; front rail = occluder)
    (63, 65, 73, 65),                     # north ford: the three stepping stones across the river
    (59, 74, 71, 74),                     # south ford: three stepping stones
    (106, 18, 110, 23),                   # temple stairs up to the ruins plateau
    (113, 6, 132, 14),                    # ruins court: every low stone / the star ring is walk-through, only the pillar feet below block (rule 11)
    (111, 76, 128, 77), (114, 75, 116, 75), (115, 78, 127, 78), (118, 79, 127, 79), (121, 80, 126, 80),   # pier deck
    (122, 71, 122, 73), (124, 71, 127, 73),   # sand under the crane arm / behind the hanging crate (occluder piece pierCrane)
    (105, 74, 108, 75), (130, 74, 132, 75),   # behind the two big pearl shells (occluder pieces; only their bottom row blocks)
]
FORCE_SOLID = [
    (105, 18, 105, 23), (111, 18, 111, 23),   # temple stair side walls
    (115, 11, 116, 11),                   # ruin pillar 1 foot (body rows 8-10 open: occluder)
    (117, 10, 118, 10), (121, 9, 122, 9), # arch legs (feet); under / behind the arch open, lintel = occluder
    (123, 9, 124, 9), (129, 9, 129, 9),   # pillars 3 and 4 feet
    (131, 13, 132, 13),                   # pillar 5 foot
    (113, 75, 113, 75), (116, 74, 116, 74),   # pier back posts (pier group repainted smaller 13/12: Tools/patch-sunshore-v2-joined.py)
    (117, 72, 121, 75),                   # pier stall (legs, counter, canopy)
    (121, 76, 122, 76), (123, 75, 124, 76), (124, 76, 125, 77),   # barrel, crane base, crate on the deck
    (123, 71, 123, 74), (125, 74, 126, 74),   # crane post, floor under the hanging crate
    (106, 76, 107, 76), (131, 76, 132, 76), (103, 80, 104, 80),   # pearl shells (x0.6 since 13/12): bottom row
]
def classify():
    """Vivid Chibi repaint (12/12 night): every solid thing (rock, cliff face, ruin, wreck, bridge / pier timber, stairs) is drawn as
    small cel-shaded faces closed by a thick dark outline, while sand, grass and plateau tops are big open areas. So: water by colour,
    outlines = very dark pixels (grown 3 px to close small gaps), and every non-water region between outlines smaller than
    GROUND_MIN_AREA px is 'rock'. Stairs / bridge / pier decks come out as rock too and are opened in FORCE_OPEN."""
    a = np.asarray(Image.open(JOINED).convert('RGB'), np.float32) / 255.0
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(axis=2), a.min(axis=2)
    s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    water = (b > r + 0.16) & (b >= g - 0.02) & (s > 0.28)
    foam = (s < 0.16) & (mx > 0.86)
    dark = ndimage.binary_dilation(mx < 0.42, iterations=DARK_GROW)
    free = ~dark & ~water & ~foam
    lab, n = ndimage.label(free)
    sizes = ndimage.sum(free, lab, index=np.arange(1, n + 1))
    big = np.zeros(n + 1, bool); big[1:] = sizes >= GROUND_MIN_AREA
    ground = big[lab]
    ground = ndimage.binary_dilation(ground, iterations=DARK_GROW + 1) & ~water   # outlines of pebbles / grass edges inside the ground
    rock = ~ground & ~water & ~foam
    if os.environ.get('TEXTURE_PASS', '1') == '1':
        rock |= textured(a, water)
    return water, foam, rock


TEX_STD = float(os.environ.get('TEX_STD', '0.075'))
TEX_MIN_AREA = int(os.environ.get('TEX_MIN_AREA', '2400'))


def textured(a, water):
    """v2 (13/12): the pale, sunlit cliff faces of the temple plateau / west mesa are as light as the sand and their outline is broken
    along the top edge, so the outline pass reads them as ground (the hero walked up the face in the first rows). Sand and grass are
    flat (tile colour std 0.01-0.06), every painted face / timber / stone is busy (0.15-0.32). So: grass recoloured to sand (the grass
    edge dither is not structure), local colour std over 13 px, closed (no hole fill: it filled whole beaches ringed by rocks), blobs < TEX_MIN_AREA px (pebbles, shells) dropped."""
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    grass = (g > r + 0.02) & (g > b + 0.15)
    flat = a.copy()
    flat[grass] = np.median(a[~grass & ~water].reshape(-1, 3), axis=0)
    flat[water] = (0.1, 0.5, 0.8)
    mean = ndimage.uniform_filter(flat, size=(13, 13, 1))
    sq = ndimage.uniform_filter(flat * flat, size=(13, 13, 1))
    std = np.sqrt(np.maximum(sq - mean * mean, 0)).mean(axis=2)
    m = (std > TEX_STD) & ~ndimage.binary_dilation(water, iterations=4)
    m = ndimage.binary_closing(m, iterations=4)
    lab, n = ndimage.label(m)
    sizes = ndimage.sum(m, lab, index=np.arange(1, n + 1))
    keep = np.zeros(n + 1, bool); keep[1:] = sizes >= TEX_MIN_AREA
    return keep[lab]

def tile_frac(mask):
    h, w = mask.shape
    out = np.zeros((H, W))
    for ty in range(H):
        y0, y1 = int(round(ty * PX)), int(round((ty + 1) * PX))
        for tx in range(W):
            x0, x1 = int(round(tx * PX)), int(round((tx + 1) * PX))
            out[ty, tx] = mask[y0:y1, x0:x1].mean()
    return out


def build_grid():
    water, foam, rock = classify()
    fw, ff, fr = tile_frac(water), tile_frac(foam), tile_frac(rock)
    grid = np.full((H, W), 'g')
    near_water = ndimage.binary_dilation(fw > 0.4, iterations=1)
    wet = fw + np.where(near_water, ff, 0)
    grid[wet >= 0.55] = 'w'
    grid[(fr >= 0.42) & (grid != 'w')] = 'R'
    # cap row: the top edge of a rock face is often only 25-40 % rock (the rest the sand behind it), so the hero walked ~1/3 tile up onto
    # the rock (shots 12/12); such a tile right above a solid rock tile is rock too
    cap = (grid == 'g') & (fr >= CAP_FRAC) & np.vstack([grid[1:] == 'R', np.zeros((1, W), bool)])
    grid[cap] = 'R'
    for x0, y0, x1, y1 in FORCE_OPEN: grid[y0:y1 + 1, x0:x1 + 1] = 'g'
    for x0, y0, x1, y1 in FORCE_SOLID: grid[y0:y1 + 1, x0:x1 + 1] = 'R'
    grid[0, :] = np.where(grid[0, :] == 'w', 'w', 'R'); grid[:, 0] = np.where(grid[:, 0] == 'w', 'w', 'R')
    grid[:, W - 1] = np.where(grid[:, W - 1] == 'w', 'w', 'R')
    grid[H - 3:, :] = np.where(grid[H - 3:, :] == 'w', 'w', 'R')   # bottom 3 rows under the HUD (rule 8)
    return grid


def mark_rock_tops(grid):
    """Mesa tops ('T', red in the review, written as 'R'): a sand-coloured tile right above a rock face whose paint is a little paler and
    yellower than the beach (tile medians: top sat ~0.30 hue ~40, beach sat 0.32-0.37 hue 37-39; measured 12/12 after the first in-game
    shot put the hero on a mesa). Repeated upward while the tile above passes too (tops 2-3 rows deep)."""
    a = np.asarray(Image.open(JOINED).convert('RGB'), np.float32) / 255.0
    mx, mn = a.max(axis=2), a.min(axis=2)
    s = (mx - mn) / np.maximum(mx, 1e-6)
    hue = np.where(mx == a[..., 0], 60 * (a[..., 1] - a[..., 2]) / np.maximum(mx - mn, 1e-6), -1)
    med_s, med_h = np.zeros((H, W)), np.zeros((H, W))
    for ty in range(H):
        for tx in range(W):
            y0, y1, x0, x1 = int(ty * PX), int((ty + 1) * PX), int(tx * PX), int((tx + 1) * PX)
            med_s[ty, tx] = np.median(s[y0:y1, x0:x1]); med_h[ty, tx] = np.median(hue[y0:y1, x0:x1])
    pale = (med_s < TOP_SAT) & (med_h >= 39.5)
    changed = True
    while changed:
        changed = False
        for ty in range(H - 1):
            for tx in range(W):
                if grid[ty, tx] == 'g' and pale[ty, tx] and grid[ty + 1, tx] in 'RT':
                    grid[ty, tx] = 'T'; changed = True


def flood(grid):
    open_ = grid == 'g'
    if not open_[START[1], START[0]]:
        print('PROBLEM start tile %s is solid: no flood fill' % (START,))
        return grid, []
    lab, _ = ndimage.label(open_)
    reach = lab == lab[START[1], START[0]]
    cut = open_ & ~reach
    lab2, n2 = ndimage.label(cut)
    islands = [(int(np.sum(lab2 == i)), tuple(np.argwhere(lab2 == i)[0][::-1])) for i in range(1, n2 + 1)]
    grid[cut] = 'X'                     # closed by the flood fill (orange in the review), written as 'R'
    return grid, islands


def review(grid):
    os.makedirs(REVIEW, exist_ok=True)
    img = Image.open(JOINED).convert('RGB')
    ov = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    col = {'R': (110, 40, 200, 110), 'w': (20, 30, 160, 90), 'X': (255, 120, 0, 130), 'T': (230, 20, 20, 120)}
    for ty in range(H):
        for tx in range(W):
            c = col.get(grid[ty, tx])
            if c: d.rectangle([tx * PX, ty * PX, (tx + 1) * PX - 1, (ty + 1) * PX - 1], fill=c)
    for tx in range(W + 1): d.line([tx * PX, 0, tx * PX, img.height], fill=(0, 0, 0, 40))
    for ty in range(H + 1): d.line([0, ty * PX, img.width, ty * PX], fill=(0, 0, 0, 40))
    full = Image.alpha_composite(img.convert('RGBA'), ov).convert('RGB')
    full.resize((2304, 1536), Image.LANCZOS).save(os.path.join(REVIEW, 'sunshore-solids-full.jpg'), quality=88)
    for qy in range(4):
        for qx in range(4):
            zoom(full, qx * 36, qy * 24, qx * 36 + 36, qy * 24 + 24, 'sunshore-solids-q%d%d.jpg' % (qy, qx))
    if '--zoom' in sys.argv:
        x0, y0, x1, y1 = map(int, sys.argv[sys.argv.index('--zoom') + 1].split(','))
        zoom(full, x0, y0, x1, y1, 'sunshore-solids-zoom.jpg', 64)


def zoom(full, x0, y0, x1, y1, name, t=52):
    """Overlay crop of tiles x0..x1-1, y0..y1-1 at t px / tile, every column / row numbered."""
    font = ImageFont.load_default()
    q = full.crop((int(x0 * PX), int(y0 * PX), int(x1 * PX), int(y1 * PX))).resize(((x1 - x0) * t, (y1 - y0) * t), Image.LANCZOS)
    dq = ImageDraw.Draw(q)
    for i in range(x1 - x0): dq.text((i * t + 2, 2), str(x0 + i), fill=(255, 255, 0), font=font)
    for j in range(y1 - y0): dq.text((2, j * t + 2), str(y0 + j), fill=(255, 255, 0), font=font)
    q.save(os.path.join(REVIEW, name), quality=88)


def write_rows(grid):
    rows = [''.join(grid[ty]).replace('X', 'R').replace('T', 'R') for ty in range(H)]
    body = '\n'.join('            "%s",' % r for r in rows)
    s = open(MAP_CS, encoding='utf-8').read()
    a = s.index('// BEGIN PAINTED ROWS'); a = s.index('{', a) + 1
    b = s.index('// END PAINTED ROWS'); b = s.rindex('}', a, b)
    s = s[:a] + '\n' + body + '\n        ' + s[b:]
    open(MAP_CS, 'w', encoding='utf-8').write(s)


def main():
    grid = build_grid()
    grid, islands = flood(grid) if '--no-flood' not in sys.argv else (grid, [])
    review(grid)
    print('walkable', int(np.sum(grid == 'g')), 'water', int(np.sum(grid == 'w')), 'rock', int(np.sum(grid == 'R')))
    for n, (x, y) in sorted(islands, reverse=True):
        print('closed unreachable pocket: %d tiles at (%d,%d)' % (n, x, y))
    if '--no-write' not in sys.argv: write_rows(grid)


if __name__ == '__main__':
    main()
