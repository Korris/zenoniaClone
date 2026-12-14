"""Sunshore Beach occluder pieces (docs/map-design-rules.md rules 11-13), Vivid repaint (12/12 night).

Cut from the game ground and drawn again over a hero standing north of the piece's sort line (`by` row bottom - 0.35):
  * the river bridge's FRONT rail + its two front posts (hero on the deck rows 23-25 is covered by the rail, row 26 is solid);
  * ruin pillar A and the arch on the temple plateau (rows behind them are open, only their feet block: Tools/build-sunshore-beach-rows.py);
  * the pier stall and the crane (the sand behind them is open).
Masks: 'nowater' = every non-water pixel of the rect (bridge timber over the river); 'obj' = the rows tool's outline-enclosed object mask
(rock / timber / stone faces, not sand or grass), grown 1 px, 1 px soft edge. The two plateau pillars east of the star ring, the ruin pillars
on the north shore, the wreck and the ribs need no piece: nobody can stand behind them (solid up to the water / flood-fill closed nook).

-> Assets/Resources/Sprites/village/tiles/sunshore-beach-occluders-0.png + Assets/Resources/Data/maps/sunshore-beach-occluders.json
   (PaintedMapOccluders format; SunshoreBeachMap.OccluderData)

Usage: python Tools/build-sunshore-beach-occluders.py [--preview]
"""
import importlib.util
import json
import os
import sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GROUND = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach%d-ground-r%dc%d.png')   # 13/12 split: master chunk c 0-4 = Beach 1 c, 5-7 = Beach 2 c - 2 (c0-2 = west extension)
OUT_PNG = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-occluders-0.png')
OUT_JSON = os.path.join(REPO, 'Tools/data/sunshore-beach-master/sunshore-beach-occluders.json')   # 13/12 split (Beach 1 / Beach 2): master data, Tools/split-sunshore-beach.py writes the two live maps
PREVIEW = os.path.join(REPO, 'plans/261213-0251-sunshore-v2-scale-repaint/review/sunshore-occluders-preview.jpg')
GEOMETRY = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760-geometry.png')
TILE = 80          # 13/12 hi-res repaint: 144 x 96 tiles at 80 px / tile, ground chunks 8 x 8 of 1440 x 960 (Tools/build-sunshore-hires-ground.py)
CHUNKS = 8
MASK_CELL = 8      # px per fade-mask cell (0.1 tile at 80 px / tile)
# name, tile rect (x0, y0, x1, y1) in fractional tiles, base row (sort line = bottom of this row - 0.35), mask
PIECES = [   # v2 (13/12/2026), 144 x 96 tiles, read on plans/261213-0251-sunshore-v2-scale-repaint/review/zoom-*.jpg
    ('bridgeFrontRail', (64.7, 44.9, 73.8, 46.5), 45, 'nowater'),   # starts under the deck (a piece over the deck hid the hero's feet)
    ('bridgePostWest', (65.0, 44.2, 66.3, 44.9), 45, 'nowater'), ('bridgePostEast', (71.9, 44.2, 73.2, 44.9), 45, 'nowater'),
    ('ruinPillar1', (114.8, 7.9, 116.9, 12.3), 11, 'objfill'),
    ('ruinArch', (117.3, 5.9, 122.7, 11.3), 10, 'objfill'),
    ('ruinPillar3', (123.4, 6.9, 125.3, 10.3), 9, 'objfill'),
    ('ruinPillar4', (128.5, 6.7, 130.4, 10.0), 9, 'objfill'),
    ('ruinPillar5', (131.0, 9.2, 133.1, 14.1), 13, 'objfill'),
    # pier group repainted smaller (13/12, Tools/patch-sunshore-v2-joined.py); the crane in 3 rects (one rect kept the enclosed sand: sổ lỗi 12/12)
    ('pierCranePost', (122.6, 71.6, 124.8, 76.8), 76, 'obj'),
    ('pierCraneArm', (122.9, 71.6, 126.6, 73.0), 76, 'obj'),
    ('pierCraneCrate', (125.3, 73.1, 127.0, 74.8), 74, 'obj'),
    ('pearlShellWest', (106.3, 75.2, 108.1, 76.6), 76, 'objfill'),
    ('pearlShellSouthWest', (102.8, 78.9, 104.4, 80.4), 80, 'objfill'),
    ('pearlShellEast', (131.1, 74.9, 132.9, 76.3), 76, 'objfill'),
    # front pier posts (feet in the sea): their caps stand over a hero on the deck behind them
    ('pierPostA', (110.3, 76.4, 111.1, 79.6), 79, 'obj'),
    ('pierPostB', (112.8, 77.7, 113.7, 80.9), 80, 'obj'),
    ('pierPostC', (115.6, 78.5, 116.5, 81.7), 81, 'obj'),
    ('pierPostD', (119.2, 79.5, 120.0, 82.7), 82, 'obj'),
    ('pierPostE', (122.3, 80.3, 123.1, 83.7), 83, 'obj'),
    ('pierPostF', (127.4, 77.0, 128.3, 80.3), 80, 'obj'),
]

