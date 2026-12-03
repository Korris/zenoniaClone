"""Head layer of the v6 Warrior layered test skin (01/12/2026; Tools/build-warrior-v6-layered-skin.py): headless bodies + swappable grey
heads (dyed by HeroRecolor through the hair mask), docs/sprite-rules.md "HÃ¬nh máº«u nhÃ¢n váº­t" + item 10 of the ChatGPT art rules.

Every picture is a ChatGPT EDIT of a picture the body cells were cut from (warrior_v6_layered_cells), drawn whole, nothing subtracted:
  headless/src/wv6hl-<idle|atk>-<group>-1.png   the same figures with the head removed, neck kept       -> BODY cells
  hair/src/wv6hair-head<n>-<group>-1.png        only the heads (+ short neck) of the idle, hair in grey  -> HEAD of style n
An edit keeps the canvas, so it goes to the cell through the mapping of the picture it edits (cells.PLACE), then a small search:
bodies by the alpha IoU of the body below the chin, style-0 heads by the head region of the approved idle, other styles by the FACE of the
style-0 head (skin IoU; back views: head alpha), one scale per mirror pair (down-right / down-left, right / left, up-right / up-left).
Head anchor of a frame = idle anchor + (neck top of that body - neck top of the idle body of the same dir): the head follows the neck.
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import warrior_v6_layered_cells as C

SRC = C.SRC
STYLES = [("Spiky", "head0"), ("Swept", "head1")]
PAIRS = {1: 7, 7: 1, 2: 6, 6: 2, 3: 5, 5: 3}
BACK = (3, 4, 5)
ANCHOR = (203.0, 111.0)  # head cell pivot = idle head anchor (the head cell is in the idle body's frame)
HEADLESS = {"bare/src/wv6atk-idle-bare-%s-1.png" % g: "headless/src/wv6hl-idle-%s-1.png" % g for g in C.GROUPS}
HEADLESS.update({"attack/src/" + n: "headless/src/wv6hl-atk-%s.png" % t for n, t in
                 [("wv6atk-down-1.png", "down-1"), ("wv6atk-right3-1.png", "right3-1"), ("wv6atk-upright-1.png", "upright-1"),
                  ("wv6atk-left4-1.png", "left4-1"),
                  # back views: -2 = ChatGPT fix of -1, frames 3-4 swing the RIGHT (screen-right) arm (01/12)
                  ("wv6atk-upleft-up-2.png", "upleft-up-2")]})


def key_full(path):
    """Whole picture keyed (alpha 0 on the flat key), like cells.key_figures."""
    im = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    corners = np.concatenate([im[:10, :10].reshape(-1, 3), im[:10, -10:].reshape(-1, 3), im[-10:, :10].reshape(-1, 3), im[-10:, -10:].reshape(-1, 3)])
    key = np.median(corners, 0)
    a = np.clip((np.sqrt(((im - key) ** 2).sum(-1)) - 70.0) / 70.0, 0.0, 1.0)
    rgb = im.copy()
    edge = a < 0.999
    cap = rgb[..., 1] + 40
    rgb[..., 0] = np.where(edge, np.minimum(rgb[..., 0], np.maximum(cap, rgb[..., 0] * a)), rgb[..., 0])
    rgb[..., 2] = np.where(edge, np.minimum(rgb[..., 2], cap), rgb[..., 2])
    return np.dstack([rgb, a * 255.0]).clip(0, 255).astype(np.uint8)


_cache = {}


def warp(path, k, ox, oy, dx=0, dy=0):
    """The keyed picture mapped to a cell: px * k + (ox + dx, oy + dy)."""
    ck = (path, round(k, 5))
    if ck not in _cache:
        _cache.clear()
        _cache[ck] = C.resize(key_full(path), k)
    r = _cache[ck]
    x0, y0 = int(round(ox + dx)), int(round(oy + dy))
    cell = np.zeros((C.CELL_H, C.CELL_W, 4), np.uint8)
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(C.CELL_H, y0 + r.shape[0]), min(C.CELL_W, x0 + r.shape[1])
    if ys1 > ys0 and xs1 > xs0:
        cell[ys0:ys1, xs0:xs1] = r[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return cell


def isolate(cell, ref_mask):
    """Only the parts of cell that touch ref_mask (dilated): neighbour figures of the picture drop out."""
    a = cell[..., 3] > 60
    lab, n = ndimage.label(ndimage.binary_dilation(a, iterations=3))
    near = ndimage.binary_dilation(ref_mask, iterations=12)
    ids = np.unique(lab[near & a])
    keep = np.isin(lab, ids[ids > 0]) & (cell[..., 3] > 0)
    out = cell.copy()
    out[~keep] = 0
    return out


def iou(a, b):
    u = (a | b).sum()
    return (a & b).sum() / float(u) if u else 0.0


def search(make, ref, region, rng=12, step=2):
    """(dx, dy) in +-rng maximising the alpha IoU of make(dx, dy) with ref inside region (coarse then 1 px)."""
    best = (-1, 0, 0)
    for dy in range(-rng, rng + 1, step):
        for dx in range(-rng, rng + 1, step):
            v = iou((make(dx, dy)[..., 3] > 128) & region, ref & region)
            if v > best[0]:
                best = (v, dx, dy)
    v0, bx, by = best
    for dy in range(by - step + 1, by + step):
        for dx in range(bx - step + 1, bx + step):
            v = iou((make(dx, dy)[..., 3] > 128) & region, ref & region)
            if v > best[0]:
                best = (v, dx, dy)
    return best


def chin_row(cell):
    a = cell[..., 3] > 128
    ys = np.nonzero(a.any(1))[0]
    top, h = ys.min(), ys.max() - ys.min()
    sk = C.skin(cell)
    sk[:top] = False
    sk[top + int(0.6 * h):] = False
    lab, n = ndimage.label(sk)
    if n:
        sizes = ndimage.sum(sk, lab, range(1, n + 1))
        i = int(np.argmax(sizes)) + 1
        if sizes[i - 1] > 300:
            return int(np.nonzero((lab == i).any(1))[0].max())
    return top + int(0.46 * h)


BODY_SCALE = {}  # attack key -> scale used (build-warrior-v6-layered-skin evens it per dir)


def body_cell(key, orig, scale=None):
    """Headless body cell of a frame: the headless edit through the frame's mapping, aligned on the body below the chin."""
    path, k, ox, oy = C.PLACE[key]
    rel = os.path.relpath(path, SRC).replace("\\", "/")
    hp = os.path.join(SRC, HEADLESS[rel])
    ref = orig[..., 3] > 128
    region = np.zeros(ref.shape, bool)
    region[chin_row(orig) + 12:] = True
    make = lambda dx, dy: isolate(warp(hp, k, ox, oy, dx, dy), ref)
    v, dx, dy = search(make, ref, region)
    if key[0] == "idle":
        return make(dx, dy), v
    # attack (01/12, user: the attack stood in mid-air): ChatGPT moved / rescaled the figures of the attack headless edits, so the canvas
    # mapping put the feet 36-92 px above feetY. Take the headless figure nearest the original figure's place in the picture, scale it so
    # its height (neck stub top ~ chin -> sole) = the original frame's chin -> sole, feet on FEET, then only an x search.
    cell, v, sc = _attack_body(hp, path, k, ox, oy, orig, region, scale)
    BODY_SCALE[key] = sc
    return cell, v


