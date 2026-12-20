"""List what a FULL ART frame of Sweet Citadel 1 / 2 contains (for the ChatGPT prompt), from Tools/data/sweet-citadel-v4/layout.json.

  python Tools/sweet-citadel-v4-frame-contents.py m1 X Y     X, Y = window position in canvas px at 42.67 px/tile (36 x 24 tile frame)
"""
import json
import os
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
L = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel-v4/layout.json'), encoding='utf-8'))
TILE = 64 * 2 / 3
MON = {'F1': 'Pudding Puff', 'F2': 'Gingerbread Guard', 'F3': 'Teacup Mimic', 'F4': 'Macaron Hopper',
       'F5': 'Sugar Knight', 'F6': 'Royal Cake Golem'}


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    m, px, py = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    off = 0 if m == 'm1' else L['split']['x']
    x0, y0 = px / TILE + off, py / TILE
    x1, y1 = x0 + 36, y0 + 24

    def hit(r):
        return r[0] < x1 and r[2] >= x0 and r[1] < y1 and r[3] >= y0

    out = []
    for f in L['fields']:
        if hit(f['rect']):
            out.append('bãi %s Lv%d (3-5 con %s)' % (f['id'], f['lv'], f['monster']))
    b = L['boss']
    if hit(b['rect']):
        out.append('sân boss lát cẩm thạch hồng (Duchess Marzipan đứng giữa)')
    things = {'castle': 'lâu đài (20 CastleFacade + 17 CandyTower + 18/19 CandyWall)', 'castleStair': 'cầu thang lâu đài (21)',
              'bakery': 'tiệm bánh (63 RoyalBakery + 5/4 xe, giỏ bánh)', 'chessGarden': 'vườn quân cờ (rào 10/11/12 + 22/23 ngựa)',
              'sugarGate': 'Sugar Gate (64)', 'teaTable': 'bàn trà khổng lồ'}
    for k, t in things.items():
        r = L.get(k)
        if r and hit(r):
            out.append(t)
    for i, r in enumerate(L['bridges']):
        if hit(r):
            out.append('cầu wafer B%d (75)' % (i + 1))
    for name, poly in L['gardens'].items():
        xs = [p[0] for p in poly]; ys = [p[1] for p in poly]
        if hit([min(xs), min(ys), max(xs), max(ys)]):
            out.append('vườn %s (cụm cây kẹo bông, kẹo mút, hoa dày)' % name.split(' ', 1)[1])
    if m == 'm1' and x1 >= 71 and y0 <= 71 and y1 >= 68:
        out.append('mép phải hàng 68-71 là lối mở sang map 2 (để trống đường)')
    if m == 'm1' and y1 >= 92 and x0 <= 46 and x1 >= 41:
        out.append('cổng nam (đường vào từ mép dưới)')
    if m == 'm2' and x1 >= 118 and y0 <= 42 and y1 >= 37:
        out.append('mép phải hàng 37-42 là lối ra cổng đông (để trống)')
    if m == 'm2' and x0 <= 72 and y0 <= 71 and y1 >= 68:
        out.append('mép trái hàng 68-71 là lối mở về map 1 (để trống đường)')
    if y1 >= 93:
        out.append('3 hàng dưới cùng là mép map (cỏ + bụi dày)')
    print('; '.join(out) if out else 'cỏ, đường, sông, ven đường trang trí')


if __name__ == '__main__':
    main()
