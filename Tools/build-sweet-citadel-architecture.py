"""Sweet Citadel map 1 architecture placements -> Tools/data/sweet-citadel1/architecture.json (merged by Tools/place-sweet-citadel1-props.py).
x, y = bottom-left footprint tile (contract of the code agent). Footprints of walls / towers / fences sit on 'R' tiles of rows.txt;
bridges and terrace stairs have footH 0 (drawn flat under units). Checked against rows.txt: prints any footprint tile that is not 'R'.

Usage: python Tools/build-sweet-citadel-architecture.py
"""
import json, os

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
rows = open(os.path.join(REPO, 'Tools/data/sweet-citadel1/rows.txt')).read().split()
sizes = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json')))['props']
P = []


def add(t, x, y): P.append({'type': t, 'x': x, 'y': y})


def run_h(t, x0, x1, y, w):
    """Cover x0..x1 on row y with w-wide pieces (the last one shifted back to end at x1); a fence span shorter than w uses 2-tile pieces."""
    if x1 - x0 + 1 < w and t == 'scpCandyFenceH':
        return run_h('scpCandyFenceH2', x0, x1, y, 2)
    x = x0
    while x <= x1:
        add(t, max(x0, min(x, x1 - w + 1)), y); x += w


def run_v(t, x, y0, y1, h):
    y = y0 + h - 1
    while True:
        add(t, x, min(y, y1))
        if y >= y1: break
        y += h


def fence_box(x0, y0, x1, y1, door):
    side, a, b = door
    for yy, s in ((y0, 'N'), (y1, 'S')):
        if side == s:
            if a - 1 >= x0: run_h('scpCandyFenceH', x0, a - 1, yy, 4)
            if b + 1 <= x1: run_h('scpCandyFenceH', b + 1, x1, yy, 4)
        else:
            run_h('scpCandyFenceH', x0, x1, yy, 4)
    run_v('scpCandyFenceV', x0, y0 + 1, y1 - 1, 4); run_v('scpCandyFenceV', x1, y0 + 1, y1 - 1, 4)


# castle (Sweet Crown Throne)
add('scpCastleFacade', 67, 3)
run_v('scpCandyWallV', 67, 5, 28, 4); run_v('scpCandyWallV', 98, 5, 28, 4)
for x in (67, 70, 78, 97):
    add('scpCandyTower', x, 30)
run_h('scpCandyWallH', 80, 96, 30, 7)
add('scpCastleTerraceStairs', 72, 33)
layout = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel/sweet-citadel-1-layout.json')))
for left, top, right, bottom in layout['bridges']:
    add('scpWaferBridge', left, bottom)
# south gate (pillars flank the 8-tile opening x27-34 on row 92)
add('scpSugarGate', 23, 92)
for room in layout['rooms']:
    fence_box(*room)
add('scpRoyalBakery', 13, 39)
for kind, rect in zip(('White', 'Dark'), layout['footprints']['chessStatues']):
    add('scpChessHorse' + kind, rect[0], rect[3])


def main():
    bad = []
    for p in P:
        s = sizes[p['type']]; fw, fh = s.get('footW', 1), s.get('footH', 1)
        for yy in range(p['y'] - fh + 1, p['y'] + 1):
            for xx in range(p['x'], p['x'] + fw):
                if fh > 0 and rows[yy][xx] != 'R': bad.append((p['type'], xx, yy, rows[yy][xx]))
    json.dump({'props': P}, open(os.path.join(REPO, 'Tools/data/sweet-citadel1/architecture.json'), 'w'), indent=1)
    print(len(P), 'pieces;', 'non-R footprint tiles (the Sugar Gate opening x27-34 is expected):', len(bad), bad[:12])


if __name__ == '__main__':
    main()
