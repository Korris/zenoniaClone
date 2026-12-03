"""Archer V6.2 layered idle skin + the Archer hairstyle "Messy" (head-3) of the shared male head set male-v62 (01/12/2026).

Follows docs/reference/character-trickster-style/v62-male-head-spec.md and reuses Tools/build-male-v62-skins.py (Warrior/Mechanic
agent's tool; NOT edited here) for the cell mapping, neck point, collar, bow fit and fist layer.

Art: Assets/ArtLibrary/classes/archer/trickster-v6/
  {down,right3,left4}.png                       approved whole idle (bow in the LEFT hand, quiver on the back)
  headless/src/v62-arch-hl-<group>-1.png        body: head + bow removed, neck stub kept, quiver KEPT on the body
  head/src/v62-arch-head-<group>-1.png          head only, hair + brows neutral grey (green iris kept)
Bow = trickster-baked bow art, scale + per-dir pose fitted on the whole idle (left hand in every dir; art mirrored per dir, never
the hand). Behind the body unless the whole idle shows it over the body; then a fist layer (body px around the grip) covers the grip.
Head / hair (order 7-9) draw above the bow. Heads = the Archer's own copies of the 4 shared male heads with the neck stub trimmed out
(Tools/archer_v62_neck_trim.py, 01/12: the neck always sits inside the scarf); collar layer empty.

usage: python Tools/build-archer-v62-skin.py measure OUT_DIR       rule 11 machine check: body / head edit vs approved whole idle,
                                                                   per band (shoulder, waist, legs, sole) and head (hair top, chin)
       python Tools/build-archer-v62-skin.py check OUT.png         offline composite: whole idle / layered x 8 dirs + 4 hairstyles
       python Tools/build-archer-v62-skin.py install ROOT          write head-3 (+ mask) and the Archer skin into ROOT/Assets/Resources
                                                                   (needs male-v62 head-0..2 already there, or writes them too)
"""
import importlib.util
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
_sp = importlib.util.spec_from_file_location("male_v62", os.path.join(HERE, "build-male-v62-skins.py"))
M = importlib.util.module_from_spec(_sp)
_sp.loader.exec_module(M)

CLS, STYLE = "archer", 3
CW, CH, CHIN, SOLE, NX = M.CW, M.CH, M.CHIN, M.SOLE, M.NX
DIR_NAMES = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]


def _shift_mask(a, dx, dy):
    out = np.zeros_like(a)
    H, W = a.shape
    ys0, ys1, xs0, xs1 = max(0, dy), min(H, H + dy), max(0, dx), min(W, W + dx)
    out[ys0:ys1, xs0:xs1] = a[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx]
    return out


def body_refit(path, place, body0, whole, region, rng=30):
    """ChatGPT drew the body edit at another scale than the approved figure (sole 11-17 px off): search scale 0.86-1.20 about the
    sole centre of the frame-placed body + shift, alpha IoU with the whole idle without its bow (bow = whole px the body edit lacks
    far from the body) inside region (below the chin)."""
    _, k, ox, oy = place
    a0 = body0[..., 3] > 128
    ys, xs = np.nonzero(a0)
    ax, ay = (xs.min() + xs.max()) / 2.0, float(ys.max())
    ref = whole[..., 3] > 128
    ref_body = ref & ndimage_dilate(a0, 24)  # drops the bow (and string) lying outside the body silhouette
    best = None
    for m in np.arange(0.86, 1.205, 0.02):
        k2 = k * m
        ox2, oy2 = ax - (ax - ox) / k * k2, ay - (ay - oy) / k * k2
        cell = M.HL.warp(path, k2, ox2, oy2)
        cell = M.HL.isolate(cell, a0)
        a = cell[..., 3] > 128
        for dy in range(-rng, rng + 1, 2):
            for dx in range(-rng, rng + 1, 2):
                s = _shift_mask(a, dx, dy) & region
                r = ref_body & region
                u = (s | r).sum()
                v = (s & r).sum() / float(u) if u else 0
                if best is None or v > best[0]:
                    best = (v, m, dx, dy, cell)
    v, m, dx, dy, cell = best
    out = M.shift(cell, dx, dy)
    print("  body refit scale x%.2f shift (%d, %d) IoU %.3f" % (m, dx, dy, v))
    return out, v


