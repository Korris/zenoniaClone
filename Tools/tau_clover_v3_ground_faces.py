"""Clover Meadows V3.1 "Layered Meadow": paints the visible tier faces onto the ground built by Tools/build-tau-25d-ground.py (post="clover_v3").

Why: the Trickster study (docs/reference/world-design/clover-v2-diagonal/clover-v2-analysis-trickster-chatgpt.txt) found the 3D feel comes from
raised tiers whose south-facing faces are visible: bright top, darker face, darkest foot + contact shadow. The camera looks from the south, so a
face hangs straight DOWN from every edge of a raised area, over the cliff tile row the layout made solid (Tools/tau_clover_v3_layout.py).
The face art is three seamless bands ChatGPT painted for this map (Assets/ArtLibrary/maps/taurus/clover-v3/clover-v3-cliff-bands-chatgpt-1.png):
1 = earth bank L0->L1 (grass lip, roots), 2 = mossy old stone L1->L2, 3 = low wet stream bank.
Per pixel column the distance to the edge above is measured, so a slanted (diagonal) edge gets a slanted face for free. Ramp / stairs rects
hide the face (the stairs are a prop, the earthen ramps are road texture). Contact shadow under each face foot, a soft lip highlight along the
other edges, lit tops a few % brighter per tier.
"""
import os
import numpy as np, cv2
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHEET = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "clover-v3", "clover-v3-cliff-bands-chatgpt-1.png")
FACE_TILES = {1: 2.0, 2: 2.0, "bank": 0.42}   # V3.4 (lead review): south faces 2 tiles tall over the 2 solid face rows (tau_clover_v3_layout.FACE_ROWS)
TOP_GAIN = {1: 1.05, 2: 1.08}                    # lit tops (ChatGPT: top surfaces read brighter than the faces)
TAPER_TILES = 1.8                                # V3.5: face height fades to 0 over this many tiles toward a ramp / stairs
SHADOW = (0.32, 0.28)                            # V3.2 review: foot band 25-35 %, 8-14 px                            # contact shadow alpha and depth (tiles) under a face foot (spec 0.30-0.45 contact, soft 5-12 px)


