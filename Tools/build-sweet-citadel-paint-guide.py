"""Sweet Citadel map 1 paint guide: flat material colours per tile at 64 px / tile (7680 x 6144), from the layout data
(Tools/data/sweet-citadel/sweet-citadel-1-layout.json + rows). ChatGPT repaints it window by window (24 x 16 tiles = 1536 x 1024) in the V3.0 style.

-> Tools/data/sweet-citadel/paint-guide/guide-full.png (+ guide-w<r>_<c>.png windows, 6 rows x 5 cols), guide-small.png (8 px / tile)
Usage: python Tools/build-sweet-citadel-paint-guide.py
"""
import json, os
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
D = os.path.join(REPO, 'Tools/data/sweet-citadel')
OUT = os.path.join(D, 'paint-guide')
T = 64
L = json.load(open(os.path.join(D, 'sweet-citadel-1-layout.json')))
rows = open(os.path.join(D, 'sweet-citadel-1-rows.txt')).read().split()
W, H = L['width'], L['height']

C = {
    'grass': (150, 190, 110), 'biscuitA': (236, 205, 160), 'biscuitB': (205, 160, 115), 'butter': (232, 196, 140), 'road': (245, 226, 196),
    'crystal': (200, 222, 228), 'castle': (236, 180, 190), 'wall': (205, 110, 135), 'river': (130, 80, 58), 'bridge': (226, 176, 100),
    'stair': (240, 150, 170), 'border': (120, 160, 90), 'gate': (130, 190, 230), 'portal': (170, 130, 230), 'hud': (40, 34, 40),
}
ROADS = [(74, 8, 81, 92), (10, 8, 17, 83), (10, 78, 115, 83), (10, 48, 115, 53), (10, 18, 81, 22), (110, 48, 115, 83), (106, 30, 111, 53), (112, 37, 117, 42)]
CHECKER = ['Biscuit Courtyard', 'Mad Tea Plaza', 'Royal Chess Hall', 'Sugar Gate']
GRASSY = ['Royal Bakery', 'Candy Rose Garden']


def main():
    os.makedirs(OUT, exist_ok=True)
    mat = [['grass'] * W for _ in range(H)]
    for name, (x0, y0, x1, y1) in L['zones'].items():
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if name in CHECKER: mat[y][x] = 'checker'
                elif name == 'Sugar Crystal Gallery': mat[y][x] = 'crystal'
                elif name == 'Sweet Crown Throne': mat[y][x] = 'castle'
    for x0, y0, x1, y1 in ROADS:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): mat[y][x] = 'road'
    for f in L['fields']:
        x0, y0, x1, y1 = f['rect']
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): mat[y][x] = 'butter'
    im = Image.new('RGB', (W * T, H * T)); d = ImageDraw.Draw(im)
    for y in range(H):
        for x in range(W):
            c = rows[y][x]; m = mat[y][x]
            if c == 'w': col = C['river']
            elif c == '=': col = C['bridge']
            elif c == 'S': col = C['stair']
            elif c == 'G': col = C['gate']
            elif c == 'P': col = C['portal']
            elif y >= 93: col = C['hud']
            elif c == '#': col = C['border'] if (x < 2 or x > 117 or y < 2 or y > 91) else C['wall']
            elif m == 'checker': col = C['biscuitA'] if (x // 2 + y // 2) % 2 == 0 else C['biscuitB']
            else: col = C[m]
            d.rectangle((x * T, y * T, x * T + T - 1, y * T + T - 1), fill=col)
    im.save(os.path.join(OUT, 'guide-full.png'))
    im.resize((W * 8, H * 8), Image.NEAREST).save(os.path.join(OUT, 'guide-small.png'))
    for r in range(6):
        for c in range(5):
            im.crop((c * 24 * T, r * 16 * T, (c + 1) * 24 * T, (r + 1) * 16 * T)).save(os.path.join(OUT, 'guide-w%d_%d.png' % (r, c)))
    print('guide ->', OUT)


if __name__ == '__main__':
    main()
