"""Sunshore Beach split into two live maps (13/12/2026, user: "cảm giác như vậy sẽ thám hiểm hơn"; plain split first, ChatGPT neutral verdict
docs/reference/art-direction/vivid-chibi/sunshore-map/split/neutral-gate-verdict-chatgpt.txt: no gate, the standard portal light on an open
map edge; extension only if the halves feel short in game).

The Sunshore tools keep building ONE 144 x 96 master (rows, plants, decor, ground cover, sand scatter, occluders: Tools/data/sunshore-beach-master/,
ground chunks straight into the split names by Tools/build-sunshore-hires-ground.py). This script cuts the master at tile x = SPLIT:
  Beach 1 (sunshoreBeach1) = master x 0..SPLIT-1, same coordinates; exit on its right edge (column SPLIT-1, rows PORTAL_ROWS)
  Beach 2 (sunshoreBeach2) = the 54-column west extension (x 0-53) + master x SPLIT..143 at x - 36; entry on its left edge (column 0, same rows), so walking off Beach 1's
                                                                   edge lands on the very next sand of Beach 2 and back
The cut column of each half is solid except the portal lane (map border), and walkable tiles the half's own start cannot reach are closed (rule 6).

Writes: the rows of Assets/Scripts/Maps/SunshoreBeach{1,2}Map.cs, Assets/Scripts/Maps/SunshoreBeachProps.cs, SunshoreBeachDecor.cs,
Assets/Resources/Data/maps/sunshore-beach{1,2}-ground-cover.txt, -sand-scatter.txt, -occluders.json.
Ground chunks: master chunk columns 0-4 = Beach 1, 5-7 = Beach 2 c3-c5 (SPLIT = 90 = 5 chunks of 18 tiles), see build-sunshore-hires-ground.py;
Beach 2 c0-c2 = the west extension (Tools/build-sunshore-beach2-west.py).

Usage: python Tools/split-sunshore-beach.py [--check]   (--check: print counts, write nothing)
"""
import json
import os
import re
import sys
from collections import deque

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MASTER = os.path.join(REPO, 'Tools/data/sunshore-beach-master')
MAPS = os.path.join(REPO, 'Assets/Scripts/Maps')
DATA = os.path.join(REPO, 'Assets/Resources/Data/maps')
W, H = 144, 96
SPLIT = 90                      # = 5 ground chunks of 18 tiles: the halves reuse the chunks as they are
EXT = os.path.join(REPO, 'Tools/data/sunshore-beach2-west')   # Beach 2 west extension (13/12, Tools/build-sunshore-beach2-west.py): 54 new columns
EXT_W = 54
SHIFT2 = SPLIT - EXT_W          # Beach 2 local x = master x - 36 (the extension takes x 0-53)
PORTAL_ROWS = range(73, 78)     # open sand on both sides of the cut (rows 73-77), south-east of Beach 1, far from its start
STARTS = {1: (20, 7), 2: (3, 75)}   # Beach 2 (3,75) is on the west extension now    # SunshoreBeach1Map.StartTx/Ty, SunshoreBeach2Map.StartTx/Ty (local). Beach 1 start moved 13/12 from (32,50) to the sand
                                     # north of the shipwreck (ChatGPT in-game review: the route ran straight south to the exit, 58 tiles)
# ChatGPT in-game review 13/12 (docs/reference/art-direction/vivid-chibi/sunshore-map/split/sunshore-split-ingame-verdict-chatgpt.txt) P1, local inclusive tiles:
CLEAR = {1: [(83, 73, 88, 78)], 2: []}   # no plants / ground-cover clumps hiding the hero right in front of the Beach 1 exit lane
DECOR_MOVE = {}   # (the round-2 move of the chairs beside Beach 2's old arrival is void since the west extension: that spot is mid-map now)


def master_rows():
    s = open(os.path.join(MASTER, 'rows.txt'), encoding='utf-8').read()
    a = s.index('// BEGIN PAINTED ROWS'); b = s.index('// END PAINTED ROWS')
    rows = re.findall(r'"([A-Za-z]+)"', s[a:b])
    assert len(rows) == H and all(len(r) == W for r in rows), 'master rows must be 144 x 96'
    return rows


