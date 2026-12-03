"""Female V6.2 WALK / ATTACK (Wizard, Assassin, Cleric), 02/12/2026: the Warrior V6.2 method (Tools/warrior_v62_walk.py) on the female
layered skins (Tools/build-female-baked-skins.py + female_baked_write.py: headless weaponless body, shared female head + back hair on a
head anchor, collar overlay, staff / daggers on grips).

Art (ChatGPT, designed by itself: docs/reference/character-trickster-style/v62-female-{walk,attack}-design-chatgpt.txt):
  Assets/ArtLibrary/classes/<cls>/trickster-v6/<anim>/src/v62<anim>-whole-<g>-<n>.png   WHOLE frames (head + weapon + back hair) = truth
  Assets/ArtLibrary/classes/<cls>/trickster-v6/<anim>/src/v62<anim>-hl-<g>-<n>.png      the same frames HEADLESS + WEAPONLESS (edits)
  8 frames per row; groups (PICS): a = down + down-right, b = right, c = up-right, d = left + down-left, e = up, f = up-left (left dirs
  drawn, never mirrored; back views alone). A headless picture may hold two groups stacked (b+c, e+f: HL_PAIRS).

Per dir d, frame f:
- body: headless frame scaled once per dir (idle body clothes-top -> sole / the frames' 75th percentile; neck stub not counted), lowest px
  on feetY, one x shift per dir (the frames' mean chest centre on the idle chest centre: in-place, the sway kept);
- whole: registered on the body below the neck (warrior_v62_walk.register_whole);
- head anchor = idle anchor (body.json, incl. HEAD_OFFSET_V6) + the collar track of the body vs the idle body + FIX[cls][anim][d], FIX
  chosen BY EYE on the neck strips (never from a neck number, Sổ lỗi 02/12 Warrior); back hair rides on the head as in game;
- collar overlay: the body's px under the (moved) head's neck rows, never over hair (as female_baked_write.write);
- grips: the game weapon art fitted on the whole frame near the body's fists (female_baked_write.weapon_fit), staff butt never below the
  sole (butt_slide); front / behind read from the whole frame; a front weapon gets a hand layer (the holding fist's px over it).

usage (FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<copy>/Assets/Resources):
  python Tools/female_v62_motion.py measure <cls> <anim>                  per figure sizes vs the guide (rule 11)
  python Tools/female_v62_motion.py proof <cls> <anim> OUT.png            whole | layered 8 x 8 (+ neck strips OUT-neck.png)
  python Tools/female_v62_motion.py install <cls|all> <walk|attack|all>   write sheets + json into FEMALE_RES (after the female write)
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import baked_hair_dye as dye  # noqa: E402
import female_baked_figures as F  # noqa: E402
import female_baked_write as FW  # noqa: E402
import warrior_v6_layered_cells as C  # noqa: E402
import warrior_v62_walk as W  # noqa: E402

_PNG_CACHE = {}
_png_orig = FW._png


def _png_cached(rel):
    if rel not in _PNG_CACHE:
        _PNG_CACHE[rel] = _png_orig(rel)
    return _PNG_CACHE[rel]


FW._png = _png_cached  # heads / masks are read for every frame (compose, heads_union)
_HU = {}
_hu_orig = FW.heads_union


def _heads_union_cached(d, cw, ch):
    if d not in _HU:
        _HU[d] = _hu_orig(d, cw, ch)
    return _HU[d]


FW.heads_union = _heads_union_cached
CLASSES = ["wizard", "assassin", "cleric"]
FRAMES = 8
CW, CH, FEET = 406, 510, 498
CUT = F.male_frame()["cut"][0]
GROUPS = {"a": [0, 1], "b": [2], "c": [3], "d": [6, 7], "e": [4], "f": [5]}
HL_PAIRS = {"bc": ["b", "c"], "ef": ["e", "f"]}  # a headless picture may stack two one-row groups
# per (cls, anim): {group: (whole file, headless file)} overrides of the default names (redraws)
PICS = {}
# head anchor fix per (cls, anim) {d: (dx, dy)}, read BY EYE on the neck strips (proof OUT-neck.png)
FIX = {
    # d1 f3 / f7: the headless edit drew a lower rounded collar with a big pink lining under the chin (read as a long neck)
    ("wizard", "walk"): {1: {2: (0, 6), 6: (0, 6)}},
    # 02/12 Assassin: the headless edits drew the headphones / collar 2-6 px lower than idle -> pink neck strip under the chin
    ("assassin", "walk"): {0: (0, 5), 1: (0, 1), 2: (0, 3), 6: (0, 2), 7: (0, 3)},
    # Cleric 02/12: the headless edits drew a lower round collar opening (pink lining) -> the neck read 6-8 px longer than idle;
    # 03/12 (all 8 dirs, read on the 4x neck strips): d0 still ~4 px long -> 11, d1 / d7 ~3 px, d6 ~4 px (lower hood edge)
    ("cleric", "walk"): {0: (0, 11), 1: (0, 3), 2: (0, 6), 6: (0, 4), 7: (0, 3)},
    # 03/12 V6.3 Unity-style Walk redraw (art folder walk-v63), read by eye on the neck strips
    ("wizard", "walk-v63"): {6: (8, 8), 7: (0, 4)},
    # 03/12 V6.4 (unity poses as the direct model; art folder walk-v64)
    ("wizard", "walk-v64"): {},
    ("wizard", "walk-v65"): {},  # V6.5 = V6.4 + left / right from the unity sheet key poses
    # 03/12 V6.4 Cleric / Assassin (unity female walk as the motion model), read by eye on the neck strips
    ("cleric", "walk-v64"): {0: (0, 18), 1: (0, 14), 7: (0, 11)},
    ("assassin", "walk-v64"): {},
}
# art folders whose walk frames are re-placed on one smooth bob + one chest centre (jerk fix 03/12), bob amplitude in cell px
SMOOTH_PLACE = {("wizard", "walk-v64"), ("cleric", "walk-v64"), ("assassin", "walk-v64")}
SMOOTH_PLACE |= {("wizard", "walk-v65")}  # wizard V6.5 (left / right from the unity sheet)  # (cls, art folder)
BOB_PX = 3.0
# dirs whose head follows the body's chest / clothes-top shift instead of the collar line (collar detection lost there)
NECK_BY_TOP = {("wizard", "walk-v63"): {6}, ("wizard", "walk-v64"): set(), ("wizard", "walk-v65"): set()}
# weapon angle window around the idle angle (deg) per anim: walk = carried as idle, attack = swung
ANGLE_WIN = {"walk": 20, "attack": 100}
# weapon in front of the body (True) / behind per (cls, anim, d, part) where it differs from the idle order
ORDER = {}


# art folder per anim (03/12/2026 V6.3 Unity-style Walk redraw): env FEMALE_MOTION_DIRS="walk=walk-v63" reads walk art from
# trickster-v6/walk-v63/src (sources.json there) instead of trickster-v6/walk/src
ANIM_DIRS = dict(kv.split("=", 1) for kv in os.environ.get("FEMALE_MOTION_DIRS", "").split(",") if "=" in kv)


def src_dir(cls, anim):
    return os.path.join(F.ROOT, "Assets/ArtLibrary/classes", cls, "trickster-v6", ANIM_DIRS.get(anim, anim), "src")


def pic(cls, anim, kind, g):
    o = PICS.get((cls, anim), {}).get(g)
    if o:
        return os.path.join(src_dir(cls, anim), o[0 if kind == "whole" else 1])
    return os.path.join(src_dir(cls, anim), "v62%s-%s-%s-1.png" % (anim, kind, g))


ORIG = {}  # id(figure array) -> (picture path, x0, y0) of the crop in its picture


def frames_of(path, nrows):
    """Rows (top to bottom) of RGBA figures (left to right) of a keyed picture (green or magenta key)."""
    full = F._keyed_full(path, green=F._green_key(path))
    a = full[..., 3] > 128
    lab, n = ndimage.label(ndimage.binary_dilation(a, iterations=6))
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    figs = []
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sizes[i - 1] < 3000:
            continue
        m = (lab[sl] == i) & a[sl]
        f = full[sl].copy()
        f[..., 3] = np.where(m, f[..., 3], 0)
        figs.append((f, (sl[1].start + sl[1].stop) / 2.0, (sl[0].start + sl[0].stop) / 2.0))
        ORIG[id(f)] = (path, sl[1].start, sl[0].start)
    if len(figs) < nrows * FRAMES:
        # touching figures (hair / daggers bridge neighbours, 02/12 Assassin): cut every row band into FRAMES equal columns
        H, Wd = a.shape
        rows_y = np.array_split(np.arange(H), nrows) if nrows > 1 else [np.arange(H)]
        figs = []
        for ry in rows_y:
            for c in range(FRAMES):
                x0, x1 = c * Wd // FRAMES, (c + 1) * Wd // FRAMES
                sub = full[ry[0]:ry[-1] + 1, x0:x1].copy()
                m = sub[..., 3] > 128
                if m.sum() < 3000:
                    continue
                lab2, n2 = ndimage.label(ndimage.binary_dilation(m, iterations=2))
                sz = ndimage.sum(m, lab2, range(1, n2 + 1))
                keep = np.isin(lab2, np.nonzero(sz >= 150)[0] + 1) & m
                ys_, xs_ = np.nonzero(keep)
                sl = (slice(ys_.min(), ys_.max() + 1), slice(xs_.min(), xs_.max() + 1))
                f = sub[sl].copy()
                f[..., 3] = np.where(keep[sl], f[..., 3], 0)
                figs.append((f, x0 + (sl[1].start + sl[1].stop) / 2.0, ry[0] + (sl[0].start + sl[0].stop) / 2.0))
                ORIG[id(f)] = (path, x0 + sl[1].start, ry[0] + sl[0].start)
    ys = np.array([f[2] for f in figs])
    order = np.argsort(ys)
    per = len(figs) // nrows
    out = []
    for r in range(nrows):
        idx = order[r * per:(r + 1) * per] if r < nrows - 1 else order[r * per:]
        out.append([figs[i][0] for i in sorted(idx, key=lambda i: figs[i][1])])
    return out


# explicit layout per (cls, anim): [(d, whole file, rows, row, headless file, rows, row)] (02/12: walk drawn with a red marker on the
# anatomical RIGHT leg so ChatGPT alternates the legs; the headless edit also returns the leg to its colours, the whole frames keep the
# red marker: they are only the reference for the head / grips)
SOURCES = {}


def group_rows(cls, anim, kind):
    """{d: [frames]} of the pictures of one kind that exist."""
    sj = os.path.join(src_dir(cls, anim), "sources.json")  # [[d, whole, rows, row, headless, rows, row], ...] next to the art
    if (cls, anim) not in SOURCES and os.path.exists(sj):
        with open(sj, encoding="utf-8-sig") as fh:
            SOURCES[(cls, anim)] = [tuple(e) for e in json.load(fh)["sources"]]
    if (cls, anim) in SOURCES:
        out, cache = {}, {}
        for d, wf, wn, wr, hf, hn, hr in SOURCES[(cls, anim)]:
            f, n, r = (wf, wn, wr) if kind == "whole" else (hf, hn, hr)
            p = os.path.join(src_dir(cls, anim), f)
            if not os.path.exists(p):
                continue
            if p not in cache:
                cache[p] = frames_of(p, n)
            out[d] = cache[p][r]
        return out
    out = {}
    done = set()
    if kind == "hl":
        for pg, gs in HL_PAIRS.items():
            p = pic(cls, anim, "hl", pg)
            if os.path.exists(p):
                rows = frames_of(p, len(gs))
                for r, g in zip(rows, gs):
                    out[GROUPS[g][0]] = r
                    done.add(g)
    for g, ds in GROUPS.items():
        if g in done:
            continue
        p = pic(cls, anim, kind, g)
        if not os.path.exists(p):
            continue
        rows = frames_of(p, len(ds))
        # second step drawn alone (02/12: ChatGPT repeated the same leading leg in f5-f8 of an 8-frame row even after 2 edits): a
        # "-s2" picture with 4 frames per row (other leg leading) replaces f5-f8
        p2 = p.replace("-%s-1.png" % g, "-%s-s2-1.png" % g)
        rows2 = frames_of(p2, len(ds)) if os.path.exists(p2) else None
        for i, (r, d) in enumerate(zip(rows, ds)):
            out[d] = r[:4] + _match(rows2[i][:4], r[:4]) if rows2 else r
    # one dir's second step drawn alone: v62<anim>-<kind>-d<d>-s2-1.png (one row, 4 frames)
    for d in list(out):
        p3 = os.path.join(src_dir(cls, anim), "v62%s-%s-d%d-s2-1.png" % (anim, kind, d))
        if os.path.exists(p3):
            out[d] = out[d][:4] + _match(frames_of(p3, 1)[0][:4], out[d][:4])
    return out


def _match(frames, ref):
    """frames scaled to the median height of ref (the second-step picture is often drawn bigger, 02/12)."""
    k = float(np.median([f.shape[0] for f in ref])) / float(np.median([f.shape[0] for f in frames]))
    return [C.resize(f, k) if abs(k - 1) > 0.01 else f for f in frames]


# ---------------------------------------------------------------- idle reference (installed skin)
def _json(rel):
    with open(os.path.join(FW.RES, rel + ".json"), encoding="utf-8") as fh:
        return json.load(fh)


def skin_rel(cls):
    return "Data/classes/%s/test-skins/trickster-baked/" % cls


def idle_ref(cls):
    b = _json(skin_rel(cls) + "body")
    c = _json(skin_rel(cls) + "class")
    sheet = np.array(Image.open(os.path.join(FW.RES, b["sheets"] + "idle.png")).convert("RGBA"))
    bodies = {d: sheet[d * CH:(d + 1) * CH] for d in range(8)}
    anchors = {h["dir"]: (h["x"], h["y"]) for h in b["head"] if h["anim"] == "idle"}
    grips = {}
    for g in c["grips"]:
        if g["anim"] == "idle":
            grips[(g["part"], g["dir"])] = g
    return bodies, anchors, grips, b, c


def clothes_top(cell):
    m = (cell[..., 3] > 128) & ~C.skin(cell)
    rows = np.nonzero(m.sum(1) > 6)[0]
    return int(rows.min()) if rows.size else 0


def _paste(r, x0, y0):
    return W._paste(r, x0, y0)


def chest_cx(cell):
    ny = clothes_top(cell)
    xs = np.nonzero((cell[ny + 15:ny + 60, :, 3] > 128).any(0))[0]
    return (xs.min() + xs.max()) / 2.0 if xs.size else CW / 2.0


# ---------------------------------------------------------------- cells
def register_whole(wfig, body, k):
    """(cell, IoU, s): the whole figure scaled k * s (s 0.90-1.10) placed for the best alpha IoU with the body below its clothes top + 12
    (FFT cross-correlation of the masks at half resolution, then +-2 px at full); weapons / head add the same noise everywhere."""
    from scipy.signal import fftconvolve
    ref = body[..., 3] > 128
    region = np.zeros(ref.shape, bool)
    region[clothes_top(body) + 12:] = True
    tgt = (ref & region)[::2, ::2].astype(np.float32)
    best = None
    for s in np.arange(0.76, 1.341, 0.03):  # 02/12: the headless edit can be drawn 10-25 % bigger than its whole picture
        r = C.resize(wfig, k * s)
        m = (r[..., 3] > 128).astype(np.float32)[::2, ::2]
        # only the part of the figure that lands below the clothes top matters: approximate with the lower 70 % of the figure
        m2 = m.copy()
        m2[:int(0.3 * m.shape[0])] = 0
        corr = fftconvolve(tgt, m2[::-1, ::-1], mode="full")
        iy, ix = np.unravel_index(int(np.argmax(corr)), corr.shape)
        y0, x0 = (iy - m.shape[0] + 1) * 2, (ix - m.shape[1] + 1) * 2
        for dy in range(-2, 3):
            for dx in range(-2, 3):
                c = _paste(r, x0 + dx, y0 + dy)
                a = (c[..., 3] > 128) & region
                v = (a & ref).sum() / float((a | (ref & region)).sum() or 1)
                if best is None or v > best[0]:
                    best = (v, s, c)
    return best[2], float(best[0]), float(best[1])


def register_canvas(wfig, hfig, body, k, X0, Y0):
    """(cell, IoU, s): the headless picture is an EDIT of the whole picture on the same canvas, so the whole frame goes where its crop
    origin maps with the headless frame's transform (k, X0, Y0); then a small search (s 0.97-1.03, +-6 px) for the best alpha IoU below
    the clothes top (ChatGPT edits move figures a few px)."""
    wo, ho = ORIG.get(id(wfig)), ORIG.get(id(hfig))
    if not wo or not ho:
        return None, 0.0, 1.0
    ref = body[..., 3] > 128
    region = np.zeros(ref.shape, bool)
    region[clothes_top(body) + 12:] = True
    best = None
    for s in (0.97, 1.0, 1.03):
        r = C.resize(wfig, k * s)
        bx = X0 + (wo[1] - ho[1]) * k - (r.shape[1] - wfig.shape[1] * k) / 2.0
        by = Y0 + (wo[2] - ho[2]) * k - (r.shape[0] - wfig.shape[0] * k)
        for dy in range(-6, 7, 2):
            for dx in range(-6, 7, 2):
                c = _paste(r, int(round(bx + dx)), int(round(by + dy)))
                a = (c[..., 3] > 128) & region
                v = (a & ref).sum() / float((a | (ref & region)).sum() or 1)
                if best is None or v > best[0]:
                    best = (v, s, c)
    return best[2], float(best[0]), float(best[1])


def cells(cls, anim):
    """({d: [body cells]}, {d: [whole cells]}, info) for the dirs with both pictures."""
    ib, _a, _g, _b, _c = idle_ref(cls)
    hl = group_rows(cls, anim, "hl")
    wh = group_rows(cls, anim, "whole")
    bodies, wholes, info = {}, {}, {}
    for d in sorted(set(hl) & set(wh)):
        hf, wf = hl[d][:FRAMES], wh[d][:FRAMES]
        idle_h = FEET - clothes_top(ib[d]) + 1
        hs = []
        for f in hf:
            m = (f[..., 3] > 128) & ~C.skin(f)
            top = np.nonzero(m.sum(1) > 3)[0].min()
            hs.append(f.shape[0] - top)
        k = idle_h / float(np.percentile(hs, 75 if anim == "walk" else 90))
        smooth = (cls, ANIM_DIRS.get(anim, anim)) in SMOOTH_PLACE and anim == "walk"
        ks = [k] * len(hf)
        if smooth:
            # 03/12 jerk fix (user: "đi như cà giật"): ChatGPT draws each frame a few % taller / shorter, so with the sole on feetY the
            # torso + head zig-zagged 4-10 px every 70 ms (d1 tops 254 261 256 260 252 ...). Scale each frame about its sole so its height
            # follows one smooth bob: lowest at F2 / F6, highest at F4 / F8 (design V6.3), amplitude BOB_PX.
            hk = np.array(hs, float) * k
            tgt = [float(np.mean(hk)) - BOB_PX * np.cos(np.pi * (i - 1) / 2.0) for i in range(len(hf))]
            ks = [k * t / h for t, h in zip(tgt, hk)]
        placed = []
        for f, kf in zip(hf, ks):
            r = C.resize(f, kf)
            x0, y0 = CW // 2 - r.shape[1] // 2, FEET - r.shape[0] + 1
            placed.append((r, x0, y0))
        cxs = [chest_cx(_paste(r, x0, y0)) for r, x0, y0 in placed]
        sx = int(round(chest_cx(ib[d]) - float(np.mean(cxs))))
        # smooth: every frame's chest centre on the idle chest centre (the per-frame drawing offsets jiggled the torso 3-6 px sideways)
        sxs = [int(round(chest_cx(ib[d]) - cx)) for cx in cxs] if smooth else [sx] * len(placed)
        if anim == "attack":
            # 03/12 V6.4 attack: feet planted = every frame centred on the idle FEET (the chest band holds the swung staff / dagger arm;
            # the male attack slid 40 px on its chest centre, build-male-v62-anims.py 02/12). In place: no step toward the target.
            def feet_cx(img):
                xs = np.nonzero((img[FEET - 40:FEET + 1, :, 3] > 128).any(0))[0]
                return (xs.min() + xs.max()) / 2.0 if len(xs) else CW / 2.0
            fx0 = feet_cx(ib[d])
            sxs = [int(round(fx0 - feet_cx(_paste(r, x0, y0)))) for r, x0, y0 in placed]
        bl, wl, il = [], [], []
        for (r, x0, y0), w, h, sx in zip(placed, wf, hf, sxs):
            cell = _paste(r, x0 + sx, y0)
            wc, v, s = register_canvas(w, h, cell, k if not smooth else ks[len(bl)], x0 + sx, y0)
            if v < 0.75:
                wc2, v2, s2 = register_whole(w, cell, k)
                if v2 > v:
                    wc, v, s = wc2, v2, s2
            bl.append(cell)
            wl.append(wc)
            il.append((round(v, 3), round(s, 3)))
        lm = LEG_MIRROR.get((cls, ANIM_DIRS.get(anim, anim)), {})
        if d in lm:
            bl = mirror_legs(bl, lm[d])
        bodies[d], wholes[d], info[d] = bl, wl, (round(k, 3), il)
    return bodies, wholes, info


# Straight front / back views (03/12 V6.3 walk, Wizard UP): ChatGPT kept lifting the same screen-side leg in both half cycles even after
# 2 leg edits. These dirs are near symmetric, so the second half's legs = the first half's legs mirrored about the body centre:
# {(cls, anim): {d: leg_row}}, frames 4-7 take frames 0-3 below leg_row (cell row; Wizard skirt hem ~387), their own upper body kept.
LEG_MIRROR = {("wizard", "walk-v63"): {4: 392}, ("wizard", "walk-v64"): {3: 392, 5: 392}, ("wizard", "walk-v65"): {3: 392, 5: 392}, ("cleric", "walk-v64"): {4: 418}, ("assassin", "walk-v64"): {4: 385}}


def mirror_legs(frames, leg_row, blend=6):
    out = list(frames)
    for f in range(4, min(8, len(frames))):
        src, dst = frames[f - 4], frames[f]
        cs, cd = chest_cx(src), chest_cx(dst)
        m = src[:, ::-1]  # mirrored about the cell centre CW/2: x -> CW-1-x; then move its centre (CW-1-cs) onto cd
        sh = int(round(cd - (CW - 1 - cs)))
        m = np.roll(m, sh, 1)
        new = dst.copy()
        new[leg_row:] = m[leg_row:]
        for i in range(blend):  # soft seam: blend the rows just above leg_row
            y = leg_row - blend + i
            t = (i + 1) / float(blend + 1)
            a = (dst[y].astype(np.float32) * (1 - t) + m[y].astype(np.float32) * t)
            new[y] = np.where((dst[y, :, 3:4] > 0) | (m[y, :, 3:4] > 0), a, 0).astype(np.uint8)
        out[f] = new
    return out


def head_offsets(cls, anim, bodies, ib, anchors):
    """{d: [(x, y) head anchor per frame]}: idle anchor + collar track + FIX (by eye)."""
    out = {}
    fx = FIX.get((cls, ANIM_DIRS.get(anim, anim)), {})  # keyed by art folder (walk = V6.2 art, walk-v63 = redraw)
    for d, frames in bodies.items():
        ax, ay = anchors[d]
        tr = [W.collar_track(ib[d], b)[0] for b in frames]
        # dy from the collar line at the neck column (02/12: the collar-band match drifted 6-10 px on the passing frames -> long neck):
        # the first row under the chin where the body has cloth across the neck, vs the idle body's
        nx = int(round(ax))
        c0 = collar_line(ib[d], nx)
        if c0 is not None:
            tr2 = []
            for (dx, dy), b in zip(tr, frames):
                c = collar_line(b, nx + int(round(dx)))
                tr2.append((dx, (c - c0) if c is not None else dy))
            tr = tr2
        # the collar track jumps on some frames (02/12: +28 px when a swinging arm crosses the collar band): a frame further than 5 px
        # from the dir's median takes the median + its own clothes-top change (the body bob)
        mx, my = float(np.median([t[0] for t in tr])), float(np.median([t[1] for t in tr]))
        tops = [clothes_top(b) for b in frames]
        mt = float(np.median(tops))
        fixed = []
        for (dx, dy), top in zip(tr, tops):
            if abs(dx - mx) > 5:
                dx = mx
            if abs(dy - my) > 14:  # collar line lost (arm across the neck): median + the body's own bob
                dy = my + max(-8.0, min(8.0, top - mt))
            fixed.append((dx, dy))
        if d in NECK_BY_TOP.get((cls, ANIM_DIRS.get(anim, anim)), ()):
            # collar line / track lost on this facing (03/12 Wizard V6.3 left: dy +32..46, the neck column hits the hair / sleeve):
            # head = idle anchor moved by the body's own shift (chest centre, clothes top), then FIX by eye
            c0x, t0 = chest_cx(ib[d]), clothes_top(ib[d])
            fixed = [(chest_cx(b) - c0x, float(clothes_top(b) - t0)) for b in frames]
        if (cls, ANIM_DIRS.get(anim, anim)) in SMOOTH_PLACE and anim == "walk":
            # jerk fix 03/12: the collar line read per frame is noisy (+-3-6 px: arms / hair cross the neck column) -> head = body shift
            # (chest centre, clothes top vs idle) + ONE per-dir offset (median of the collar-read residuals), so the head rides the bob
            c0x, t0 = chest_cx(ib[d]), clothes_top(ib[d])
            sh = [(chest_cx(b) - c0x, float(clothes_top(b) - t0)) for b in frames]
            rx = float(np.median([fx_[0] - s_[0] for fx_, s_ in zip(fixed, sh)]))
            ry = float(np.median([fx_[1] - s_[1] for fx_, s_ in zip(fixed, sh)]))
            fixed = [(s_[0] + rx, s_[1] + ry) for s_ in sh]
        e = fx.get(d, (0, 0))
        per = e if isinstance(e, dict) else {f: e for f in range(len(fixed))}  # {frame: (dx, dy)} or one (dx, dy) for the dir
        out[d] = [(ax + dx + per.get(f, (0, 0))[0], ay + dy + per.get(f, (0, 0))[1]) for f, (dx, dy) in enumerate(fixed)]
    return out


def collar_line(cell, x, half=12, need=10):
    """First row (from cut - 40) where the body has >= need cloth px (opaque, not skin) within x +- half: the collar's top at the neck."""
    a = (cell[..., 3] > 128) & ~C.skin(cell)
    band = a[:, max(0, x - half):x + half]
    for y in range(CUT - 40, CUT + 80):
        if band[y].sum() >= need:
            return y
    return None