def ndimage_dilate(a, n):
    from scipy import ndimage
    return ndimage.binary_dilation(a, iterations=n)


BOW = ("offhand", "Sprites/classes/archer/weapons/trickster-baked/bow", 47.0, 152.5)  # art upright, grip = middle of the riser


# left fist holding the bow per dir, read on the 25 px grid of the whole idle cells (x, y, radius searched); the colour fit snaps
# inside it. d2: the bow is behind the body (far hand), only the upper tip and the lower tip show, axis tilted ~37 deg.
NEAR = {0: (272, 350, 25), 1: (278, 345, 25), 2: (230, 340, 40), 3: (128, 345, 25), 4: (150, 360, 25), 5: (144, 350, 25),
        6: (153, 350, 25), 7: (307, 345, 25)}
ANGLE = {2: (15, 50)}
# one bow size (grip rule 3): the colour search kept choosing its floor (0.8 = 244 px), longer than the approved bow (~220 px tall at
# d0, measured on the 25 px grid of the whole cells) => bow length 220 / 305 px of art
BOW_SCALE = 0.72
BEHIND = {2: True, 6: False}  # forced (the colour vote cannot see a bow that is hidden behind the body)


def bow_fits(c):
    """(scale, art, grip, {d: (x, y, angle, flip, err)}): the bow fitted on the approved whole idle, where it is in the LEFT hand in
    every dir (so the grip follows that hand; the art may be mirrored per dir so the string faces the body, the hand never swaps).
    One scale for all dirs (best total error over dirs 0 / 2 / 6), angle within +-25 deg of upright (a free +-180 search turned the
    bow upside down at d2 / d3)."""
    import female_baked_write as FW
    part, sheet, gx, gy = BOW
    art0 = np.array(Image.open(os.path.join(M.ROOT, "Assets/Resources", sheet + ".png")).convert("RGBA"))
    whole = c["cls"][CLS]["whole"]

    def fit(art, sg, d):
        lo, hi = ANGLE.get(d, (-25, 25))
        near = NEAR[d]
        r1 = FW.weapon_fit(art, gx * sg, gy * sg, whole[d], lo, hi, near=near)
        r2 = FW.weapon_fit(art[:, ::-1].copy(), art.shape[1] - gx * sg, gy * sg, whole[d], lo, hi, near=near)
        return (r2[0], r2[1], r2[2], True, r2[3]) if r2[3] < r1[3] else (r1[0], r1[1], r1[2], False, r1[3])
    best = None
    for sg in np.arange(0.5, 1.21, 0.05):  # 0.8 (old floor) was still too long: the bow reached the shoes at d6
        art = M.C.resize(art0, sg)
        e = sum(fit(art, sg, d)[4] for d in (0, 2, 6))
        if best is None or e < best[0]:
            best = (e, sg)
    sg = BOW_SCALE or best[1]
    art = M.C.resize(art0, sg)
    fits = {d: fit(art, sg, d) for d in range(8)}
    print("bow scale %.2f" % sg, {d: tuple(round(float(v), 1) if not isinstance(v, bool) else v for v in f) for d, f in fits.items()})
    return sg, art, (gx * sg, gy * sg), fits


# d0: the whole-figure mapping (chin -> sole = 240 with C.chin) put the true chin at row 248 and the eye spacing at 57 px (V6.2 50 +-6)
# per Tools/measure-sprite-proportions.py: C.chin read the chin ~9 px low on this drawing => the down figure was 4 % too big.
CELL_SCALE = {0: 240.0 / 249.0}


def scale_about(cell, f, ax, ay):
    """cell scaled by f about (ax, ay) (the sole centre), same cell size."""
    im = Image.fromarray(cell)
    w, h = int(round(im.width * f)), int(round(im.height * f))
    r = im.resize((w, h), Image.LANCZOS)
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    out.paste(r, (int(round(ax - ax * f)), int(round(ay - ay * f))), r)
    return np.array(out)


