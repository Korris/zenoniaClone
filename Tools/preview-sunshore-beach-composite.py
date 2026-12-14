"""Sunshore Beach preview: the joined picture + every SunshoreBeachProps plant (bottom-centre on its tile, y-sorted) + optional solid overlay.
-> plans/261213-0251-sunshore-v2-scale-repaint/review/sunshore-props-preview.jpg (and the minimap with props baked when --minimap).

Usage: python Tools/preview-sunshore-beach-composite.py [--solids]
"""
import os
import re
import sys
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
JOINED = os.path.join(REPO, 'Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760.png')
PROPS_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SunshoreBeachProps.cs')
MAP_CS = os.path.join(REPO, 'Assets/Scripts/Maps/SunshoreBeachMap.cs')
SPR = os.path.join(REPO, 'Assets/Resources/Sprites/village/props/%s.png')
OUT = os.path.join(REPO, 'plans/261213-0251-sunshore-v2-scale-repaint/review/sunshore-props-preview.jpg')
PX = 40.0   # v2 (13/12): 144 x 96 tiles at 40 px / tile


def main():
    im = Image.open(JOINED).convert('RGBA')
    if '--solids' in sys.argv:
        s = open(MAP_CS, encoding='utf-8').read()
        rows = re.findall(r'"([Rwg]+)"', s[s.index('BEGIN PAINTED ROWS'):s.index('END PAINTED ROWS')])
        ov = Image.new('RGBA', im.size, (0, 0, 0, 0)); px = ov.load()
        from PIL import ImageDraw
        d = ImageDraw.Draw(ov)
        for ty, r in enumerate(rows):
            for tx, c in enumerate(r):
                if c == 'R': d.rectangle([tx * PX, ty * PX, (tx + 1) * PX - 1, (ty + 1) * PX - 1], fill=(120, 30, 200, 90))
        im = Image.alpha_composite(im, ov)
    props = re.findall(r'new MapProp\("(\w+)", (\d+), (\d+)\)', open(PROPS_CS, encoding='utf-8').read() + open(PROPS_CS.replace('SunshoreBeachProps', 'SunshoreBeachDecor'), encoding='utf-8').read())   # plants + v3 beach decor
    cache = {}
    for name, x, y in sorted(props, key=lambda p: int(p[2])):
        if name not in cache:
            sp = Image.open(SPR % name).convert('RGBA')
            cache[name] = sp.resize((max(1, round(sp.width * PX / 64)), max(1, round(sp.height * PX / 64))), Image.LANCZOS)
        sp = cache[name]
        bx, by = (int(x) + 0.5) * PX, (int(y) + 1) * PX
        im.alpha_composite(sp, (int(bx - sp.width / 2), int(by - sp.height)))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    im.convert('RGB').resize((2304, 1536), Image.LANCZOS).save(OUT, quality=88)
    im.convert('RGB').save(OUT.replace('.jpg', '-full.jpg'), quality=85)
    print(len(props), 'props ->', OUT)


if __name__ == '__main__':
    main()