def heads_union_shifted(d, sx, sy):
    alpha, hair = FW.heads_union(d, CW, CH)
    return np.roll(np.roll(alpha, sy, 0), sx, 1), np.roll(np.roll(hair, sy, 0), sx, 1)


def collar_and_body(body, d, sx, sy):
    """(body, collar overlay) for a frame whose head is moved (sx, sy) from the idle head place (female_baked_write.write rule)."""
    alpha, hair = heads_union_shifted(d, sx, sy)
    cut = CUT + sy
    b = body.copy()
    # the headless edit's own neck stub beside the shared head's neck: skin near the neck column above the cut, not under the head
    nx = 203 + sx
    sk = C.skin(b)
    zone_n = np.zeros(sk.shape, bool)
    zone_n[max(0, cut - 45):cut + 2, max(0, nx - 26):nx + 26] = True
    b[..., 3] = np.where(zone_n & sk & ~alpha, 0, b[..., 3])
    zone = np.zeros(alpha.shape, bool)
    zone[cut + 1:cut + 40] = True
    zone &= ndimage.binary_dilation(alpha, iterations=6)
    top = np.zeros(alpha.shape, bool)
    top[:cut + 8] = True
    zone &= ~ndimage.binary_dilation(alpha & top & ~hair, iterations=1)
    c = b.copy()
    c[..., 3] = np.where(zone & (b[..., 3] > 20) & ~ndimage.binary_dilation(hair, iterations=1), b[..., 3], 0)
    return b, c