def body_warp(body, whole, d, tol=3):
    """Rule 11 step 4 (vertical warp instead of a redraw): measure the torso / legs bands of the body edit against the approved whole
    idle by colour content (content_dy) and stretch the body vertically (piecewise linear, sole fixed) so both bands land on the
    whole idle's rows. Used where ChatGPT's left4 body edit has legs 6-8 px shorter (redraw 2 in chat "Sửa lớp thân game" was worse:
    ChatGPT itself reported its soles 47 px high, figures re-posed)."""
    keep = np.ones(body.shape[:2], bool)
    tb = content_dy(whole, body, keep, CHIN + 15, CHIN + 95)
    lb = content_dy(whole, body, keep, CHIN + 110, SOLE - 30)
    t = tb[1] if tb else 0
    l = lb[1] if lb else 0
    sb = int(np.nonzero((body[..., 3] > 128).any(1))[0].max())
    sw = int(np.nonzero((whole[..., 3] > 128).any(1))[0].max())
    s = sb - sw  # sole: whole idle sole row is the target (feetY)
    if abs(t) <= tol and abs(l) <= tol and abs(s) <= 1:
        return body
    ys = np.arange(CH, dtype=np.float32)
    off = np.interp(ys, [0, CHIN + 55, (CHIN + 110 + SOLE - 30) / 2.0, SOLE, CH - 1], [t, t, l, s, s])
    src = np.clip(ys + off, 0, CH - 1)
    y0 = np.floor(src).astype(int)
    y1 = np.minimum(y0 + 1, CH - 1)
    w = (src - y0)[:, None, None]
    pm = body.astype(np.float32)
    pm[..., :3] *= pm[..., 3:4] / 255.0  # premultiplied so edges do not halo
    out = pm[y0] * (1 - w) + pm[y1] * w
    a = np.clip(out[..., 3:4], 1e-3, 255)
    out[..., :3] = np.where(out[..., 3:4] > 0, out[..., :3] * 255.0 / a, 0)
    print("  d%d body warp: torso %+d, legs %+d, sole %+d px (body vs whole) -> stretched" % (d, t, l, s))
    return np.clip(out + 0.5, 0, 255).astype(np.uint8)


import archer_v62_neck_trim as NT  # noqa: E402

# 01/12 (user: the neck must ALWAYS sit inside the scarf, every dir x every male hairstyle): the Archer uses its OWN copies of the 4
# shared male heads with the neck stub trimmed out (Tools/archer_v62_neck_trim.py) and an EMPTY collar layer. A collar built from the
# union of the 4 styles' stubs (the Warrior fix) cut other styles' chins / hair tips flat and left outline seams on this scarf.
ARCHER_HEADS = "Sprites/classes/archer/body/trickster-baked/heads/"


def collar_cell(body, stubs, neck):
    """Archer collar = empty (the trimmed heads end at the jaw / hair; the body's scarf under the head is the collar)."""
    return np.zeros_like(body)


M.collar_cell = collar_cell  # this process only: M.compose_cls (check images) draws what install writes

_TRIM = {}


def archer_styles(styles):
    """The 4 shared male styles with the neck stub trimmed out of every dir (cached per styles object)."""
    if id(styles) not in _TRIM:
        _TRIM[id(styles)] = NT.trimmed_styles(styles, M.C.skin)
    return _TRIM[id(styles)]


def archer_cells():
    """{whole, bodies, heads, info}: approved whole idle cells + the body / head edits mapped like the whole figure they edit
    (same method as build-male-v62-skins.build: body IoU searched below the chin, head IoU above it)."""
    whole, place = M.whole_cells(CLS)
    bodies, heads, info = {}, {}, {}
    for g, ids in M.GROUPS.items():
        for d in ids:
            ref = whole[d][..., 3] > 128
            below = np.zeros(ref.shape, bool)
            below[CHIN + 12:] = True
            above = np.zeros(ref.shape, bool)
            above[:CHIN + 2] = True
            bpath = M._src(CLS, "headless/src/v62-arch-hl-%s-1.png" % g)
            bodies[d], vb = M.edit_cell(bpath, place[d], ref, below)
            if vb < 0.85:  # rule 11 step 5: frame placement first, a scale search only when the frame fit is poor
                bodies[d], vb = body_refit(bpath, place[d], bodies[d], whole[d], below)
            heads[d], vh = M.edit_cell(M._src(CLS, "head/src/v62-arch-head-%s-1.png" % g), place[d], ref & above, above)
            bodies[d] = body_warp(bodies[d], whole[d], d)
            info[d] = (round(vb, 3), round(vh, 3))
    for d, f in CELL_SCALE.items():
        whole[d], bodies[d], heads[d] = (scale_about(x, f, NX, SOLE) for x in (whole[d], bodies[d], heads[d]))
    print("archer fits (body IoU below chin, head IoU above chin):", info)
    return {"whole": whole, "bodies": bodies, "heads": heads, "info": info}