def half_rows(rows, n):
    if n == 1: g = [list(r[:SPLIT]) for r in rows]
    else:
        ext = open(os.path.join(EXT, 'rows.txt'), encoding='utf-8').read().splitlines()[1:H + 1]
        assert len(ext) == H and all(len(r) == EXT_W for r in ext), 'extension rows must be 54 x 96'
        g = [list(ext[y] + rows[y][SPLIT:]) for y in range(H)]
    edge = len(g[0]) - 1 if n == 1 else 0
    for y in range(H):
        if y in PORTAL_ROWS: g[y][edge] = 'g'
        elif g[y][edge] != 'w': g[y][edge] = 'R'
    # rule 6: close walkable tiles this half's start cannot reach (the master connected them through the other half)
    w = len(g[0]); sx, sy = STARTS[n]
    assert g[sy][sx] == 'g', 'start of Beach %d is solid' % n
    seen = {(sx, sy)}; q = deque([(sx, sy)])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            p = (x + dx, y + dy)
            if 0 <= p[0] < w and 0 <= p[1] < H and p not in seen and g[p[1]][p[0]] == 'g': seen.add(p); q.append(p)
    closed = 0
    for y in range(H):
        for x in range(w):
            if g[y][x] == 'g' and (x, y) not in seen: g[y][x] = 'R'; closed += 1
    return [''.join(r) for r in g], closed


def write_rows(n, rows):
    path = os.path.join(MAPS, 'SunshoreBeach%dMap.cs' % n)
    s = open(path, encoding='utf-8').read()
    a = s.index('// BEGIN PAINTED ROWS'); a = s.index('{', a) + 1
    b = s.index('// END PAINTED ROWS'); b = s.rindex('}', a, b)
    body = '\n'.join('            "%s",' % r for r in rows)
    open(path, 'w', encoding='utf-8', newline='\n').write(s[:a] + '\n' + body + '\n        ' + s[b:])


PROP_RE = re.compile(r'new MapProp\("(\w+)", (\d+), (\d+)\)')


def inside(x, y, rects):
    return any(x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in rects)


def split_props(text, decor=False):
    out = {1: [], 2: []}
    for m in PROP_RE.finditer(text):
        t, x, y = m.group(1), int(m.group(2)), int(m.group(3))
        n = 1 if x < SPLIT else 2
        if n == 2: x -= SHIFT2
        if inside(x, y, CLEAR[n]): continue
        if decor and n in DECOR_MOVE and inside(x, y, [DECOR_MOVE[n][0]]):
            x += DECOR_MOVE[n][1][0]; y += DECOR_MOVE[n][1][1]
        out[n].append((t, x, y))
    return out


def arr(name, props, doc):
    body = '\n'.join('            new MapProp("%s", %d, %d),' % p for p in props)
    return '        /// <summary>%s</summary>\n        public static readonly MapProp[] %s =\n        {\n%s\n        };\n' % (doc, name, body)


def write_props(p):
    open(os.path.join(MAPS, 'SunshoreBeachProps.cs'), 'w', encoding='utf-8', newline='\n').write('''namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach plants (GENERATED by Tools/split-sunshore-beach.py from the master that Tools/cut-sunshore-beach-props.py places by rule on the
    /// 144 x 96 Vivid repaint, Tools/data/sunshore-beach-master/). Beach 2 is local (master x - %d). SunshoreAmbience makes them sway (2D only).
    /// The ground cover / grass-edge / sand-grain / palm-foot layers are Resources/Data/maps/sunshore-beach{1,2}-ground-cover.txt (SunshoreGroundCover).
    /// </summary>
    public static class SunshoreBeachProps
    {
%s
%s    }
}
''' % (SHIFT2, arr('Beach1', p[1], 'Beach 1 (Shipwreck Coast) plants, master x 0-%d.' % (SPLIT - 1)),
       arr('Beach2', p[2], 'Beach 2 (Suncrest Ruins) plants, local x (master x - %d; the west extension x 0-%d has its own placement).' % (SHIFT2, EXT_W - 1))))


def write_decor(master_text, p):
    a = master_text.index('        public static readonly MapProp[] All')
    b = master_text.index('};', a) + 2
    arrays = arr('Beach1', p[1], 'Beach 1 deck chairs / umbrellas (GENERATED by Tools/split-sunshore-beach.py).') + '\n' + \
        arr('Beach2', p[2], 'Beach 2 deck chairs / umbrellas, local x (master x - %d).' % SHIFT2)
    s = master_text[:a] + arrays.rstrip('\n') + master_text[b:]
    s = s.replace('Resources/Data/maps/sunshore-sand-scatter.txt', 'Resources/Data/maps/sunshore-beach{1,2}-sand-scatter.txt')
    open(os.path.join(MAPS, 'SunshoreBeachDecor.cs'), 'w', encoding='utf-8', newline='\n').write(s)