# ---------------------------------------------------------------- weapons
def weapon_arts(cls, c):
    out = {}
    for w in c["weapons"]:
        if w["view"] == 0:
            out[w["part"]] = (np.array(Image.open(os.path.join(FW.RES, w["sheet"] + ".png")).convert("RGBA")), w["gx"], w["gy"])
    return out


def fists(body):
    return FW.fists_v6(body, CUT)


def place_layer(art, gx, gy, x, y, ang):
    canvas = Image.new("RGBA", (CW, CH))
    FW.place(canvas, art, gx, gy, x, y, ang, False)
    return np.array(canvas)


def is_front(body, whole, layer):
    a = (layer[..., 3] > 128) & (body[..., 3] > 128)
    if a.sum() < 40:
        return False
    dw = np.abs(whole[..., :3].astype(np.float32) - layer[..., :3].astype(np.float32)).mean(-1)[a]
    db = np.abs(whole[..., :3].astype(np.float32) - body[..., :3].astype(np.float32)).mean(-1)[a]
    return float(np.mean(dw < db)) > 0.5


def blob_near(body, x, y, r):
    """Centroid of the skin blob (40-2000 px) nearest to (x, y) within r px, or None."""
    sk = C.skin(body)
    lab, n = ndimage.label(sk)
    best = None
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        m = lab[sl] == i
        z = int(m.sum())
        if not 40 <= z <= 2000:
            continue
        cy, cx = ndimage.center_of_mass(m)
        cy, cx = cy + sl[0].start, cx + sl[1].start
        dd = np.hypot(cx - x, cy - y)
        if dd <= r and (best is None or dd < best[0]):
            best = (dd, (float(cx), float(cy)))
    return best[1] if best else None


