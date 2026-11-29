"""Clover Meadows V5: fit the rows' cliff tiles to the installed ChatGPT painting (the painting is the visual truth, map-design-rules 33).

Used by Tools/build-tau-greybox-rows.py (meadows) when the painted ground is installed (PAINTED in tau_clover_v3_props_layout).
Only tiles within BAND tiles of a tier change in the layout are re-decided (open meadow, water, roads far from cliffs keep the layout):
  - a tile is cliff ('x') when >= FACE_SHARE of its pixels look like a painted cliff face: warm earth (R > G*1.12, R > B*1.35, darker than paths,
    saturated) or stone wall (low saturation, mid value, strong local contrast = mortar / block edges);
  - otherwise it becomes walkable with the ground char of the nearest walkable tile of the same tier;
  - tiles inside a stairs / ramp zone keep the layout (the stairs were painted there; rice-terrace walls stay as laid out);
  - then every walkable step between two different tiers outside a ramp zone is sealed (lower tile made cliff), so a gap in a painted cliff
    can never become a short-cut between tiers. Water / bridge / road / portal / nest / door tiles are never touched.
"""
import os
import numpy as np, cv2
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
T = 64
BAND = 1
FACE_SHARE = 0.38
FORCE_SOLID = [(57, 27, 59, 29),   # F9 review 1 (ChatGPT #6): painted cliff spur between the two central ramps
               (47, 22, 53, 23), (33, 49, 35, 51)]   # F9 review 2: painted extra stair fragments under the shrine / right of Rabbit Hills
# F9 review 2 (ChatGPT, in-game F9 full map): blocked tiles where the painting is walkable (stair tops, landing edges, stray walls)
FORCE_OPEN = [(49, 17, 52, 17), (49, 21, 53, 21), (58, 20, 60, 22), (65, 28, 65, 30),
              (22, 49, 25, 49), (14, 50, 14, 52), (19, 52, 22, 52), (27, 53, 28, 55), (3, 37, 9, 37),
              (58, 18, 60, 19), (14, 49, 21, 49)]   # F9 review 3
FORCE_WATER = [(32, 39, 33, 39), (76, 42, 80, 42), (79, 43, 80, 43)]   # row 43 x72-78 is camp C04 (kept open)   # F9 review 3: painted water left open


def ground():
    tiles = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
    g = np.zeros((64 * T, 96 * T, 3), np.uint8)
    for r in range(4):
        for c in range(4):
            im = np.asarray(Image.open(os.path.join(tiles, "tau-clover-meadows-ground-r%dc%d.png" % (r, c))).convert("RGB"))
            g[r * im.shape[0]:(r + 1) * im.shape[0], c * im.shape[1]:(c + 1) * im.shape[1]] = im
    return g


def face_share(g):
    f = g.astype(np.float32)
    R, G, B = f[..., 0], f[..., 1], f[..., 2]
    mx = f.max(-1); mn = f.min(-1); sat = (mx - mn) / (mx + 1e-3)
    earth = (R > G * 1.12) & (R > B * 1.35) & (mx < 205) & (sat > 0.32)
    grey = cv2.cvtColor(g, cv2.COLOR_RGB2GRAY).astype(np.float32)
    contrast = cv2.GaussianBlur(np.abs(grey - cv2.GaussianBlur(grey, (0, 0), 3)), (0, 0), 4)
    stone = (sat < 0.28) & (mx > 90) & (mx < 200) & (contrast > 9)
    m = earth.astype(np.float32)   # stone walls are left to the layout (the paving of the terraces read as wall)
    return cv2.resize(m, (96, 64), interpolation=cv2.INTER_AREA)