def prepare():
    """prepare_full() cached in TEMP (keyed by the mtimes of the archer art, this tool and the male tool; WB / wc are not kept:
    the Archer composite never needs the Warrior body, only the Warrior heads already in styles)."""
    import pickle
    import tempfile
    srcs = sorted(os.path.join(dp, f) for dp, _, fs in os.walk(M._src(CLS)) for f in fs) + [__file__, _sp.origin]
    stamp = [(p, os.path.getmtime(p)) for p in srcs]
    cache = os.path.join(tempfile.gettempdir(), "archer-v62-cache.pkl")
    if os.path.exists(cache):
        with open(cache, "rb") as fh:
            d = pickle.load(fh)
        if d["stamp"] == stamp:
            return d["c"], None, None, d["styles"], d["necks"], d["weap"]
    c, WB, wc, styles, necks, weap = prepare_full()
    with open(cache, "wb") as fh:
        pickle.dump({"stamp": stamp, "c": c, "styles": styles, "necks": necks, "weap": weap}, fh)
    return c, WB, wc, styles, necks, weap


def prepare_full():
    """Everything the Archer needs: male-v62 data + style 3 (Archer heads normalised to the neck point) + archer necks + bow fits."""
    c, WB, wc, styles, necks = M.assemble()
    c["cls"][CLS] = archer_cells()
    styles[STYLE], necks[CLS] = {}, {}
    raw = {d: M.neck_point(c["cls"][CLS]["heads"][d]) for d in range(8)}

    def bottom(h):
        a = h[..., 3] > 100
        ys = np.nonzero(a.any(1))[0]
        xs = np.nonzero(a[ys.max() - 5:ys.max() + 1].any(0))[0]
        return (xs.min() + xs.max()) / 2.0, float(ys.max())
    good = [d for d in range(8) if abs(raw[d][1] - CHIN) <= 12 and d in M.BACK]
    for d in range(8):
        h = c["cls"][CLS]["heads"][d]
        nx, ny = raw[d]
        if abs(ny - CHIN) > 12 and d in M.BACK and good:
            # back dir where neck_point latched onto the ear (d5: y 214): neck stub bottom centre, same stub length as the other back dirs
            stub = np.median([bottom(c["cls"][CLS]["heads"][g])[1] - raw[g][1] for g in good])
            bx, by = bottom(h)
            print("  d%d neck point %s implausible -> (%.1f, %.1f) from the stub bottom" % (d, (nx, ny), bx, by - stub))
            nx, ny = bx, by - stub
        necks[CLS][d] = (nx, ny)
        hs = M.shift(h, NX - nx, CHIN - ny)
        styles[STYLE][d] = (hs, M.hair_mask(hs))
    weap = bow_fits(c)
    s, art, grip, fits = weap
    beh = {}
    for d in range(8):
        x, y, ang, flip, _ = fits[d]
        tmp = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
        wl = M.place_art(tmp, art, grip, x, y, ang, flip)
        beh[d] = BEHIND[d] if d in BEHIND else M.behind_of(c["cls"][CLS]["bodies"][d], c["cls"][CLS]["whole"][d], wl)
    c["cls"][CLS]["behind"] = beh
    return c, WB, wc, styles, necks, weap


# ---------------------------------------------------------------- rule 11 machine measurement
def _edges(a, y0, y1):
    """Per row left / right opaque extent (nan where empty) for rows y0..y1."""
    out = np.full((y1 - y0, 2), np.nan)
    for i, y in enumerate(range(y0, y1)):
        xs = np.nonzero(a[y])[0]
        if len(xs):
            out[i] = (xs.min(), xs.max())
    return out