def _attack_body(hp, path, k, ox, oy, orig, region, scale=None):
    ref = orig[..., 3] > 128
    ys, xs = np.nonzero(ref)
    # original figure centre back in picture px
    cxp, cyp = ((xs.min() + xs.max()) / 2.0 - ox) / k, ((ys.min() + ys.max()) / 2.0 - oy) / k
    figs = C.key_figures(hp)
    f = min(figs, key=lambda t: (t[1] - cxp) ** 2 + (t[2] - cyp) ** 2)[0]
    s = scale if scale else (C.FEET - chin_row(orig)) / float(f.shape[0])
    r = C.resize(f, s)
    y0 = C.FEET - r.shape[0] + 1
    best = None
    for x0 in range(-r.shape[1], C.CELL_W, 2):
        cell = np.zeros_like(orig)
        xs0, xs1 = max(0, x0), min(C.CELL_W, x0 + r.shape[1])
        if xs1 <= xs0:
            continue
        cell[max(0, y0):y0 + r.shape[0], xs0:xs1] = r[max(0, -y0):, xs0 - x0:xs1 - x0]
        v = iou((cell[..., 3] > 128) & region, ref & region)
        if best is None or v > best[0]:
            best = (v, cell)
    return best[1], best[0], s


def neck_top(cell, expect_x=None):
    """(x, y) of the top of the drawn neck of a headless body: the skin blob in the upper body nearest expect_x whose top is highest."""
    a = cell[..., 3] > 128
    ys = np.nonzero(a.any(1))[0]
    top, h = ys.min(), ys.max() - ys.min()
    sk = C.skin(cell)
    sk[top + int(0.45 * h):] = False
    lab, n = ndimage.label(sk)
    cx = expect_x if expect_x is not None else np.nonzero(a[top + int(0.3 * h):top + int(0.6 * h)].any(0))[0].mean()
    best = None
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        m = lab[sl] == i
        if m.sum() < 25:
            continue
        yy, xx = np.nonzero(m)
        y0 = sl[0].start
        bx = sl[1].start + xx[yy <= yy.min() + 4].mean()
        score = abs(bx - cx) + 0.3 * (y0 - top)
        if best is None or score < best[0]:
            best = (score, bx, float(y0))
    return (best[1], best[2]) if best else (cx, float(top))


