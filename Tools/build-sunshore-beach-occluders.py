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
GROUND = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-ground-r%dc%d.png')
OUT_PNG = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-occluders-0.png')
OUT_JSON = os.path.join(REPO, 'Assets/Resources/Data/maps/sunshore-beach-occluders.json')
PREVIEW = os.path.join(REPO, 'plans/261212-2120-sunshore-beach-map/review/sunshore-occluders-preview.jpg')
TILE = 64
# name, tile rect (x0, y0, x1, y1) in fractional tiles, base row (sort line = bottom of this row - 0.35), mask
PIECES = [
    ('bridgeFrontRail', (26.2, 25.95, 39.4, 28.95), 26, 'nowater'),
    ('bridgePostWest', (26.5, 25.2, 28.1, 26.0), 26, 'nowater'),
    ('bridgePostEast', (37.4, 25.2, 39.1, 26.0), 26, 'nowater'),
    ('ruinPillarA', (43.8, 2.4, 46.2, 7.6), 7, 'objfill'),
    ('ruinArch', (46.3, 0.3, 52.9, 6.6), 6, 'objfill'),
    ('pierStall', (56.9, 29.0, 63.0, 35.6), 34, 'obj'),
    # the crane in 3 rects: one rect would keep the sand enclosed by post, arm, rope and crate (it hid a hero standing there)
    ('pierCranePost', (62.9, 28.4, 65.2, 36.8), 36, 'obj'),
    ('pierCraneArm', (65.2, 28.4, 69.4, 30.2), 36, 'obj'),
    ('pierCraneCrate', (66.4, 30.2, 69.4, 34.7), 36, 'obj'),
]


def ground():
    im = Image.new('RGB', (72 * TILE, 48 * TILE))
    for r in range(2):
        for c in range(2):
            im.paste(Image.open(GROUND % (r, c)).convert('RGB'), (c * 36 * TILE, r * 24 * TILE))
    return im


def object_mask():
    """The rows tool's 'rock' mask (outline-enclosed small faces) at 64 px / tile."""
    spec = importlib.util.spec_from_file_location('ssrows', os.path.join(REPO, 'Tools/build-sunshore-beach-rows.py'))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    _, _, rock = m.classify()
    return Image.fromarray((rock * 255).astype(np.uint8)).resize((72 * TILE, 48 * TILE), Image.NEAREST)


def main():
    g = ground()
    obj = object_mask() if any(p[3].startswith('obj') for p in PIECES) else None
    cut = []
    for name, (x0, y0, x1, y1), by, mode in PIECES:
        box = (int(x0 * TILE), int(y0 * TILE), int(x1 * TILE), int(y1 * TILE))
        if mode == 'nowater':
            rgb = np.asarray(g.crop(box), np.float32) / 255
            r, gg, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
            water = (b > r + 0.16) & (b >= gg - 0.02)
            m = Image.fromarray(((~water) * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
        else:
            mm = np.asarray(obj.crop(box)) > 0
            if mode == 'objfill':   # cream stone faces read as 'foam' (bright, unsaturated): fill the outline-enclosed holes
                rgb = np.asarray(g.crop(box), np.float32) / 255
                sea = (rgb[..., 2] > rgb[..., 0] + 0.16) & (rgb[..., 2] >= rgb[..., 1] - 0.02)   # the sea seen through the arch
                mm = ndimage.binary_fill_holes(mm) & ~sea
            m = Image.fromarray((mm * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3))
        a = m.filter(ImageFilter.GaussianBlur(0.8))
        piece = g.crop(box).convert('RGBA'); piece.putalpha(a)
        cut.append((name, box, by, piece))
    pw = max(p.width for *_, p in cut); ph = sum(p.height + 2 for *_, p in cut)
    page = Image.new('RGBA', (pw, ph), (0, 0, 0, 0))
    pieces, y = [], 0
    for name, box, by, piece in cut:
        page.paste(piece, (0, y))
        pieces.append({'p': 0, 'ax': 0, 'ay': y, 'w': piece.width, 'h': piece.height, 'mx': box[0], 'my': box[1],
                       'tx': box[0] // TILE, 'ty': box[1] // TILE, 'by': by})
        y += piece.height + 2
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