def band_dy(ref, img, y0, y1, rng=14):
    """Vertical shift (px) of img vs ref that best aligns their row-edge profiles inside rows y0..y1 (negative = img is higher)."""
    best = None
    for dy in range(-rng, rng + 1):
        e1 = _edges(ref, y0, y1)
        e2 = _edges(img, y0 + dy, y1 + dy)
        ok = ~np.isnan(e1).any(1) & ~np.isnan(e2).any(1)
        if ok.sum() < (y1 - y0) * 0.5:
            continue
        err = np.abs(e1[ok] - e2[ok]).mean()
        if best is None or err < best[0]:
            best = (err, dy)
    return None if best is None else best[1]


def content_dy(whole, body, keep, y0, y1, rng=20):
    """(dx, dy) moving the BODY so its colours best match the whole idle in rows y0..y1 (both opaque, outside the bow): a content
    landmark check (belt, scarf, cuffs, shorts hem) that edge profiles miss when the cape / quiver outline differs."""
    best = None
    w = whole[..., :3].astype(np.float32)
    b = body[..., :3].astype(np.float32)
    wa = (whole[..., 3] > 200) & keep
    ba = body[..., 3] > 200
    for dy in range(-rng, rng + 1):
        for dx in range(-8, 9, 2):
            bs = M.shift(body, dx, dy)
            m = wa & (bs[..., 3] > 200)
            m[:y0] = False
            m[y1:] = False
            if m.sum() < 400:
                continue
            e = np.abs(w[m] - bs[..., :3][m].astype(np.float32)).mean()
            if best is None or e < best[0]:
                best = (e, dx, dy)
    return None if best is None else (-best[1], -best[2])


def body_only(whole, body, bow_layer):
    """Opaque mask of the whole idle without the bow (so body bands compare like with like) and of the headless body."""
    wa = (whole[..., 3] > 128) & ~(bow_layer[..., 3] > 64)
    ba = (body[..., 3] > 128) & ~(bow_layer[..., 3] > 64)
    return wa, ba