_IDLE_FIST = {}


def idle_fist(cls, d, part, ib, ig):
    k = (cls, d, part)
    if k not in _IDLE_FIST:
        _IDLE_FIST[k] = blob_near(ib[d], ig["x"], ig["y"], 34)
    return _IDLE_FIST[k]


def hold_mask(body, x, y, r=30):
    sk = C.skin(body)
    lab, n = ndimage.label(sk)
    best = None
    for i in range(1, n + 1):
        m = lab == i
        z = m.sum()
        if not 40 <= z <= 2000:
            continue
        cy, cx = ndimage.center_of_mass(m)
        dd = np.hypot(cx - x, cy - y)
        if dd <= r and (best is None or dd < best[0]):
            best = (dd, i)
    return ndimage.binary_dilation(lab == best[1], iterations=2) if best else None


def grips(cls, anim, bodies, wholes, ib, igrips, arts):
    """{d: [{part: (x, y, angle, front)}]} per frame + hand layers {d: [cell]}."""
    out, hands = {}, {}
    win = ANGLE_WIN[anim]
    parts = sorted(arts)
    for d, frames in bodies.items():
        seq, hs = [], []
        for f, body in enumerate(frames):
            whole = wholes[d][f]
            (cdx, cdy), _e = W.collar_track(ib[d], body)
            fl = fists(body)
            res, hand = {}, np.zeros((CH, CW, 4), np.uint8)
            taken = None
            for part in parts:
                art, gx, gy = arts[part]
                ig = igrips[(part, d)]
                ex, ey = ig["x"] + cdx, ig["y"] + cdy  # idle grip carried by the body
                near = min(fl, key=lambda p: np.hypot(p[0] - ex, p[1] - ey)) if fl else None
                if near is None or np.hypot(near[0] - ex, near[1] - ey) > 70:
                    near = (ex, ey)
                ia = int(round(ig["angle"]))
                if anim == "walk":
                    # walk (ChatGPT design: the weapon is carried as in idle, sway +-2-5 deg): the idle grip moved with the hand = the
                    # idle fist -> this frame's fist (the skin blob nearest the idle grip carried by the body), idle angle. (02/12: fitting
                    # the game staff on ChatGPT's drawn staff put it behind the head / at the feet.)
                    x, y = ex, ey
                    f0 = idle_fist(cls, d, part, ib, ig)
                    f1 = blob_near(body, ex, ey, 34)
                    if f0 is not None and f1 is not None:
                        x, y = ig["x"] + (f1[0] - f0[0]), ig["y"] + (f1[1] - f0[1])
                    ang, e = float(ia), 0.0
                else:
                    x, y, ang, e = FW.weapon_fit(art, gx, gy, whole, ia - win, ia + win, near=(near[0], near[1], 26), exclude=taken)
                if part == "weapon" and cls != "assassin":
                    x, y = FW.butt_slide((art, gx, gy, None), x, y, ang)
                # order as the approved idle (the colour test on the whole frame read the game art against a shorter / other drawn
                # weapon: Assassin front daggers came out "behind", 02/12 synthetic test); ORDER overrides per (cls, anim, d, part)
                fr = ORDER.get((cls, anim, d, part), not ig["behind"])
                if fr:
                    hm = hold_mask(body, x, y)
                    if hm is not None:
                        hand[hm] = body[hm]
                if cls == "assassin":
                    yy, xx = np.ogrid[:CH, :CW]
                    taken = (xx - x) ** 2 + (yy - y) ** 2 <= 40 ** 2
                res[part] = (round(float(x), 1), round(float(y), 1), round(float(ang), 1), bool(fr), round(float(e), 1))
            seq.append(res)
            hs.append(hand)
        out[d], hands[d] = seq, hs
    return out, hands


