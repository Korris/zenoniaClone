"""Footprint collision for maps painted as ONE picture (04/12/2026, docs/map-design-rules.md rule 11).

User (04/12/2026): "collision của các đồ vật đang làm sai rule rồi: khi user đi qua các đồ vật, tòa nhà mà đi ở trên thì user sẽ bị che, nhưng khi
đụng ngang cây cột đèn hoặc đi từ dưới lên thì sẽ bị đụng". Standard 2.5D rule: an object blocks only at its BASE on the ground; everything above the
base (roof, upper walls, lamp shaft / head, canopy, statue) is height: the hero walks behind it and is hidden by it (occluder overlay sorted at the base).

The painted rows mark whole object silhouettes solid. In a south-facing oblique picture an object standing on footprint rows [b - D + 1, b] with
height Hh covers picture rows [b - D - Hh + 1, b]: its top Hh picture rows hide ground that lies BEHIND it. So per column, every vertical run of
solid tiles is first split into OBJECTS where the picture shows ground between them (a lamp post right north of a bench: the run would otherwise
be one "building" and its lamp base would open), then every object whose tile above is open ground (or the foot of the object above it) keeps
only its bottom `foot` rows solid and opens up to `max_open` rows (Aurelith: 2) from its top:
  object of 1-3 tiles (lamp post, tree, planter, bench): foot 1 (the base row; isolated ones become a base ellipse in TileMapBase.RoundIsolatedSolids)
  object of 4+ tiles (building, wall block, statue): foot = max(2, ceil(L / 2)) (roof depth ~ facade height in this art); its foot tiles get
  the char `house_ch` so RoundIsolatedSolids never turns a small house footprint into an ellipse.
Never opened: objects below a protected tile (painted stairs, raised terraces: walking "behind" their edge would be a shortcut off the terrace),
objects that touch a protected tile sideways once opened, objects inside `no_open` rects, runs reaching the HUD rows. Opened tiles that the
flood fill from `start` cannot reach are closed again.
Returns the new grid and the objects [(x, top, base, opened)] (opened may be 0 for a lamp whose head stands on open tiles) that
Tools/painted_map_occluders.py cuts into occluder sprites.
"""
import math

import numpy as np
from scipy import ndimage as ndi

T = 64   # px per tile of the installed ground


def load_chunks(pattern, rows, cols):
    """The installed ground as one RGB array from its chunk PNGs (pattern with %d row, %d col)."""
    from PIL import Image
    parts = [[np.asarray(Image.open(pattern % (r, c)).convert("RGB")) for c in range(cols)] for r in range(rows)]
    return np.concatenate([np.concatenate(p, axis=1) for p in parts], axis=0)