def split_text_data(name, out_name, ext_name=None):
    """C / M / F / D lines: 'tag type x y ...'; P lines: 'P x y rx ry'; S and # lines go to both halves."""
    halves = {1: [], 2: []}
    for line in open(os.path.join(MASTER, name), encoding='utf-8').read().split('\n'):
        t = line.split(' ')
        if len(line) < 3 or line[0] == '#' or t[0] == 'S':
            for n in (1, 2): halves[n].append(line)
            continue
        i = 1 if t[0] == 'P' else 2
        x = float(t[i])
        n = 1 if x < SPLIT else 2
        lx = x - (0 if n == 1 else SHIFT2)
        if t[0] in ('C', 'F') and inside(int(lx), int(float(t[3])), CLEAR[n]): continue   # plants / palm-foot clumps of a cleared spot
        if n == 2: t[i] = '%.2f' % lx
        halves[n].append(' '.join(t))
    ext = os.path.join(EXT, ext_name) if ext_name else None
    if ext and os.path.exists(ext):   # the west extension's own placement (already local)
        halves[2] += open(ext, encoding='utf-8').read().splitlines()
    for n in (1, 2):
        lines = [l for l in halves[n] if l != '']
        lines[0] += ' | Beach %d, split by Tools/split-sunshore-beach.py%s' % (n, '' if n == 1 else ' (x - %d)' % SHIFT2)
        open(os.path.join(DATA, out_name % n), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
    return {n: len(halves[n]) for n in halves}


def split_occluders():
    d = json.load(open(os.path.join(MASTER, 'sunshore-beach-occluders.json'), encoding='utf-8'))
    tile = d['tile']
    for n in (1, 2):
        pieces = []
        for p in d['pieces']:
            if (p['tx'] < SPLIT) != (n == 1): continue
            q = dict(p)
            if n == 2: q['tx'] -= SHIFT2; q['mx'] -= SHIFT2 * tile
            pieces.append(q)
        out = dict(d)
        if n == 2 and os.path.exists(os.path.join(EXT, 'occluders.json')):   # west extension pieces (page 1, already local)
            pieces += json.load(open(os.path.join(EXT, 'occluders.json'), encoding='utf-8')); out['pages'] = 2
        out['pieces'] = pieces
        json.dump(out, open(os.path.join(DATA, 'sunshore-beach%d-occluders.json' % n), 'w', encoding='utf-8'), indent=1)
        print('occluders beach%d: %d pieces' % (n, len(pieces)))


def main():
    check = '--check' in sys.argv
    rows = master_rows()
    for n in (1, 2):
        r, closed = half_rows(rows, n)
        print('Beach %d: %d x %d, walkable %d, closed unreachable %d' % (n, len(r[0]), H, sum(c == 'g' for l in r for c in l), closed))
        if not check: write_rows(n, r)
    props = split_props(open(os.path.join(MASTER, 'SunshoreBeachProps.master.txt'), encoding='utf-8').read())
    dtext = open(os.path.join(MASTER, 'SunshoreBeachDecor.master.txt'), encoding='utf-8').read()
    decor = split_props(dtext[dtext.index('MapProp[] All'):], decor=True)
    for d, f in ((props, 'props.txt'), (decor, 'decor.txt')):   # west extension plants / chairs (already local)
        ep = os.path.join(EXT, f)
        if os.path.exists(ep): d[2] = [(m.group(1), int(m.group(2)), int(m.group(3))) for m in PROP_RE.finditer(open(ep, encoding='utf-8').read())] + d[2]
    print('plants', {n: len(v) for n, v in props.items()}, 'decor', {n: len(v) for n, v in decor.items()})
    if check: return
    write_props(props)
    write_decor(dtext, decor)
    print('cover', split_text_data('sunshore-ground-cover.txt', 'sunshore-beach%d-ground-cover.txt', 'cover.txt'))
    print('scatter', split_text_data('sunshore-sand-scatter.txt', 'sunshore-beach%d-sand-scatter.txt', 'scatter.txt'))
    split_occluders()


if __name__ == '__main__':
    main()