# ---------------------------------------------------------------- compose (as the game draws) + proof
def compose(cls, anim, d, f, layers, style=0):
    """One frame as the game draws it, from the computed layers (not from the installed sheets): back hair, weapons behind, body, head,
    iris, collar, weapons in front, hand."""
    c = _json(skin_rel(cls) + "class")
    hd = next(h for h in c["hair"] if h["style"] == style)
    tones = dye.ramp_tones(c["hairRamp"])
    body, collar, hand, (hx, hy), gr, arts = layers
    ox, oy = int(round(hx - hd["ax"])), int(round(hy - hd["ay"]))
    sh = lambda a: np.roll(np.roll(a, oy, 0), ox, 1)
    cell = lambda rel: FW.strip_cell(FW._png(rel), d, CW, CH)
    canvas = Image.new("RGBA", (CW, CH))
    canvas.alpha_composite(Image.fromarray(dye.recolour(sh(cell(hd["backSheet"])), sh(cell(hd["backSheet"] + "-mask")), tones)))
    for part, (x, y, ang, fr, _e) in gr.items():
        if not fr:
            a, gx, gy = arts[part]
            FW.place(canvas, a, gx, gy, x, y, ang, False)
    canvas.alpha_composite(Image.fromarray(body))
    for part, (x, y, ang, fr, _e) in gr.items():
        if fr:
            a, gx, gy = arts[part]
            FW.place(canvas, a, gx, gy, x, y, ang, False)
    canvas.alpha_composite(Image.fromarray(hand))
    canvas.alpha_composite(Image.fromarray(dye.recolour(sh(cell(hd["sheet"])), sh(cell(hd["mask"])), tones)))
    fe = next((e for e in c.get("face", []) if e.get("forHair") == style), None)
    if fe:
        canvas.alpha_composite(Image.fromarray(dye.recolour(sh(cell(fe["sheet"])), sh(cell(fe["mask"])), dye.ramp_tones(fe["eyeRamp"]))))
    canvas.alpha_composite(Image.fromarray(collar))
    return np.array(canvas)