def ground():
    im = Image.new('RGB', (144 * TILE, 96 * TILE))
    for r in range(CHUNKS):
        for c in range(CHUNKS):
            im.paste(Image.open(GROUND % ((1, r, c) if c < 5 else (2, r, c - 2))).convert('RGB'), (c * (144 // CHUNKS) * TILE, r * (96 // CHUNKS) * TILE))
    return im


def object_mask():
    """The rows tool's 'rock' mask (outline-enclosed small faces) at 64 px / tile."""
    spec = importlib.util.spec_from_file_location('ssrows', os.path.join(REPO, 'Tools/build-sunshore-beach-rows.py'))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    _, _, rock = m.classify()
    return Image.fromarray((rock * 255).astype(np.uint8)).resize((144 * TILE, 96 * TILE), Image.NEAREST)


def main():
    g = ground()
    # 13/12 line weight: the game ground is the outline-thinned / toned picture; the masks are computed on the un-thinned geometry picture
    # (same shapes) so they stay exactly as approved, while the pixels are cut from the game ground
    geo = Image.open(GEOMETRY).convert('RGB').resize(g.size, Image.LANCZOS) if os.path.exists(GEOMETRY) else g   # 40 px geometry -> TILE
    obj = object_mask() if any(p[3].startswith('obj') for p in PIECES) else None
    cut = []
    for name, (x0, y0, x1, y1), by, mode in PIECES:
        box = (int(x0 * TILE), int(y0 * TILE), int(x1 * TILE), int(y1 * TILE))
        if mode == 'nowater':
            rgb = np.asarray(geo.crop(box), np.float32) / 255
            r, gg, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
            water = (b > r + 0.16) & (b >= gg - 0.02)
            m = Image.fromarray(((~water) * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
        else:
            mm = np.asarray(obj.crop(box)) > 0
            if mode == 'objfill':   # cream stone faces read as 'foam' (bright, unsaturated): fill the outline-enclosed holes
                rgb = np.asarray(geo.crop(box), np.float32) / 255
                sea = (rgb[..., 2] > rgb[..., 0] + 0.16) & (rgb[..., 2] >= rgb[..., 1] - 0.02)   # the sea seen through the arch
                mm = ndimage.binary_fill_holes(mm) & ~sea
                # v2 (13/12): the fill also took the sand / grass seen under the arch and between a pillar's base stones, which hid a hero
                # walking there. Sand and grass are flat paint (local std < 0.03), stone is busy: drop flat regions bigger than a speck.
                mean = ndimage.uniform_filter(rgb, size=(7, 7, 1)); sq = ndimage.uniform_filter(rgb * rgb, size=(7, 7, 1))
                flat = np.sqrt(np.maximum(sq - mean * mean, 0)).mean(axis=2) < 0.03
                mx, mn = rgb.max(axis=2), rgb.min(axis=2); sat = (mx - mn) / np.maximum(mx, 1e-6)
                gnd = (sat > 0.42) | (rgb[..., 1] > rgb[..., 0] + 0.02)      # warm sand / green grass; the cream stone is pale (sat < 0.35)
                flat &= gnd
                flat =ndimage.binary_opening(flat, iterations=3)
                mm = ndimage.binary_closing(mm & ~flat, iterations=1)
            m =Image.fromarray((mm * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3))
        a = m.filter(ImageFilter.GaussianBlur(0.8))
        piece = g.crop(box).convert('RGBA'); piece.putalpha(a)
        cut.append((name, box, by, piece))
    # 13/12/2026: the APK clamps every texture to 2048 px (ResourceTextureImportSettings.AndroidMaxSize). One 364x2300 column was scaled to
    # 324x2048 on Android, so PaintedMapOccluders threw "Could not create sprite" and the map never built (blank screen). Pack in columns <= 2048 tall.
    MAX_H = 2048
    places, x, y, colw = [], 0, 0, 0
    for name, box, by, piece in cut:
        if y > 0 and y + piece.height > MAX_H:
            x += colw + 2; y = 0; colw = 0
        places.append((x, y)); colw = max(colw, piece.width); y += piece.height + 2
    pw = max(px + p.width for (px, _), (*_, p) in zip(places, cut)); ph = max(py + p.height for (_, py), (*_, p) in zip(places, cut))
    assert pw <= MAX_H and ph <= MAX_H, (pw, ph)
    page = Image.new('RGBA', (pw, ph), (0, 0, 0, 0))
    pieces = []
    for (px, py), (name, box, by, piece) in zip(places, cut):
        page.paste(piece, (px, py))
        # coarse coverage mask for the runtime fade (PaintedOccluderFade): 1 cell per MASK_CELL px, '1' where the piece is drawn (alpha > 0.5),
        # rows top-down; the fade fires only where these drawn cells really cover the hero, not anywhere in the piece's bounding rect
        al = np.asarray(piece.split()[3], np.float32) / 255
        mw, mh = -(-piece.width // MASK_CELL), -(-piece.height // MASK_CELL)
        cells = []
        for yy in range(mh):
            row = al[yy * MASK_CELL:(yy + 1) * MASK_CELL]
            cells.append(''.join('1' if row[:, xx * MASK_CELL:(xx + 1) * MASK_CELL].mean() > 0.5 else '0' for xx in range(mw)))
        pieces.append({'p': 0, 'ax': px, 'ay': py, 'w': piece.width, 'h': piece.height, 'mx': box[0], 'my': box[1],
                       'tx': box[0] // TILE, 'ty': box[1] // TILE, 'by': by, 'mc': MASK_CELL, 'mw': mw, 'mask': ''.join(cells)})
    page.save(OUT_PNG, optimize=True)
    os.makedirs(os.path.dirname(OUT_JSON), exist_ok=True)
    json.dump({'texture': 'Sprites/village/tiles/sunshore-beach-occluders-', 'pages': 1, 'tile': TILE, 'pieces': pieces}, open(OUT_JSON, 'w'), indent=1)
    print(len(pieces), 'pieces ->', OUT_JSON, 'page', page.size)
    if '--preview' in sys.argv:
        # every piece over a magenta background at its place, so the mask edges can be judged
        prev = []
        for name, box, by, piece in cut:
            bg = Image.new('RGBA', piece.size, (255, 0, 255, 255)); bg.alpha_composite(piece)
            prev.append(bg.convert('RGB'))
        w = sum(p.width + 8 for p in prev); h = max(p.height for p in prev)
        sheet = Image.new('RGB', (w, h), (0, 0, 0)); x = 0
        for p in prev: sheet.paste(p, (x, 0)); x += p.width + 8
        sheet.save(PREVIEW, quality=88)


if __name__ == '__main__':
    main()
