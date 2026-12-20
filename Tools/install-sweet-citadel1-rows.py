"""Install Sweet Citadel map 1 collision rows into the map class (14/12/2026).

Reads Tools/data/sweet-citadel1/rows.txt (96 lines x 120 chars: g walkable, R solid, w chocolate river), checks it (size, chars, HUD rows 93-95 solid,
spawn and south gate lane open), flood fills from
the spawn and rejects walkable tiles that cannot be reached (rule 6, printed), then writes the rows between `// BEGIN PAINTED ROWS` / `// END PAINTED ROWS`
of Assets/Scripts/Maps/SweetCitadel1Map.cs. Changing rows changes server collision: rebuild the zone server with the client.
Usage: python Tools/install-sweet-citadel1-rows.py [--check]
"""
import json
import os
import re
import sys
from collections import deque

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROWS = os.path.join(REPO, 'Tools/data/sweet-citadel1/rows.txt')
CS = os.path.join(REPO, 'Assets/Scripts/Maps/SweetCitadel1Map.cs')
LAYOUT = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel/sweet-citadel-1-layout.json')))
W, H, SPAWN = LAYOUT['width'], LAYOUT['height'], tuple(LAYOUT['spawn'])


def main():
    rows = [list(l.rstrip('\n')) for l in open(ROWS) if l.strip()]
    assert len(rows) == H, 'expected %d rows, got %d' % (H, len(rows))
    for y, r in enumerate(rows):
        assert len(r) == W, 'row %d is %d wide' % (y, len(r))
        assert set(r) <= set('gRw'), 'row %d has chars %s' % (y, set(r) - set('gRw'))
    assert all(r == ['R'] * W for r in rows[-3:])                       # under the HUD
    assert rows[SPAWN[1]][SPAWN[0]] == 'g', 'spawn is solid'
    gx0, gy0, gx1, gy1 = LAYOUT['southGate']
    assert all(rows[y][x] == 'g' for y in range(gy0, gy1+1) for x in range(gx0, gx1+1)), 'south gate lane is solid'
    for a, b, c, d in LAYOUT['bridges'] + [LAYOUT['eastPortal'], LAYOUT['castleStair']]:
        assert all(rows[y][x] == 'g' for y in range(b, d+1) for x in range(a, c+1))
    for y in range(2, H-4):
        centre, half = LAYOUT['riverQuarterRows'][4*y+2]
        deck = any(b <= y <= d for _, b, _, d in LAYOUT['bridges'])
        water = [] if deck else list(range(round(centre-half), round(centre+half)))
        assert [x for x, char in enumerate(rows[y]) if char == 'w'] == water, y
    seen = {SPAWN}
    q = deque([SPAWN])
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and rows[ny][nx] == 'g':
                seen.add((nx, ny)); q.append((nx, ny))
    closed = [(x, y) for y in range(H) for x in range(W) if rows[y][x] == 'g' and (x, y) not in seen]
    assert not closed, closed[:20]
    walk = sum(r.count('g') for r in rows)
    print('walkable', walk, 'river', sum(r.count('w') for r in rows), 'closed unreachable', len(closed), closed[:20])
    src = open(CS, encoding='utf-8').read()
    body = '\n'.join('            "%s",' % ''.join(r) for r in rows)
    new, n = re.subn(r'(// BEGIN PAINTED ROWS[^\n]*\n\s*static readonly string\[\] Rows =\n\s*\{\n).*?(\n?\s*\};\n\s*// END PAINTED ROWS)',
                     lambda m: m.group(1) + body + '\n        };\n        // END PAINTED ROWS', src, flags=re.S)
    assert n == 1, 'markers not found in ' + CS
    start_x, start_y = SPAWN
    boss_x, boss_y = LAYOUT['boss']['spawn']
    new, n = re.subn(r'StartTx = \d+, StartTy = \d+, BossTx = \d+, BossTy = \d+',
                     f'StartTx = {start_x}, StartTy = {start_y}, BossTx = {boss_x}, BossTy = {boss_y}', new)
    assert n == 1
    if '--check' in sys.argv:
        assert src == new, 'runtime rows or spawn points out of date'
        return
    open(CS, 'w', encoding='utf-8', newline='\n').write(new)
    print('wrote', CS)


if __name__ == '__main__':
    main()