def build(cls, anim):
    ib, anchors, igrips, b, c = idle_ref(cls)
    bodies, wholes, info = cells(cls, anim)
    heads = head_offsets(cls, anim, bodies, ib, anchors)
    arts = weapon_arts(cls, c)
    gr, hands = grips(cls, anim, bodies, wholes, ib, igrips, arts)
    layers = {}
    for d in bodies:
        for f in range(len(bodies[d])):
            hx, hy = heads[d][f]
            sx, sy = int(round(hx - anchors[d][0])), int(round(hy - anchors[d][1]))
            # shift relative to the IDLE head place (the idle anchor already holds HEAD_OFFSET_V6; heads_union is at ax / ay)
            ax0, ay0 = 203.0, float(round(CUT / 2.0))
            bb, col = collar_and_body(bodies[d][f], d, int(round(hx - ax0)), int(round(hy - ay0)))
            layers[(d, f)] = (bb, col, hands[d][f], (hx, hy), gr[d][f], arts)
    return dict(bodies=bodies, wholes=wholes, info=info, heads=heads, grips=gr, layers=layers, idle=(ib, anchors), arts=arts)


def on_bg(a, bg=(214, 196, 160)):
    im = Image.new("RGBA", (a.shape[1], a.shape[0]), bg + (255,))
    im.alpha_composite(Image.fromarray(a))
    return im.convert("RGB")


