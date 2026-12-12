"""Sunshore Beach ground (Vivid Chibi Fantasy repaint, 12/12/2026): the ONE seamless 3072x2048 picture -> 72x48 map at 64 px / tile.

The picture is built by Tools/build-sunshore-vivid-chunks.py (approved overview -> 4 overlapping ChatGPT detail windows -> min-cut seams):
docs/reference/art-direction/vivid-chibi/sunshore-map/sunshore-vivid-joined-3072.png.  The first Sunshore (Beach V1.0, 4 separately painted
chunks with straight cuts and a repeated waterfall, docs/map-design-rules.md Sổ lỗi 12/12) is replaced; its chunk hacks are gone.

Outputs, like Frost Hollow's large map: 2x2 game chunks of 2304x1536 + a minimap 864x576 under
Assets/Resources/Sprites/village/tiles/sunshore-beach-ground-*.png, and a copy of the source picture (42.67 px / tile) in
Assets/ArtLibrary/maps/sunshore-beach/ because the rows / prop / ambience tools read it.

Usage: python Tools/build-sunshore-beach-ground.py
"""
import os
import shutil
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/sunshore-vivid-joined-3072.png')
ART = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach')
OUT = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-ground')
GAME_W, GAME_H = 72 * 64, 48 * 64   # 4608 x 3072 (64 px / tile like every painted map)


def main():
    os.makedirs(ART, exist_ok=True)
    shutil.copyfile(SRC, os.path.join(ART, 'sunshore-beach-joined-3072.png'))
    joined = Image.open(SRC).convert('RGB')
    big = joined.resize((GAME_W, GAME_H), Image.LANCZOS)   # ONE resample from the source (sổ lỗi 27/11: no chain of resamples)
    cw, ch = GAME_W // 2, GAME_H // 2
    for r in range(2):
        for c in range(2):
            big.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)).save('%s-r%dc%d.png' % (OUT, r, c), optimize=True)
    joined.resize((864, 576), Image.LANCZOS).save(OUT + '-minimap.png', optimize=True)
    print('joined', joined.size, '-> chunks', cw, 'x', ch, '+ minimap 864x576')


if __name__ == '__main__':
    main()