def _group(d):
    return [g for g, ids in C.GROUPS.items() if d in ids][0]


def _scaled(k, ox, oy, s, cx, cy):
    """Mapping scaled by s about the cell point (cx, cy)."""
    return k * s, cx - (cx - ox) * s, cy - (cy - oy) * s


def heads(idle_orig):
    """{style index: {Dir8: head cell}}, {style: {Dir8: (iou, scale)}}. idle_orig = the idle cells WITH their painted head."""
    out, info = {}, {}
    fit0 = {}
    for d in range(8):
        path, k, ox, oy = C.PLACE[("idle", d, 0)]
        ref = idle_orig[d][..., 3] > 128
        cut = chin_row(idle_orig[d])
        region = np.zeros(ref.shape, bool)
        region[:cut + 2] = True
        hp = os.path.join(SRC, "hair/src/wv6hair-head0-%s-1.png" % _group(d))
        cx, cy = np.nonzero(ref[:cut].any(0))[0].mean(), cut - 60.0
        best = None
        for sc in (0.96, 0.98, 1.0, 1.02, 1.04):
            k2, ox2, oy2 = _scaled(k, ox, oy, sc, cx, cy)
            make = lambda dx, dy: isolate(warp(hp, k2, ox2, oy2, dx, dy), ref & region)
            v, dx, dy = search(make, ref, region)
            if best is None or v > best[0]:
                best = (v, sc)
        fit0[d] = (best[1], cx, cy, region, ref, hp)
    # one scale per mirror pair, then the position again at that scale
    out[0], info[0], maps = {}, {}, {}
    for d in range(8):
        sc, cx, cy, region, ref, hp = fit0[d]
        if d in PAIRS:
            sc = (sc + fit0[PAIRS[d]][0]) / 2.0
        path, k, ox, oy = C.PLACE[("idle", d, 0)]
        k2, ox2, oy2 = _scaled(k, ox, oy, sc, cx, cy)
        make = lambda dx, dy: isolate(warp(hp, k2, ox2, oy2, dx, dy), ref & region)
        v, dx, dy = search(make, ref, region)
        out[0][d] = make(dx, dy)
        info[0][d] = (round(v, 3), round(sc, 3))
        maps[d] = (k2, ox2 + dx, oy2 + dy)
    # other styles: edits of the style-0 head pictures (same canvas, same scale), placed on the style-0 head's FACE
    for si, (name, tag) in enumerate(STYLES[1:], 1):
        out[si], info[si] = {}, {}
        for d in range(8):
            h0 = out[0][d]
            ra = h0[..., 3] > 128
            rm = C.skin(h0) if d not in BACK else ra
            region = ndimage.binary_dilation(ra, iterations=25)
            hp = os.path.join(SRC, "hair/src/wv6hair-%s-%s-1.png" % (tag, _group(d)))
            k2, ox2, oy2 = maps[d]
            make = lambda dx, dy: isolate(warp(hp, k2, ox2, oy2, dx, dy), ra)
            if d in BACK:
                v, dx, dy = search(make, rm, region, rng=30, step=3)
            else:
                v, dx, dy = search(lambda x, y: _skin_cell(make(x, y)), rm, region, rng=30, step=3)
            out[si][d] = make(dx, dy)
            info[si][d] = (round(v, 3), (dx, dy))
    return out, info


def _skin_cell(cell):
    """Cell whose alpha is only its skin (face registration)."""
    o = cell.copy()
    o[..., 3] = np.where(C.skin(cell), 255, 0).astype(np.uint8)
    return o


def hair_mask(head):
    """R = hair weight of a grey head-only cell (female_baked_split.hair_weight, head_only)."""
    import female_baked_split as fsp
    a = head[..., 3] > 128
    ys = np.nonzero(a.any(1))[0]
    w = fsp.hair_weight(head, int(ys.max()) - 4, C.FEET, head_only=True)
    m = np.zeros(head.shape, np.uint8)
    m[..., 0] = (np.clip(w, 0, 1) * 255 + 0.5).astype(np.uint8)
    m[..., 3] = 255
    return m
