"""Install Sweet Citadel map 1 collision rows into the map class (14/12/2026).

Reads Tools/data/sweet-citadel1/rows.txt (96 lines x 120 chars: g walkable, R solid, w chocolate river; written by the art agent from Master Layout V1.0,
later from the painted mask), checks it (size, chars, HUD rows 93-95 solid, spawn (77,88) and the south gate lane (row 92, x 74-81) open), flood fills from
the spawn and closes walkable tiles that cannot be reached (rule 6, printed), then writes the rows between `// BEGIN PAINTED ROWS` / `// END PAINTED ROWS`
of Assets/Scripts/Maps/SweetCitadel1Map.cs. Changing rows changes server collision: rebuild the zone server with the client.
Usage: python Tools/install-sweet-citadel1-rows.py [--check]
"""
import os
import re
import sys
from collections import deque

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ROWS = os.path.join(REPO, 'Tools/data/sweet-citadel1/rows.txt')
CS = os.path.join(REPO, 'Assets/Scripts/Maps/SweetCitadel1Map.cs')
W, H, SPAWN = 120, 96, (77, 88)


def main():
    rows = [list(l.rstrip('\n')) for l in open(ROWS) if l.strip()]
    assert len(rows) == H, 'expected %d rows, got %d' % (H, len(rows))
    for y, r in enumerate(rows):
        assert len(r) == W, 'row %d is %d wide' % (y, len(r))
        assert set(r) <= set('gRw'), 'row %d has chars %s' % (y, set(r) - set('gRw'))
    for y in range(H - 3, H): rows[y] = ['R'] * W                       # under the HUD
    assert rows[SPAWN[1]][SPAWN[0]] == 'g', 'spawn is solid'
    assert all(rows[92][x] == 'g' for x in range(74, 82)), 'south gate lane is solid'
    seen = {SPAWN}
    q = deque([SPAWN])
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and rows[ny][nx] == 'g':
                seen.add((nx, ny)); q.append((nx, ny))
    closed = [(x, y) for y in range(H) for x in range(W) if rows[y][x] == 'g' and (x, y) not in seen]
    for x, y in closed: rows[y][x] = 'R'
    walk = sum(r.count('g') for r in rows)
    print('walkable', walk, 'river', sum(r.count('w') for r in rows), 'closed unreachable', len(closed), closed[:20])
    if '--check' in sys.argv: return
    src = open(CS, encoding='utf-8').read()
    body = '\n'.join('            "%s",' % ''.join(r) for r in rows)
    new, n = re.subn(r'(// BEGIN PAINTED ROWS[^\n]*\n\s*static readonly string\[\] Rows =\n\s*\{\n).*?(\n?\s*\};\n\s*// END PAINTED ROWS)',
                     lambda m: m.group(1) + body + '\n        };\n        // END PAINTED ROWS', src, flags=re.S)
    assert n == 1, 'markers not found in ' + CS
    open(CS, 'w', encoding='utf-8', newline='\n').write(new)
    print('wrote', CS)


if __name__ == '__main__':
    main()
