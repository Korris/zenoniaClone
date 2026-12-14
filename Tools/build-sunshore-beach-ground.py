"""Sunshore Beach ground, v2 (13/12/2026): the ONE seamless 5760x3840 picture -> 144x96 map at 40 px / tile.

v1 (12/12) was a 72x48 map painted from one 1536x1024 overview blown up 3x: rocks, bridge, stairs and ruin pillars were 2-3x too big next to
the hero and the beach felt small. v2 doubles the world (144x96 tiles, same hero) and paints every chunk at native detail:
Tools/build-sunshore-vivid-chunks.py (approved v2 overview -> 4x4 overlapping ChatGPT windows -> min-cut seams) writes
docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v2-joined-5760.png at exactly 40 px / tile, so no resample here.

Outputs: 4x4 game chunks of 1440x960 + a minimap 864x576 under Assets/Resources/Sprites/village/tiles/sunshore-beach-ground-*.png, and a copy
of the source picture in Assets/ArtLibrary/maps/sunshore-beach/ (the prop / preview tools read it).

13/12/2026 line weight: the game picture is the outline-thinned + toned one (Tools/thin-sunshore-ground-outlines.py -> *-thin.png, run it after
Tools/patch-sunshore-v2-joined.py). The un-thinned picture is kept as sunshore-beach-joined-5760-geometry.png: the rows tool (collision) and the
occluder masks read it, because their outline pass needs the original thick near-black outlines (same shapes, so collision is unchanged).

Usage: python Tools/build-sunshore-beach-ground.py
"""
import os
import shutil
import sys
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GEOM_SRC = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v2-joined-5760.png')
SRC = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v2-joined-5760-thin.png')
ART = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach')
JOINED = os.path.join(ART, 'sunshore-beach-joined-5760.png')
GEOMETRY = os.path.join(ART, 'sunshore-beach-joined-5760-geometry.png')
OUT = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-ground')
W, H, PX = 144, 96, 40
COLS, ROWS = 4, 4


def main():
    if '--force-40px' not in sys.argv:
        raise SystemExit('SUPERSEDED 13/12/2026: the game ground is 80 px / tile in 8 x 8 chunks, built by Tools/build-sunshore-hires-ground.py build (this tool writes 4 x 4 chunks at 40 px / tile; --force-40px to run it anyway)')
    os.makedirs(ART, exist_ok=True)
    if os.path.getmtime(SRC) < os.path.getmtime(GEOM_SRC):
        raise SystemExit('the -thin picture is older than the patched joined picture: run python Tools/thin-sunshore-ground-outlines.py first')
    shutil.copyfile(SRC, JOINED)
    shutil.copyfile(GEOM_SRC, GEOMETRY)
    big = Image.open(SRC).convert('RGB')
    assert big.size == (W * PX, H * PX), big.size
    cw, ch = big.width // COLS, big.height // ROWS
    for r in range(ROWS):
        for c in range(COLS):
            big.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)).save('%s-r%dc%d.png' % (OUT, r, c), optimize=True)
    big.resize((864, 576), Image.LANCZOS).save(OUT + '-minimap.png', optimize=True)
    print('joined', big.size, '->', COLS, 'x', ROWS, 'chunks', cw, 'x', ch, '+ minimap 864x576')


if __name__ == '__main__':
    main()