def proof(cls, anim, out_png, R=None):
    """OUT: per dir 2 rows (whole ChatGPT | layered as game) x 8 frames + idle at the left; OUT-neck: chin / nape / collar crops 3x (idle
    layered | each layered frame | the whole frame under it)."""
    R = R or build(cls, anim)
    ib, anchors = R["idle"]
    idle_l = {d: FW.compose(cls, d, 0) for d in range(8)}
    dirs = sorted(R["bodies"])
    y0, y1 = 40, 505
    rows = []
    for d in dirs:
        top, bot = [on_bg(idle_l[d]).crop((0, y0, CW, y1))], [on_bg(idle_l[d]).crop((0, y0, CW, y1))]
        for f in range(len(R["bodies"][d])):
            top.append(on_bg(R["wholes"][d][f]).crop((0, y0, CW, y1)))
            bot.append(on_bg(compose(cls, anim, d, f, R["layers"][(d, f)])).crop((0, y0, CW, y1)))
        for line in (top, bot):
            im = Image.new("RGB", (CW * len(line), y1 - y0))
            for i, p in enumerate(line):
                im.paste(p, (i * CW, 0))
            dr = ImageDraw.Draw(im)
            for y in (FEET - y0,):
                dr.line([(0, y), (im.width, y)], fill=(0, 0, 255))
            dr.text((4, 4), "d%d" % d, fill=(0, 0, 0))
            rows.append(im)
    W_ = max(r.width for r in rows)
    sheet = Image.new("RGB", (W_, sum(r.height for r in rows)), (90, 90, 90))
    yy = 0
    for r in rows:
        sheet.paste(r, (0, yy))
        yy += r.height
    sheet = sheet.resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS)
    sheet.save(out_png)
    # neck strips: 4x crops around each frame's own neck point (the head anchor moved), idle first; red tick = the neck point row
    z = 4
    nrows = []
    for d in dirs:
        ax, ay = anchors[d]

        def crop(img, hx, hy):
            nx, ny = int(round(203 + hx - 203.0)), int(round(CUT + hy - round(CUT / 2.0)))
            return img.crop((nx - 60, ny - 45, nx + 60, ny + 40))
        line_l = [crop(on_bg(idle_l[d]), ax, ay)]
        for f in range(len(R["bodies"][d])):
            hx, hy = R["heads"][d][f]
            line_l.append(crop(on_bg(compose(cls, anim, d, f, R["layers"][(d, f)])), hx, hy))
        cx0, cx1, cy0, cy1 = 0, 120, 0, 85
        for line in (line_l,):
            im = Image.new("RGB", ((cx1 - cx0) * len(line), cy1 - cy0))
            for i, p in enumerate(line):
                im.paste(p, (i * (cx1 - cx0), 0))
            im = im.resize((im.width * z, im.height * z), Image.NEAREST)
            dr = ImageDraw.Draw(im)
            for i in range(len(line)):
                x0_ = i * (cx1 - cx0) * z
                dr.line([(x0_, 0), (x0_, im.height)], fill=(60, 60, 60))
                for y in range(0, cy1, 5):  # row ticks every 5 px (10 px longer), red = the neck point row
                    dr.line([(x0_, y * z), (x0_ + (10 if y % 10 == 0 else 5), y * z)], fill=(255, 0, 0) if y == 45 else (0, 0, 0))
                dr.line([(x0_ + 60 * z, 0), (x0_ + 60 * z, 8)], fill=(255, 0, 0))
                dr.text((x0_ + 14, 2), "idle" if i == 0 else "f%d" % i, fill=(0, 0, 160))
            dr.text((4, 4), "d%d" % d, fill=(255, 0, 0))
            nrows.append(im)
        nrows.append(Image.new("RGB", (nrows[-1].width, 6), (255, 255, 255)))
    sheet = Image.new("RGB", (max(r.width for r in nrows), sum(r.height for r in nrows)), (90, 90, 90))
    yy = 0
    for r in nrows:
        sheet.paste(r, (0, yy))
        yy += r.height
    sheet.save(out_png.replace(".png", "-neck.png"))
    print("wrote", out_png, "(+ -neck)")
    for d in dirs:
        hs = R["heads"][d]
        print("  d%d k %s head %s grips %s" % (d, R["info"][d][0], [(round(x - anchors[d][0]), round(y - anchors[d][1])) for x, y in hs],
                                              [{p: (v[2], "F" if v[3] else "b", v[4]) for p, v in g.items()} for g in R["grips"][d]]))
    return R