def bands():
    """[(rgba float array, dirt_start_row)] of the 3 bands, magenta keyed, made seamless left-right."""
    im = np.asarray(Image.open(SHEET).convert("RGB")).astype(np.float32)
    R, G, B = im[..., 0], im[..., 1], im[..., 2]
    key = np.clip((np.minimum(R, B) - G - 90) / 60.0, 0, 1)            # pure #FF00FF -> 1
    alpha = 1 - key
    rgb = im.copy()                                                      # despill the pink fringe
    spill = np.clip(np.minimum(R, B) - G, 0, None)[..., None] * key[..., None]
    rgb -= spill * np.array([1, 0, 1], np.float32) * 0.8
    rows_op = (alpha > 0.5).mean(axis=1) > 0.35
    out, y = [], 0
    while y < len(rows_op):
        if rows_op[y]:
            y0 = y
            while y < len(rows_op) and rows_op[y]: y += 1
            # extend over the ragged grass tips above / the tufts below (rows with some opaque pixels)
            a0, a1 = y0, y
            while a0 > 0 and (alpha[a0 - 1] > 0.5).mean() > 0.02: a0 -= 1
            while a1 < len(rows_op) and (alpha[a1] > 0.5).mean() > 0.02: a1 += 1
            band = np.dstack([rgb[a0:a1], alpha[a0:a1, :, None] * 255])
            green = ((G[a0:a1] > R[a0:a1] * 1.08) & (G[a0:a1] > B[a0:a1] * 1.2) & (alpha[a0:a1] > 0.5)).mean(axis=1)
            dirt = next((i for i in range(int(len(green) * 0.15), len(green)) if green[i] < 0.45), len(green) // 3)
            out.append((seamless_x(band), dirt))
        y += 1
    assert len(out) == 3, "expected 3 bands, got %d" % len(out)
    return out


def seamless_x(band, ov=96):
    h, w = band.shape[:2]
    t = np.linspace(0, 1, ov, dtype=np.float32)[None, :, None]
    head = band[:, :ov] * t + band[:, w - ov:] * (1 - t)
    return np.concatenate([head, band[:, ov:w - ov]], axis=1)


def column_distances(inside):
    """For every pixel: px below the nearest inside pixel above it in its column (outside pixels), and px above the next outside pixel (inside)."""
    H, W = inside.shape
    yy = np.arange(H, dtype=np.float32)[:, None]
    last_in = np.maximum.accumulate(np.where(inside, yy, -1e9), axis=0)
    below = yy - last_in
    nxt_out = np.minimum.accumulate(np.where(~inside, yy, 1e9)[::-1], axis=0)[::-1]
    above = nxt_out - yy
    return below, above


def paint_face(out, inside, band, dirt, face_px, T, hide):
    """Composite one band hanging from every south edge of `inside` (bool px mask). Returns the foot-shadow alpha."""
    rgba, d0 = band
    h_b = rgba.shape[0]
    k = face_px / float(h_b - d0)                                         # map px per band px
    rb = cv2.resize(rgba, (max(8, int(rgba.shape[1] * k)), max(4, int(h_b * k))), interpolation=cv2.INTER_AREA)
    lip = int(round(d0 * k))
    H, W = inside.shape
    below, above = column_distances(inside)
    s = np.where(inside, -above, below)                                   # signed px from the edge: lip above (<0), face below (>0)
    # V3.5 (user: short cliff segments end with abrupt cut ends): the face shrinks to nothing over ~1.8 tiles toward every ramp / stairs,
    # so a cliff end melts into the slope instead of stopping like a cut board
    dist = cv2.distanceTransform((hide < 0.5).astype(np.uint8), cv2.DIST_L2, 5)
    t = np.clip(dist / (TAPER_TILES * T), 0, 1); f = t * t * (3 - 2 * t)
    fh = face_px * f
    sf = np.where(s <= 0, s, np.where(s <= fh, s / np.maximum(f, 1e-3), face_px + (s - fh)))
    row = (sf + lip).astype(np.int32)
    ok = (row >= 0) & (row < rb.shape[0]) & (s > -lip - 1) & ((s <= 0) | (f > 0.04))
    col = (np.arange(W)[None, :] % rb.shape[1]).repeat(H, 0)
    rr = np.clip(row, 0, rb.shape[0] - 1)
    samp = rb[rr, col]
    a = (samp[..., 3] / 255.0) * ok * np.clip(f * 2.5, 0, 1)
    out[:] = out * (1 - a[..., None]) + samp[..., :3] * a[..., None]
    d = (s - fh) / (SHADOW[1] * T)
    return np.where((~inside) & (d >= 0) & (d <= 1), SHADOW[0] * np.clip(1 - d, 0, 1) ** 1.5, 0).astype(np.float32) * f


def solid_mask(tile_mask, T, seed):
    """Thresholded soft mask without the slivers a single protruding tile leaves (round 4: thin brown 'poles' of side face)."""
    m = (soft_mask(tile_mask, T, seed=seed) > 0.5).astype(np.uint8)
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(1.1 * T) | 1,) * 2)   # round 4b: 0.5 tile still left a pointed corner (a face sliver)
    return cv2.morphologyEx(m, cv2.MORPH_OPEN, k).astype(bool)


def soft_mask(tile_mask, T, sigma=0.45, seed=5):
    W, H = tile_mask.shape[1] * T, tile_mask.shape[0] * T
    big = cv2.resize(tile_mask.astype(np.float32), (W, H), interpolation=cv2.INTER_NEAREST)
    rng = np.random.RandomState(seed)
    n = cv2.resize(rng.rand(tile_mask.shape[0] * 2, tile_mask.shape[1] * 2).astype(np.float32), (W, H), interpolation=cv2.INTER_CUBIC)
    return cv2.GaussianBlur(big, (0, 0), sigma * T) + (n - 0.5) * 0.18