def measure(out_dir, P=None):
    os.makedirs(out_dir, exist_ok=True)
    c, WB, wc, styles, necks, weap = P or prepare()
    s, art, grip, fits = weap
    rows = []
    bands = {"shoulder": (CHIN + 14, CHIN + 40), "waist": (CHIN + 55, CHIN + 95), "legs": (CHIN + 110, CHIN + 200)}
    for d in range(8):
        whole, body, head = (c["cls"][CLS][k][d] for k in ("whole", "bodies", "heads"))
        tmp = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
        bow = M.place_art(tmp, art, grip, *fits[d][:4])
        wa, ba = body_only(whole, body, bow)
        r = {"dir": d, "name": DIR_NAMES[d]}
        for n, (y0, y1) in bands.items():
            r[n] = band_dy(wa, ba, y0, y1)
        r["sole"] = int(np.nonzero(ba.any(1))[0].max()) - int(np.nonzero(wa.any(1))[0].max())
        keep = ~(bow[..., 3] > 32)
        for n, (y0, y1) in (("torso rgb", (CHIN + 15, CHIN + 95)), ("legs rgb", (CHIN + 110, SOLE - 30))):
            cd = content_dy(whole, body, keep, y0, y1)
            r[n] = None if cd is None else cd[1]
            r[n + " dx"] = None if cd is None else cd[0]
        ha = head[..., 3] > 128
        wtop = int(np.nonzero(wa.any(1))[0].min())
        r["hair top"] = int(np.nonzero(ha.any(1))[0].min()) - wtop
        # head silhouette above the chin vs the whole idle above the chin (bow removed): x / y offset by edge profile
        r["head dy"] = band_dy(wa, ha, wtop + 4, CHIN - 10)
        r["neck"] = tuple(round(v, 1) for v in necks[CLS][d])
        r["bow"] = (round(fits[d][0]), round(fits[d][1]), round(fits[d][2]), "flip" if fits[d][3] else "-",
                    "behind" if c["cls"][CLS]["behind"][d] else "FRONT")
        bad = [k for k in ("torso rgb", "legs rgb", "sole", "hair top", "head dy") if r[k] is not None and abs(r[k]) > 4]
        r["verdict"] = "REDRAW " + ",".join(bad) if bad else "ok"
        rows.append(r)
        print(r)
    # visual sheet: whole | body | head over whole outline, with V6.2 rows numbered, 2x
    tiles = []
    for d in range(8):
        whole, body, head = (c["cls"][CLS][k][d] for k in ("whole", "bodies", "heads"))
        trio = Image.new("RGBA", (CW * 3, CH), (214, 196, 160, 255))
        trio.alpha_composite(Image.fromarray(whole), (0, 0))
        trio.alpha_composite(Image.fromarray(body), (CW, 0))
        ghost = whole.copy()
        ghost[..., 3] = (ghost[..., 3] * 0.35).astype(np.uint8)
        trio.alpha_composite(Image.fromarray(ghost), (CW * 2, 0))
        trio.alpha_composite(Image.fromarray(head), (CW * 2, 0))
        trio.alpha_composite(Image.fromarray(body), (CW * 2, 0))
        dr = ImageDraw.Draw(trio)
        for y in range(0, CH, 20):
            dr.line([(0, y), (CW * 3, y)], fill=(0, 0, 0, 40))
            dr.text((CW * 3 - 26, y), str(y), fill=(0, 0, 0, 255))
        for y, col in ((CHIN, (200, 0, 200)), (SOLE, (0, 0, 0)), (CHIN + 22, (0, 120, 255)), (CHIN + 72, (0, 160, 0))):
            dr.line([(0, y), (CW * 3, y)], fill=col + (255,))
        dr.text((4, 4), "d%d %s" % (d, DIR_NAMES[d]), fill=(0, 0, 0, 255))
        tiles.append(trio)
    sheet = Image.new("RGBA", (CW * 3 * 2, CH * 4), (255, 255, 255, 255))
    for i, t in enumerate(tiles):
        sheet.alpha_composite(t, ((i % 2) * CW * 3, (i // 2) * CH))
    sheet.save(os.path.join(out_dir, "archer-v62-measure.png"))
    with open(os.path.join(out_dir, "archer-v62-measure.json"), "w") as fh:
        json.dump(rows, fh, indent=1, default=str)
    return rows


# ---------------------------------------------------------------- composite
def compose(d, c, WB, wc, styles, necks, weap, style=STYLE, tones=None, trimmed=True):
    """One Archer cell as the game draws it (trimmed Archer heads, empty collar); trimmed=False = the shared heads as they are."""
    return M.compose_cls(CLS, d, c, WB, wc, archer_styles(styles) if trimmed else styles, necks, style, weap, tones)


def check(out_png, P=None):
    c, WB, wc, styles, necks, weap = P or prepare()
    ramp = M.ramp_of(styles[STYLE][0][0], styles[STYLE][0][1], _whole_at_neck(c, necks, 0))
    tones = [tuple(int(h[i:i + 2], 16) / 255.0 for i in (1, 3, 5)) for h in ramp.split(",")]
    Y0 = 60
    rows = [("approved whole idle", None, None), ("layered Messy (grey)", STYLE, None)]
    out = Image.new("RGBA", (CW * 8, (CH - Y0) * 2), (214, 196, 160, 255))
    dr = ImageDraw.Draw(out)
    for d in range(8):
        out.alpha_composite(Image.fromarray(c["cls"][CLS]["whole"][d]).crop((0, Y0, CW, CH)), (d * CW, 0))
        out.alpha_composite(compose(d, c, WB, wc, styles, necks, weap).crop((0, Y0, CW, CH)), (d * CW, CH - Y0))
        dr.text((d * CW + 4, 4), "d%d %s" % (d, DIR_NAMES[d]), fill=(0, 0, 0, 255))
    for r, (n, _, _) in enumerate(rows):
        dr.text((4, r * (CH - Y0) + 18), n, fill=(0, 0, 0, 255))
    out.save(out_png)
    hp = out_png.replace(".png", "-hair.png")
    names = M.STYLE_NAMES
    hout = Image.new("RGBA", (CW * 8, (CH - Y0) * 4), (214, 196, 160, 255))
    dr = ImageDraw.Draw(hout)
    for r, si in enumerate((STYLE, 0, 1, 2)):
        for d in range(8):
            hout.alpha_composite(compose(d, c, WB, wc, styles, necks, weap, si).crop((0, Y0, CW, CH)), (d * CW, r * (CH - Y0)))
        dr.text((4, r * (CH - Y0) + 4), names[si], fill=(0, 0, 0, 255))
    hout.save(hp)
    print("wrote", out_png, hp, "hairRamp", ramp)


def neck_sheet(out_png, P=None, trimmed=True):
    """Zoomed neck / scarf crops (neck point -75..+75 x, -70..+55 y, 2x) of every style x dir, as the game composes them."""
    c, WB, wc, styles, necks, weap = P or prepare()
    if not trimmed:
        styles = dict(styles)
        _TRIM[id(styles)] = styles  # compose() then draws the untrimmed shared heads
    rows = [STYLE, 0, 1, 2]
    cw, ch, z = 150, 125, 2
    out = Image.new("RGBA", (cw * z * 8, ch * z * 4 + 14 * 4), (214, 196, 160, 255))
    dr = ImageDraw.Draw(out)
    for r, si in enumerate(rows):
        for d in range(8):
            nx, ny = necks[CLS][d]
            cell = compose(d, c, WB, wc, styles, necks, weap, si)
            box = (int(nx) - 75, int(ny) - 70, int(nx) + 75, int(ny) + 55)
            bg = Image.new("RGBA", (cw, ch), (214, 196, 160, 255))
            bg.alpha_composite(cell.crop(box))
            out.paste(bg.resize((cw * z, ch * z), Image.NEAREST), (d * cw * z, r * (ch * z + 14) + 14))
            dr.text((d * cw * z + 4, r * (ch * z + 14)), "%s d%d %s" % (M.STYLE_NAMES[si], d, DIR_NAMES[d]), fill=(0, 0, 0, 255))
    out.save(out_png)
    print("wrote", out_png)


def _whole_at_neck(c, necks, d):
    """Whole idle cell shifted like the normalised head (so ramp_of reads the coloured hair under the grey hair)."""
    nx, ny = necks[CLS][d]
    return M.shift(c["cls"][CLS]["whole"][d], NX - nx, CHIN - ny)


# ---------------------------------------------------------------- install
def install(root):
    res = os.path.join(root, "Assets/Resources")
    c, WB, wc, styles, necks, weap = prepare()
    hd = os.path.join(res, M.HEADS)
    os.makedirs(hd, exist_ok=True)
    for si in sorted(styles):
        if si != STYLE and os.path.exists(os.path.join(hd, "head-%d.png" % si)):
            continue  # owned by the Warrior/Mechanic build; only fill what is missing
        strip = np.zeros((CH, CW * 8, 4), np.uint8)
        mstrip = np.zeros_like(strip)
        for d in range(8):
            strip[:, d * CW:(d + 1) * CW], mstrip[:, d * CW:(d + 1) * CW] = styles[si][d]
        Image.fromarray(strip).save(os.path.join(hd, "head-%d.png" % si))
        Image.fromarray(mstrip).save(os.path.join(hd, "head-%d-mask.png" % si))
        print("wrote", M.HEADS + "head-%d" % si)
    # the Archer's own neck-trimmed copies of the 4 heads (masks unchanged: the shared ones are used)
    ad = os.path.join(res, ARCHER_HEADS)
    os.makedirs(ad, exist_ok=True)
    ast = archer_styles(styles)
    for si in sorted(ast):
        strip = np.zeros((CH, CW * 8, 4), np.uint8)
        for d in range(8):
            strip[:, d * CW:(d + 1) * CW] = ast[si][d][0]
        Image.fromarray(strip).save(os.path.join(ad, "head-%d.png" % si))
    print("wrote", ARCHER_HEADS + "head-0..3 (neck stub trimmed)")
    order = [STYLE] + [s for s in range(4) if s != STYLE]
    hair = [{"style": i, "name": M.STYLE_NAMES[s], "sheet": ARCHER_HEADS + "head-%d" % s, "mask": M.HEADS + "head-%d-mask" % s,
             "cellW": CW, "cellH": CH, "ax": NX, "ay": float(CHIN), "refW": 1} for i, s in enumerate(order)]
    skin = "Data/classes/%s/test-skins/trickster-baked/" % CLS
    sheets = "Sprites/classes/%s/body/trickster-baked/" % CLS
    base = os.path.join(res, sheets)
    for sub in ("", "collar", "hand"):
        os.makedirs(os.path.join(base, sub), exist_ok=True)
    os.makedirs(os.path.join(res, skin), exist_ok=True)
    body = np.zeros((CH * 8, CW, 4), np.uint8)
    col, hand = np.zeros_like(body), np.zeros_like(body)
    s, art, grip, fits = weap
    part, sheet, _, _ = BOW
    for d in range(8):
        b = c["cls"][CLS]["bodies"][d]
        body[d * CH:(d + 1) * CH] = b
        col[d * CH:(d + 1) * CH] = M.collar_cell(b, M.stubs_of(styles, d), necks[CLS][d])
        if not c["cls"][CLS]["behind"][d]:
            hand[d * CH:(d + 1) * CH] = M.fist(b, fits[d][:2])
    Image.fromarray(body).save(os.path.join(base, "idle.png"))
    Image.fromarray(col).save(os.path.join(base, "collar/idle.png"))
    Image.fromarray(hand).save(os.path.join(base, "hand/idle.png"))
    wsheet = "Sprites/classes/%s/weapons/trickster-baked/%s-v62" % (CLS, os.path.basename(sheet))
    os.makedirs(os.path.dirname(os.path.join(res, wsheet)), exist_ok=True)
    Image.fromarray(art).save(os.path.join(res, wsheet + ".png"))
    Image.fromarray(art[:, ::-1].copy()).save(os.path.join(res, wsheet + "-flip.png"))
    weapons = [{"part": part, "sheet": wsheet, "gx": round(grip[0], 1), "gy": round(grip[1], 1), "overHand": False, "view": 0, "item": 0},
               {"part": part, "sheet": wsheet + "-flip", "gx": round(art.shape[1] - grip[0], 1), "gy": round(grip[1], 1),
                "overHand": False, "view": 1, "item": 0}]
    grips, heads = [], []
    for d in range(8):
        x, y, ang, flip, _ = fits[d]
        grips.append({"part": part, "anim": "idle", "dir": d, "f": 0, "x": round(float(x), 1), "y": round(float(y), 1),
                      "angle": int(round(ang)), "behind": bool(c["cls"][CLS]["behind"][d]), "flip": False, "view": 1 if flip else 0})
        nx, ny = necks[CLS][d]
        heads.append({"anim": "idle", "dir": d, "f": 0, "x": round(nx, 1), "y": round(ny, 1), "w": 1, "angle": 0})
    bj = {"note": "V6.2 archer layered idle (Tools/build-archer-v62-skin.py): headless weaponless body (quiver kept on the body) + "
                  "collar, shared male heads male-v62 on head[] (neck point), bow in the LEFT hand on grips.",
          "cellW": CW, "cellH": CH, "feetY": SOLE, "bodyPx": 396.73, "sheets": sheets, "anims": [{"name": "idle", "frames": 1}],
          "head": heads}
    ramp = M.ramp_of(styles[STYLE][0][0], styles[STYLE][0][1], _whole_at_neck(c, necks, 0))
    cj = {"note": "V6.2 archer layered idle skin (H = hairstyle of the shared male set, Messy first; Shift+H = colour).",
          "body": skin + "body", "fixedOutfit": True, "hair": hair, "headgear": [], "face": [], "hairRamp": ramp,
          "weapons": weapons, "grips": grips}
    with open(os.path.join(res, skin, "body.json"), "w", encoding="utf-8") as fh:
        json.dump(bj, fh, indent=1)
    with open(os.path.join(res, skin, "class.json"), "w", encoding="utf-8") as fh:
        json.dump(cj, fh, indent=1)
    print("installed archer under", res, "hairRamp", ramp)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "measure":
        measure(sys.argv[2])
    elif cmd == "both":  # measure OUT_DIR + check OUT_DIR/archer-v62-check.png in one run (prepare takes minutes)
        P = prepare()
        measure(sys.argv[2], P)
        check(os.path.join(sys.argv[2], "archer-v62-check.png"), P)
        neck_sheet(os.path.join(sys.argv[2], "archer-v62-neck.png"), P)
    elif cmd == "neck":  # neck / scarf zoom: 4 styles x 8 dirs, 2x, OUT.png
        neck_sheet(sys.argv[2])
    elif cmd == "check":
        check(sys.argv[2])
    elif cmd == "install":
        install(sys.argv[2])
    else:
        print(__doc__)