def detect_posts(img, template_path, thr=0.5, scales=(0.9, 1.0, 1.1)):
    """Lamp posts (thin standing things with one template) found by template matching on the picture at half size:
    [(score, x, y, w, h)] boxes in picture px, strongest first, one per lamp. The base tile is (x + w // 2) // T, (y + h - 8) // T."""
    import cv2
    from PIL import Image
    tpl = np.asarray(Image.open(template_path).convert("RGB"))
    small = cv2.resize(img, (img.shape[1] // 2, img.shape[0] // 2), interpolation=cv2.INTER_AREA)
    hits = []
    for sc in scales:
        t = cv2.resize(tpl, None, fx=0.5 * sc, fy=0.5 * sc, interpolation=cv2.INTER_AREA)
        r = cv2.matchTemplate(small, t, cv2.TM_CCOEFF_NORMED)
        ys, xs = np.nonzero(r > thr)
        hits += [(float(r[y, x]), int(x * 2), int(y * 2), t.shape[1] * 2, t.shape[0] * 2) for y, x in zip(ys, xs)]
    hits.sort(reverse=True)
    keep = []
    for h in hits:
        if all(abs(h[1] - k[1]) > 50 or abs(h[2] - k[2]) > 120 for k in keep): keep.append(h)
    return keep


def post_base(box):
    _, x, y, w, h = box
    return (x + w // 2) // T, (y + h - 8) // T


def foot_rows(length):
    return 1 if length <= 3 else max(2, int(math.ceil(length / 2.0)))


def object_mask(img, old, open_ch="p"):
    """True = object pixel (not walkable ground paint). A colour histogram learned per map from the rows: pixels of open tiles far from any solid tile
    are ground, pixels of solid tiles objects; closed so thin grout lines stay ground, opened + small specks dropped."""
    solid = np.array([[ch != open_ch for ch in r] for r in old])
    far_open = ~ndi.binary_dilation(solid, structure=np.ones((3, 3)))
    q = (img // 16).astype(np.int32); key = (q[..., 0] << 8) | (q[..., 1] << 4) | q[..., 2]
    tile_open = np.kron(far_open, np.ones((T, T), bool)).astype(bool)
    tile_solid = np.kron(solid, np.ones((T, T), bool)).astype(bool)
    co = np.bincount(key[tile_open], minlength=4096).astype(np.float64)
    cs = np.bincount(key[tile_solid], minlength=4096).astype(np.float64)
    co /= max(1.0, co.sum()); cs /= max(1.0, cs.sum())
    ground = (co > 0.7 * cs + 2e-6)[key]   # 0.7: clean lamp / tree / bench silhouettes on the Aurelith paving (1.5 kept lit paving as object)
    ground = ndi.binary_closing(ground, structure=np.ones((5, 5)))
    obj = ndi.binary_opening(~ground, structure=np.ones((3, 3)))
    lab, _ = ndi.label(obj)
    obj &= np.bincount(lab.ravel())[lab] >= 60
    return obj


def split_run(obj, x, y0, y1, gap_cov=0.02, min_gap_px=8, narrow=0.35, wide=0.82):
    """Tile segments [(top, bottom)] of the solid run y0..y1 in column x, cut (1) where the picture shows a band of ground across the column (a lamp
    north of a bench), (2) where a narrow thing (lamp pole, trunk: < 35 % of the column over 24 px) stands right on a wide one (> 82 % over 24 px: planter, wall, house; a lantern is ~60 %)
    without ground between: the narrow thing's base ends the first segment."""
    if obj is None or y1 == y0: return [(y0, y1)]
    cov = obj[y0 * T:(y1 + 1) * T, x * T:(x + 1) * T].mean(1)
    n = len(cov)
    cuts = []
    empty = cov < gap_cov
    i = 0
    while i < n:
        if not empty[i]: i += 1; continue
        j = i
        while j < n and empty[j]: j += 1
        if j - i >= min_gap_px and i > 0 and j < n:            # interior gap only
            b = int(round((i + j) / 2.0 / T))
            if 0 < b <= y1 - y0: cuts.append(b)
        i = j
    c = np.concatenate([[0.0], np.cumsum(cov)])
    for i in range(24, n - 24):
        if (c[i] - c[i - 24]) / 24.0 < narrow and (c[i + 24] - c[i]) / 24.0 > wide:
            b = (i - 4) // T + 1                                 # the narrow thing's base tile ends the segment
            if 0 < b <= y1 - y0: cuts.append(b)
            break
    cuts = sorted(set(cuts))
    segs, top = [], y0
    for b in cuts: segs.append((top, y0 + b - 1)); top = y0 + b
    segs.append((top, y1))
    return segs


def footprint_open(g, solid="T", open_ch="p", house_ch="H", protect=(), no_open=(), max_open=2, hud_rows=3, obj=None, start=None, keep_solid=(), posts=(), post_rows=3, no_split=()):
    """keep_solid: hand list of (x, y) base tiles that never open (a lamp standing on a planter: no ground between them in the picture).
    no_split: rects (x0, y0, x1, y1) whose runs are one object whatever the picture shows (a statue with gaps between its arms).
    posts: lamp boxes from detect_posts: the base tile is solid whatever the classifier said, the up to `post_rows` tiles above it open when
    the lamp is the only thing in them (an occluder piece per post, Tools/painted_map_occluders.py)."""
    H, W = len(g), len(g[0])
    g0 = g
    g = [list(r) for r in g]
    protect = set(protect); keep_solid = set(keep_solid)
    def in_rects(x, y): return any(x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in no_open)
    objs = []
    for x in range(1, W - 1):
        y = 1
        while y < H - hud_rows:
            if g[y][x] != solid: y += 1; continue
            y0 = y
            while y < H and g[y][x] == solid: y += 1
            y1 = y - 1
            if y1 >= H - hud_rows: continue                     # base under the HUD band: leave it
            # only the TOP object of a run opens (walked behind from the open tile above); objects below it in the same column stay solid
            # (opening them would need a way in from the side: a false split inside a building must never open its middle)
            whole = any(a <= x <= c and b <= y0 <= d for a, b, c, d in no_split)
            s0, s1 = (y0, y1) if whole else split_run(obj, x, y0, y1)[0]
            if g[s0 - 1][x] == open_ch and (x, s0 - 1) not in protect:
                L = s1 - s0 + 1
                k = min(L - foot_rows(L), max_open)
                for yy in range(s0, s0 + max(0, k)):
                    if (x, yy) in keep_solid: k = yy - s0; break
                if any(in_rects(x, yy) for yy in range(s0, s1 + 1)): continue
                if k > 0 and any((xx, yy) in protect for yy in range(s0, s0 + k) for xx in (x - 1, x + 1)): k = 0
                if k > 0 or L <= 3: objs.append([x, s0, s1, max(0, k)])
    for x, s0, s1, k in objs:
        for yy in range(s0, s0 + k): g[yy][x] = open_ch
        if s1 - s0 + 1 >= 4 and k > 0:
            for yy in range(s0 + k, s1 + 1): g[yy][x] = house_ch
    for box in posts:
        bx, by = post_base(box)
        if not (0 < bx < W - 1 and post_rows < by < H - hud_rows) or any(in_rects(bx, by) for _ in [0]): continue
        if g[by][bx] == open_ch: g[by][bx] = solid
        _, px, py, pw, ph = box
        for yy in range(by - 1, by - post_rows - 1, -1):
            if g[yy][bx] == open_ch: continue
            if g[yy][bx] not in (solid, house_ch) or (bx, yy) in protect or (bx - 1, yy) in protect or (bx + 1, yy) in protect: break
            band = obj[yy * T:(yy + 1) * T, bx * T:(bx + 1) * T].copy() if obj is not None else None
            if band is not None:
                band[:, max(0, px - 6 - bx * T):max(0, px + pw + 6 - bx * T)] = False
                if band.mean() > 0.12: break        # something else stands in this tile too (planter, wall, canopy)
            g[yy][bx] = open_ch
    opened_here = {(x, y) for y in range(H) for x in range(W) if g[y][x] == open_ch and g0[y][x] != open_ch}
    if start is not None:   # opened tiles nobody can reach (behind a lower object, walled in sideways) close again
        seen, st = set(), [start]
        while st:
            cx, cy = st.pop()
            if (cx, cy) in seen or not (0 <= cx < W and 0 <= cy < H) or g[cy][cx] != open_ch: continue
            seen.add((cx, cy)); st += [(cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)]
        for (cx, cy) in opened_here:
            if (cx, cy) not in seen: g[cy][cx] = solid
        for o in objs:
            x, s0, s1, k = o
            for yy in range(s0, s0 + k):
                if (x, yy) not in seen: g[yy][x] = solid
            while o[3] > 0 and (x, s0 + o[3] - 1) not in seen: o[3] -= 1
            if all((x, yy) not in seen for yy in range(s0, s0 + k)): o[3] = 0
    objs = [o for o in objs if o[3] > 0 or o[2] - o[1] + 1 <= 3]
    return g, [tuple(o) for o in objs]