# ---------------------------------------------------------------- install
def install(cls, anim):
    R = build(cls, anim)
    b = _json(skin_rel(cls) + "body")
    c = _json(skin_rel(cls) + "class")
    dirs = sorted(R["bodies"])
    if len(dirs) < 8:
        print("%s %s: only dirs %s have art, NOT installed" % (cls, anim, dirs))
        return
    body_s = np.zeros((CH * 8, CW * FRAMES, 4), np.uint8)
    col_s, hand_s = body_s.copy(), body_s.copy()
    heads, grips = [], []
    for d in range(8):
        for f in range(FRAMES):
            bb, col, hand, (hx, hy), gr, _arts = R["layers"][(d, f)]
            sl = (slice(d * CH, (d + 1) * CH), slice(f * CW, (f + 1) * CW))
            body_s[sl], col_s[sl], hand_s[sl] = bb, col, hand
            heads.append({"anim": anim, "dir": d, "f": f, "x": round(float(hx), 1), "y": round(float(hy), 1), "w": 1, "angle": 0})
            for part, (x, y, ang, fr, _e) in gr.items():
                grips.append({"part": part, "anim": anim, "dir": d, "f": f, "x": x, "y": y, "angle": ang, "behind": not fr,
                              "flip": False, "view": 0})
    sheets = b["sheets"]
    for sub in ("", "collar/", "hand/"):
        os.makedirs(os.path.join(FW.RES, sheets, sub), exist_ok=True)
    Image.fromarray(body_s).save(os.path.join(FW.RES, sheets, anim + ".png"))
    Image.fromarray(col_s).save(os.path.join(FW.RES, sheets, "collar", anim + ".png"))
    Image.fromarray(hand_s).save(os.path.join(FW.RES, sheets, "hand", anim + ".png"))
    b["anims"] = [a for a in b["anims"] if a["name"] != anim] + [{"name": anim, "frames": FRAMES}]
    b["head"] = [h for h in b["head"] if h["anim"] != anim] + heads
    b["note"] = b["note"].split(" | ")[0] + " | walk / attack 8 frames x 8 dirs: Tools/female_v62_motion.py install"
    c["grips"] = [g for g in c["grips"] if g["anim"] != anim] + grips
    for kk, v in (("body", b), ("class", c)):
        with open(os.path.join(FW.RES, skin_rel(cls), kk + ".json"), "w", encoding="utf-8") as fh:
            json.dump(v, fh, indent=1)
    print("%s %s installed: %s%s.png (+ collar, hand), %d heads, %d grips" % (cls, anim, sheets, anim, len(heads), len(grips)))


def measure(cls, anim):
    import female_v62_motion_guide as G
    for kind in ("whole", "hl"):
        for g, ds in list(GROUPS.items()) + list(HL_PAIRS.items()):
            if kind == "whole" and g in HL_PAIRS:
                continue
            p = pic(cls, anim, kind, g)
            if not os.path.exists(p):
                continue
            n = len(ds)
            rows = frames_of(p, n)
            print(os.path.basename(p), Image.open(p).size, "figures per row", [len(r) for r in rows])
            for r, (sole_g, b_g) in zip(rows, G.G.rows(n)):
                hs = [f.shape[0] for f in r]
                chins = [C.chin(f) - 3 for f in r] if kind == "whole" else []
                print("   heights", hs, ("head top->chin / chin->sole %s" % [round(ch / float(h - ch), 2) for ch, h in zip(chins, hs)]) if chins else "")


def main():
    cmd = sys.argv[1]
    if cmd == "measure":
        measure(sys.argv[2], sys.argv[3])
    elif cmd == "proof":
        proof(sys.argv[2], sys.argv[3], sys.argv[4])
    elif cmd == "install":
        for cls in (CLASSES if sys.argv[2] == "all" else [sys.argv[2]]):
            for anim in (["walk", "attack"] if sys.argv[3] == "all" else [sys.argv[3]]):
                install(cls, anim)


if __name__ == "__main__":
    main()
