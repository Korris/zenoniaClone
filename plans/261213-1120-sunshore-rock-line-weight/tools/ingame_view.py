"""Offline in-game view at the default camera (1600x900, 72 px / tile): ground (x1.8 bilinear) + SunshoreBeachProps / Decor (y-sorted,
bottom-centre on the tile) + one hero idle frame and monsters. For line-weight review only (no lighting / shadows / HUD).
Usage: ingame_view.py <joined.png> <out.png> centre_tx,centre_ty [hero_tx,hero_ty]"""
import re, sys
from PIL import Image
REPO = 'D:/zenoniaClone'
joined, out = sys.argv[1], sys.argv[2]
cx, cy = (float(v) for v in sys.argv[3].split(','))
hx, hy = (float(v) for v in sys.argv[4].split(',')) if len(sys.argv) > 4 else (cx, cy + 1.5)
T = 72.0; W, H = 1600, 900
x0, y0 = cx * T - W / 2, cy * T - H / 2
g = Image.open(joined).convert('RGB')
sx0, sy0 = x0 / 1.8, y0 / 1.8
crop = g.crop((int(sx0), int(sy0), int(sx0 + W / 1.8) + 2, int(sy0 + H / 1.8) + 2)).resize((round((int(W / 1.8) + 2) * 1.8), round((int(H / 1.8) + 2) * 1.8)), Image.BILINEAR)
view = Image.new('RGBA', (W, H)); view.paste(crop.convert('RGBA'), (round((int(sx0) - sx0) * 1.8), round((int(sy0) - sy0) * 1.8)))
src = open(REPO + '/Assets/Scripts/Maps/SunshoreBeachProps.cs', encoding='utf-8').read() + open(REPO + '/Assets/Scripts/Maps/SunshoreBeachDecor.cs', encoding='utf-8').read()
items = [(n, int(x), int(y), 'prop') for n, x, y in re.findall(r'new MapProp\("(\w+)", (\d+), (\d+)\)', src)]
def cell(path, c, i=0):
    im = Image.open(path).convert('RGBA'); return im.crop((i * c, 0, (i + 1) * c, c))
hero = cell(REPO + '/Assets/Resources/Sprites/classes/warrior/body/bare/idle.png', 192)
hero = hero.resize((round(hero.width * 0.94), round(hero.height * 0.94)), Image.LANCZOS)
shaman = cell(REPO + '/Assets/Resources/Sprites/monsters/sunshore/sunReefShaman/sunReefShaman-idle.png', 384)
shaman = shaman.resize((round(384 * 0.42), round(384 * 0.42)), Image.LANCZOS)
puffle = cell(REPO + '/Assets/Resources/Sprites/monsters/sunshore/sunSandyPuffle/sunSandyPuffle-idle.png', 384)
puffle = puffle.resize((round(384 * 0.42), round(384 * 0.42)), Image.LANCZOS)
units = [(hero, hx, hy, 0.93), (shaman, hx - 4.5, hy + 3, 0.97), (puffle, hx + 4, hy + 2.5, 0.97)]
draw = []
for n, x, y, _ in items:
    bx, by = (x + 0.5) * T - x0, (y + 1) * T - y0
    if -300 < bx < W + 300 and -50 < by < H + 500: draw.append((by, 'p', n, bx))
for im, ux, uy, foot in units:
    draw.append(((uy) * T - y0, 'u', im, (ux * T - x0, foot)))
cache = {}
for by, kind, a, b in sorted(draw, key=lambda d: d[0]):
    if kind == 'p':
        if a not in cache:
            sp = Image.open(REPO + '/Assets/Resources/Sprites/village/props/%s.png' % a).convert('RGBA')
            cache[a] = sp.resize((max(1, round(sp.width * T / 64)), max(1, round(sp.height * T / 64))), Image.LANCZOS)
        sp = cache[a]; view.alpha_composite(sp, (int(b - sp.width / 2), int(by - sp.height)))
    else:
        bx, foot = b; im = a
        view.alpha_composite(im, (int(bx - im.width / 2), int(by - im.height * foot)))
view.convert('RGB').save(out)
print(out)