def apply(out, rows, T):
    import sys
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    import tau_clover_v3_layout as CL
    _, tier = CL.rows()
    tier = np.array(tier, np.int32)
    Hpx, Wpx = out.shape[:2]
    b = bands()
    hide_t = np.zeros(tier.shape, np.float32)
    for r, kind, d in CL.RAMPS.values():
        hide_t[r[1]:r[3] + 1, r[0]:r[2] + 1] = 1   # V3.5: exact rect; the faces / side faces taper out over TAPER_TILES around it   # 1 row margin: no stub of side face left just above / below a ramp
    hide = np.clip(cv2.GaussianBlur(cv2.resize(hide_t, (Wpx, Hpx), interpolation=cv2.INTER_NEAREST), (0, 0), 0.25 * T), 0, 1)
    shade = np.zeros((Hpx, Wpx), np.float32)
    nohide = 1 - hide
    dist = cv2.distanceTransform((hide < 0.5).astype(np.uint8), cv2.DIST_L2, 5)
    tt = np.clip(dist / (TAPER_TILES * T), 0, 1); side_hide = 1 - tt * tt * (3 - 2 * tt)
    for level in (1, 2):
        m = solid_mask(tier >= level, T, level)
        lit = cv2.GaussianBlur(m.astype(np.float32), (0, 0), 0.2 * T)
        out *= (1 + (TOP_GAIN[level] - 1) * lit)[..., None]
        # edges with no visible face (W / E / N): a soft dark rim on the lower ground right outside the edge
        rim = np.clip(cv2.GaussianBlur(m.astype(np.float32), (0, 0), 0.18 * T) * (~m), 0, 1)
        shade = np.maximum(shade, rim * 0.28 * nohide)
        shade = np.maximum(shade, paint_face(out, m, b[level - 1], None, FACE_TILES[level] * T, T, hide))
        paint_sides(out, m, b[level - 1], FACE_TILES[level] * T, T, side_hide)
    wt = np.array([[c in "wB" for c in r] for r in rows], np.float32)
    land = soft_mask(1 - wt, T, sigma=0.47, seed=9) > 0.5   # same smoothing as the water material (water_sigma 30 px)
    bank = b[2]
    rgba, d0 = bank
    keep = int(rgba.shape[0] * 0.80)                                    # drop the painted water strip at the band foot (our own water shows)
    shade = np.maximum(shade, paint_face(out, land, (rgba[:keep], d0), None, FACE_TILES["bank"] * T, T, np.zeros_like(hide)) * 0.6)
    # water a little calmer (review: wave contrast -20-30 %), a wet dark lip + broken foam where the far (south) bank meets the water
    wsoft = cv2.GaussianBlur((~land).astype(np.float32), (0, 0), 2)
    wm = (~land)
    mean = cv2.GaussianBlur(out, (0, 0), 0.6 * T)
    out[wm] = mean[wm] + (out[wm] - mean[wm]) * 0.74
    lip = (wm & np.roll(land, -7, axis=0)).astype(np.float32)          # water within 7 px above the south bank
    lip = cv2.GaussianBlur(lip, (0, 0), 2.5) * wm
    out *= (1 - 0.19 * lip)[..., None]
    # V3.3 (review 2): a wet earth strip ~6 px on the land side of the south bank, 15-20 % darker, a touch brown
    wet = (land & np.roll(wm, 6, axis=0)).astype(np.float32)
    wet = cv2.GaussianBlur(wet, (0, 0), 1.5) * land
    out[:] = out * (1 - 0.17 * wet[..., None]) + (out * np.array([1.04, 0.97, 0.88], np.float32) - out) * 0.5 * wet[..., None]
    foam_n = cv2.resize(np.random.RandomState(4).rand(Hpx // 24 + 1, Wpx // 24 + 1).astype(np.float32), (Wpx, Hpx), interpolation=cv2.INTER_CUBIC)
    foam = (wm & np.roll(land, -11, axis=0) & ~np.roll(land, -5, axis=0)).astype(np.float32) * np.clip((foam_n - 0.68) * 5, 0, 1)   # V3.3: foam on ~25 % of the bank
    foam = cv2.GaussianBlur(foam, (0, 0), 1.5)
    out[:] = out * (1 - 0.35 * foam[..., None]) + np.array([228, 242, 238], np.float32) * 0.35 * foam[..., None]
    # forest floor AO: ground under / round the forest rows a little darker (review: 8-15 % under big clusters)
    ft = np.array([[c == "t" for c in r] for r in rows], np.float32)
    ao = cv2.GaussianBlur(cv2.resize(ft, (Wpx, Hpx), interpolation=cv2.INTER_LINEAR), (0, 0), 0.9 * T)
    shade = np.maximum(shade, np.clip(ao, 0, 1) * 0.13 * land)
    ruins(out, rows, T)
    coping(out, tier, T)
    meadow_variation(out, rows, T)
    shade = np.maximum(shade, tree_shade(Hpx, Wpx, T) * land)
    shade = cv2.GaussianBlur(shade, (0, 0), 0.05 * T)
    return out * (1 - shade)[..., None]


def paint_sides(out, inside, band, face_px, T, hide):
    """V3.2 (review 1, "vách mỏng khi chuyển hướng"): the W / E edges show a narrow side face too, as if the camera looked a little from both
    south-west and south-east: lit west sides 86 %, shaded east sides 74 % of the band, 0.3 tile wide, sliding down to the face foot."""
    rgba, d0 = band
    h_b = rgba.shape[0]
    k = face_px / float(h_b - d0)
    rb = cv2.resize(rgba, (max(8, int(rgba.shape[1] * k)), max(4, int(h_b * k))), interpolation=cv2.INTER_AREA)
    lip = int(round(d0 * k)); fh = rb.shape[0] - lip
    H, W = inside.shape
    dx, dy = int(0.45 * T), int(0.55 * face_px)   # V3.4: wider side faces
    face = np.zeros_like(inside); face[dy:] = inside[:-dy]
    for sx, gain in ((-dx, 0.86), (dx, 0.74)):
        sh = np.zeros_like(inside)
        if sx > 0: sh[dy:, sx:] = inside[:-dy, :-sx]
        else: sh[dy:, :sx] = inside[:-dy, -sx:]
        side = sh & ~inside & ~face
        ys, xs = np.nonzero(side)
        if len(ys) == 0: continue
        samp = rb[lip + (ys % max(1, fh)), xs % rb.shape[1]]
        a = (samp[:, 3] / 255.0) * (1 - hide[ys, xs])
        out[ys, xs] = out[ys, xs] * (1 - a[:, None]) + samp[:, :3] * gain * a[:, None]


def ruins(out, rows, T):
    """V3.2 (review 1): the Old Road / shrine terraces ('r') get patches of old paving (~30 % of their area) so they read as ruins, not grey boxes."""
    plaza = np.asarray(Image.open(os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "ground", "plaza.png")).convert("RGB")).astype(np.float32)
    Hpx, Wpx = out.shape[:2]
    rep = int(5 * T)
    tile = cv2.resize(plaza, (rep, rep), interpolation=cv2.INTER_AREA)
    tiled = np.tile(tile, (Hpx // rep + 1, Wpx // rep + 1, 1))[:Hpx, :Wpx]
    tiled = tiled * np.array([0.93, 0.95, 0.90], np.float32)            # weathered, a touch green-grey
    rt = np.array([[c in "r" for c in r] for r in rows], np.float32)
    area = cv2.GaussianBlur(cv2.resize(rt, (Wpx, Hpx), interpolation=cv2.INTER_NEAREST), (0, 0), 0.5 * T)
    n = cv2.resize(np.random.RandomState(12).rand(Hpx // T * 2 + 2, Wpx // T * 2 + 2).astype(np.float32), (Wpx, Hpx), interpolation=cv2.INTER_CUBIC)
    n2 = cv2.resize(np.random.RandomState(13).rand(Hpx // 8 + 2, Wpx // 8 + 2).astype(np.float32), (Wpx, Hpx), interpolation=cv2.INTER_CUBIC)
    edge = cv2.resize(np.random.RandomState(14).rand(Hpx // (T // 2) + 2, Wpx // (T // 2) + 2).astype(np.float32), (Wpx, Hpx), interpolation=cv2.INTER_CUBIC)
    area = area + (edge - 0.5) * 0.9                                     # V3.3 (review 2): ragged 0.3-0.7 tile edge, bits spill onto the grass
    a = np.clip((n - 0.58) * 6, 0, 1) * np.clip((n2 - 0.25) * 3, 0, 1) * np.clip((area - 0.6) * 3, 0, 1)   # broken: grass grows through
    out[:] = out * (1 - 0.85 * a[..., None]) + tiled * 0.85 * a[..., None]


def coping(out, tier, T):
    """V3.4 (lead: "Old Road looks like a paving rectangle pasted on grass"): a raised rim of pale dressed stone ~0.35 tile wide just inside the
    W / E / N edges of every L2 terrace (the south edge has its face + grass lip), with a thin dark joint, so the terrace reads as built up."""
    m = solid_mask(tier >= 2, T, 2)
    Hpx, Wpx = m.shape
    er = cv2.erode(m.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * int(0.35 * T) + 1,) * 2)).astype(bool)
    below, above = column_distances(m)
    band = m & ~er & (above > 0.6 * T)                                  # not along the south edge (the face lip is there)
    plaza = np.asarray(Image.open(os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "ground", "plaza.png")).convert("RGB")).astype(np.float32)
    rep = int(2.5 * T)
    tile = cv2.resize(plaza, (rep, rep), interpolation=cv2.INTER_AREA) * 1.12
    tiled = np.tile(tile, (Hpx // rep + 1, Wpx // rep + 1, 1))[:Hpx, :Wpx]
    a = cv2.GaussianBlur(band.astype(np.float32), (0, 0), 1.2)
    out[:] = out * (1 - 0.9 * a[..., None]) + np.clip(tiled, 0, 255) * 0.9 * a[..., None]
    joint = cv2.GaussianBlur((er & ~cv2.erode(er.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)).astype(np.float32), (0, 0), 1.0) * (above > 0.6 * T)
    out *= (1 - 0.3 * joint)[..., None]


def meadow_variation(out, rows, T):
    """V3.4 (lead: "large empty flat grass areas"): on the open grass ('g' / 'h'): broad light / shade tone patches (+-7 % over 3-7 tiles),
    worn dirt spots (~4 % of the area, soft, broken) and darker clover clumps, so no screen of meadow is one flat colour."""
    Hpx, Wpx = out.shape[:2]
    g = np.array([[c in "gh" for c in r] for r in rows], np.float32)
    gm = np.clip(cv2.GaussianBlur(cv2.resize(g, (Wpx, Hpx), interpolation=cv2.INTER_NEAREST), (0, 0), 0.6 * T), 0, 1)
    def noise(cells_y, cells_x, seed):
        return cv2.resize(np.random.RandomState(seed).rand(cells_y, cells_x).astype(np.float32), (Wpx, Hpx), interpolation=cv2.INTER_CUBIC)
    tone = (noise(Hpx // (5 * T) + 2, Wpx // (5 * T) + 2, 31) - 0.5) * 0.14 + (noise(Hpx // (2 * T) + 2, Wpx // (2 * T) + 2, 32) - 0.5) * 0.06
    out *= (1 + tone * gm)[..., None]
    dirt = np.asarray(Image.open(os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "ground", "dirt.png")).convert("RGB")).astype(np.float32)
    rep = int(3 * T)
    dt = np.tile(cv2.resize(dirt, (rep, rep), interpolation=cv2.INTER_AREA), (Hpx // rep + 1, Wpx // rep + 1, 1))[:Hpx, :Wpx] * 0.95
    # worn spots: soft irregular ellipses (round 4: thresholded coarse noise gave box-like stamps), broken up by fine noise
    rng = np.random.RandomState(33)
    sm = np.zeros((Hpx // 8 + 1, Wpx // 8 + 1), np.float32); k8 = T / 8.0
    for _ in range(int(Wpx * Hpx / (T * T) / 70)):
        cx, cy = rng.rand() * sm.shape[1], rng.rand() * sm.shape[0]
        cv2.ellipse(sm, (int(cx), int(cy)), (int(k8 * (0.8 + rng.rand() * 1.6)), int(k8 * (0.5 + rng.rand() * 0.9))), rng.rand() * 180, 0, 360, 1.0, -1)
    sm = cv2.resize(cv2.GaussianBlur(sm, (0, 0), 1.6), (Wpx, Hpx), interpolation=cv2.INTER_LINEAR)
    worn = np.clip(sm * 1.3, 0, 1) * np.clip((noise(Hpx // 10 + 2, Wpx // 10 + 2, 34) - 0.25) * 2.2, 0, 1)
    worn = cv2.GaussianBlur(worn, (0, 0), 2) * gm * 0.55
    out[:] = out * (1 - worn[..., None]) + dt * worn[..., None]
    clover = np.clip((noise(Hpx // T + 2, Wpx // T + 2, 35) - 0.7) * 6, 0, 1) * np.clip((noise(Hpx // 12 + 2, Wpx // 12 + 2, 36) - 0.35) * 3, 0, 1)
    clover = cv2.GaussianBlur(clover, (0, 0), 2) * gm
    out[:] = out * (1 - 0.35 * clover[..., None]) + out * np.array([0.78, 0.92, 0.70], np.float32) * 0.35 * clover[..., None]


def tree_shade(Hpx, Wpx, T):
    """V3.4: soft shade pools under the tree groups (props table TauCloverMeadowsProps.cs, written before the ground), a little down-right
    along the sun, 12-15 % (ChatGPT: ground tint 8-15 % under clusters); several trees together merge into one darker pool."""
    import re
    src = open(os.path.join(ROOT, "Assets", "Scripts", "Maps", "TauCloverMeadowsProps.cs"), encoding="utf-8").read()
    m = np.zeros((Hpx // 8 + 1, Wpx // 8 + 1), np.float32)
    k = T / 8.0
    for name, tx, ty in re.findall(r'P\("(\w+)", (\d+), (\d+)\)', src):
        if not re.search(r"Tree|Oak", name): continue
        cx, cy = (int(tx) + 0.5 + 0.35) * k, (int(ty) + 0.6) * k
        cv2.ellipse(m, (int(cx), int(cy)), (int(1.7 * k), int(1.05 * k)), 0, 0, 360, 1.0, -1)
    m = cv2.GaussianBlur(m, (0, 0), 0.6 * k)
    m = cv2.resize(m, (Wpx, Hpx), interpolation=cv2.INTER_LINEAR)
    return np.clip(m, 0, 1) * 0.065   # FakeSun crowns (0.27 on Clover) add their own cast: keep the pool light so the woods do not go muddy


def road_mask(Wpx, Hpx, T, edge_noise):
    """V3.5: the visible dirt path drawn straight from the layout polylines (tau_clover_v3_layout.ROADS), ~0.5 tile narrower than the road
    tiles, with a little organic wobble, so diagonal roads have smooth edges instead of the 1-tile stair steps of the rows."""
    import sys
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    import tau_clover_v3_layout as CL
    m = np.zeros((Hpx, Wpx), np.uint8)
    for pts, w in CL.ROADS.values():
        p = np.array([[(x + 0.5) * T, (y + 0.5) * T] for x, y in pts], np.int32)
        cv2.polylines(m, [p], False, 255, thickness=max(4, int((w - 0.55) * T)), lineType=cv2.LINE_AA)
        for x, y in pts:                                                 # round joints
            cv2.circle(m, (int((x + 0.5) * T), int((y + 0.5) * T)), int((w - 0.55) * T / 2), 255, -1, cv2.LINE_AA)
    wt = np.array([[1.0 if CL.water(x, y) else 0.0 for x in range(CL.W)] for y in range(CL.H)], np.float32)
    dry = 1 - cv2.dilate(cv2.resize(wt, (Wpx, Hpx), interpolation=cv2.INTER_NEAREST), np.ones((9, 9), np.uint8))   # no dirt painted on the water under B1
    soft = cv2.GaussianBlur(m.astype(np.float32) / 255.0, (0, 0), 0.25 * T) + edge_noise * 0.55
    return (soft > 0.5).astype(np.float32) * dry