def fit(rows, tier, ramp_at):
    import tau_clover_v3_layout as CL
    in_camp = lambda x, y: any(c[0] - 1 <= x <= c[2] + 1 and c[1] - 1 <= y <= c[3] + 1 for c in CL.CAMPS.values())
    H, W = len(rows), len(rows[0])
    share = face_share(ground())
    near = np.zeros((H, W), bool)
    t = np.array(tier)
    for y in range(H):
        for x in range(W):
            if rows[y][x] == "x": near[max(0, y - BAND):y + BAND + 1, max(0, x - BAND):x + BAND + 1] = True
    keep = set("wBdTtn")
    out = [r[:] for r in rows]
    for y in range(1, H - 3):
        for x in range(2, W - 2):
            if not near[y, x] or rows[y][x] in keep or ramp_at(x, y): continue
            if any(rows[yy][xx] == "r" for yy in range(max(0, y - 2), min(H, y + 3)) for xx in range(max(0, x - 2), min(W, x + 3))): continue   # stone terraces: layout
            if in_camp(x, y): continue   # camps stay open ground (spawn rects)
            if share[y, x] >= FACE_SHARE: out[y][x] = "x"
            elif rows[y][x] == "x":
                cand = [rows[y + dy][x + dx] for dy in (-1, 0, 1, -2, 2) for dx in (-1, 0, 1, -2, 2)
                        if 0 <= y + dy < H and 0 <= x + dx < W and rows[y + dy][x + dx] not in "xwBTtd" and t[y + dy][x + dx] == t[y][x]]
                out[y][x] = cand[0] if cand else "x"
    # stream: re-read from the painted water near the layout's stream (bridge columns kept as laid out)
    g = ground().astype(np.float32)
    blue = ((g[..., 2] > g[..., 0] + 35) & (g[..., 2] > g[..., 1] - 5)).astype(np.float32)
    bshare = cv2.resize(blue, (96, 64), interpolation=cv2.INTER_AREA)
    wl = np.array([[c == "w" for c in r] for r in rows])
    wnear = cv2.dilate(wl.astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
    for y in range(1, H - 3):
        for x in range(2, W - 2):
            if not wnear[y, x] or (45 <= x <= 50 and 33 <= y <= 43) or out[y][x] in "BTtn": continue
            if bshare[y, x] > 0.30 and out[y][x] != "d" and not in_camp(x, y): out[y][x] = "w"   # F9 review: open water at the bank edges
            elif out[y][x] == "w" and bshare[y, x] < 0.2:   # painted bank where the layout had water: dry it, if the column keeps >= 3 water tiles
                col = sum(1 for yy in range(max(0, y - 6), min(H, y + 7)) if out[yy][x] == "w")
                if col - 1 >= 3:
                    cand = [out[y + dy][x] for dy in (-1, 1, -2, 2) if 0 <= y + dy < H and out[y + dy][x] in "ghmbe"]
                    out[y][x] = cand[0] if cand else "g"
    # F9 review: lone cliff tiles the colour test added on brown dirt (invisible walls): drop an added 'x' with < 2 'x' neighbours
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            if out[y][x] == "x" and rows[y][x] != "x" and sum(out[y + dy][x + dx] == "x" for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))) < 2:
                out[y][x] = rows[y][x]
    for x0, y0, x1, y1 in FORCE_OPEN:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if out[y][x] in "xTtw":
                    cand = [out[y + dy][x + dx] for dy, dx in ((0, -1), (0, 1), (-1, 0), (1, 0), (-1, -1), (1, 1)) if out[y + dy][x + dx] in "ghmbernd"]
                    out[y][x] = cand[0] if cand else "g"
    for x0, y0, x1, y1 in FORCE_WATER:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): out[y][x] = "w"
    for x0, y0, x1, y1 in FORCE_SOLID:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): out[y][x] = "x"
    for _ in range(3):   # seal tier short-cuts outside ramps
        changed = False
        for y in range(H - 1):
            for x in range(W - 1):
                for ax, ay, bx, by in ((x, y, x + 1, y), (x, y, x, y + 1)):
                    if out[ay][ax] in "xwTt" or out[by][bx] in "xwTt" or t[ay][ax] == t[by][bx]: continue
                    if ramp_at(ax, ay) or ramp_at(bx, by): continue
                    lx, ly = (ax, ay) if t[ay][ax] < t[by][bx] else (bx, by)
                    if out[ly][lx] in "dBn": lx, ly = (bx, by) if (lx, ly) == (ax, ay) else (ax, ay)
                    if out[ly][lx] in "dBn": continue
                    out[ly][lx] = "x"; changed = True
        if not changed: break
    # pockets the fitting cut off become cliff (no invisible reachable-only-by-teleport patches)
    from collections import deque
    import tau_clover_v3_props_layout as CP   # standing props (trees, boulders) block their footprint in game too
    blocked = set()
    for n, tx, ty in CP.meadows_props(None):
        if n in CP.SIZE and CP.SIZE[n][2] > 0:
            for yy in range(ty - CP.SIZE[n][2] + 1, ty + 1):
                for xx in range(tx, tx + CP.SIZE[n][1]): blocked.add((xx, yy))
    start = (47, 57); seen = {start}; q = deque([start])
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and (nx, ny) not in blocked and out[ny][nx] not in "xwTt": seen.add((nx, ny)); q.append((nx, ny))
    for y in range(H):
        for x in range(W):
            if out[y][x] not in "xwTt" and (x, y) not in seen and (x, y) not in blocked: out[y][x] = "x"
    return out
