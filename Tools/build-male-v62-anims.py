"""Mechanic + Archer V6.2 WALK (8 dirs x 8 frames) on the layered skins (02/12/2026; user: "lÃ m walk cho táº¥t cáº£ nhÃ¢n váº­t, sau Ä‘Ã³ lÃ 
attack 1 hit"). Same method as the Warrior walk (Tools/warrior_v62_walk.py, docs/sprite-rules.md Sá»• lá»—i 02/12):
ChatGPT designed the motion itself (docs/reference/character-trickster-style/v62-male-walk-design-chatgpt.txt), drew WHOLE frames
(head + weapon, the ground truth) on the walk guide, then edited exactly those pictures into HEADLESS WEAPONLESS bodies.

Art: Assets/ArtLibrary/classes/<class>/trickster-v6/walk/src/v62walk-<tag>-{whole,hl}-<group>-<n>.png (SRC below).

Per dir d, frame f:
- body: headless figure, one scale per dir (idle body clothes-top -> sole / 75th percentile of the frames), lowest px on SOLE (the bob is
  in the drawing), chest band centred on the idle chest (walks in place);
- whole: the whole frame registered on that body (alpha IoU below the clothes top) - used for grips and for the proof only;
- neck point: the idle neck point carried by the collar / scarf track of the body (warrior_v62_walk.collar_track) + NECK_DY / NECK_DX
  per dir chosen BY EYE on the neck strips (Sá»• lá»—i 02/12: never move the head from a neck number automatically);
- weapon: the class weapon art of the idle skin (same art / size, grip rule 3 + 7), per-frame pose fitted on the whole frame near the
  idle grip carried by the body (+-ANG_RANGE deg around the idle angle), outliers -> the dir's median; drawn order = idle order.

usage: python Tools/build-male-v62-anims.py proof OUT_DIR [class]     8x8 whole | layered composite + neck strips per class
       python Tools/build-male-v62-anims.py install ROOT              add walk sheets / json to the installed Mechanic + Archer skins
                                                                      (run AFTER build-archer-v62-skin.py + build-male-v62-eyes.py)
"""
import importlib.util
import json
import os
import pickle
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)


def _load(name, file):
    sp = importlib.util.spec_from_file_location(name, os.path.join(HERE, file))
    m = importlib.util.module_from_spec(sp)
    sp.loader.exec_module(m)
    return m


A = _load("archer_v62", "build-archer-v62-skin.py")
M = A.M
M2 = _load("male_v62_mech", "build-male-v62-skins.py")  # untouched copy: A replaces M.collar_cell with the empty Archer collar
import warrior_v62_walk as WK2  # noqa: E402
import warrior_v6_head_layer as HL  # noqa: E402

C = M.C
CW, CH, CHIN, SOLE, NX = M.CW, M.CH, M.CHIN, M.SOLE, M.NX
FRAMES = 8
TAG = {"mechanic": "mech", "archer": "arch"}
# One picture per dir (v62walk-<tag>-{whole,hl}-d<dir>.png, one row of 8 frames), 02/12 (2): the first sheets (2 dirs per picture,
# "-a-1" ...) had ONE leg leading in both steps (user: "chỉ chân trái hoặc chỉ chân phải bước tới bước lui"); ChatGPT kept that even
# with a frame-by-frame leg table, a per-frame screen-side table and in fresh chats. What worked: the whole frames paint ONE leg BLUE
# as a temporary marker (F1 blue leg forward, F5 the other), the headless edit paints it back. Left dirs drawn, not mirrored.
GROUPS = [("d%d" % d, 1, [(0, d)]) for d in range(8)]
GROUPS_OF = {}
VERSION = {("mechanic", "whole", "d0"): 2, ("mechanic", "whole", "d4"): 2, ("archer", "attack", "hl", "d1"): 2, ("archer", "attack", "whole", "d3"): 2, ("mechanic", "attack", "whole", "d5"): 4}  # (class, kind, group) -> "-n" suffix when a redraw replaced a picture
# MALE_WALK_SET straight back / front views where ChatGPT kept one leg leading (Mechanic UP, 03/12, 2 tries): frames 4-7 take the legs of
# frames 0-3 mirrored about the chest centre below this cell row (own upper body kept), as female_v62_motion.LEG_MIRROR.
LEG_MIRROR_SET = {"mechanic": {4: 392}}


def mirror_legs(frames, leg_row, blend=6):
    out = list(frames)
    for f in range(4, min(8, len(frames))):
        src_, dst = frames[f - 4], frames[f]
        cs, cd = WK2.chest_cx(src_), WK2.chest_cx(dst)
        # mirror the legs about THEIR OWN centre (04/12, user: "walk top của mechanic đi vài bước cái chân bị lệch hẳn qua bên trái"):
        # the back-view chest centre sits off the legs (backpack), so flipping about it moved frames 4-7 legs ~20 px left
        ys, xs = np.nonzero(src_[leg_row:, :, 3] > 0)
        lx = float(xs.mean()) if len(xs) else cs
        m = np.roll(src_[:, ::-1], int(round(lx + (cd - cs) - (CW - 1 - lx))), 1)
        new = dst.copy()
        new[leg_row:] = m[leg_row:]
        for i in range(blend):
            y = leg_row - blend + i
            t = (i + 1) / float(blend + 1)
            a = dst[y].astype(np.float32) * (1 - t) + m[y].astype(np.float32) * t
            new[y] = np.where((dst[y, :, 3:4] > 0) | (m[y, :, 3:4] > 0), a, 0).astype(np.uint8)
        out[f] = new
    return out


VERSION_SET = {("mechanic", "whole", "d0"): 2, ("mechanic", "whole", "d4"): 2, ("mechanic", "whole", "d7"): 2}  # MALE_WALK_SET pictures: (class, kind, group) -> "-n" suffix of a redraw
NECK_DY = {"mechanic": {}, "archer": {}}  # by eye on the neck strips (02/12)
NECK_DX = {"mechanic": {}, "archer": {}}
ANG_RANGE = 45
CACHE = os.path.join("D:/temp" if os.path.isdir("D:/temp") else HERE, "male-v62-anims-cache%s%s.pkl" % ("-" + os.environ["MALE_WALK_SET"] if os.environ.get("MALE_WALK_SET") else "", "-atk" + os.environ["MALE_ATTACK_SET"] if os.environ.get("MALE_ATTACK_SET") else ""))


# anim -> (art folder, picture prefix, weapon on its own layer with per-frame grips). Attack (02/12): the weapon stays IN the body layer
# (ChatGPT draws the cannon pointing at the camera / the bow bent with the arrow nocked: a rotated side-view art cannot show that), so
# the attack frames have no grips and the game draws no weapon layer there (HeroLayeredView.PlaceWeapon: no grip -> hidden).
ANIMS = {"walk": ("walk/src", "v62walk", True), "attack": ("attack/src", "v62atk", False)}
# V6.4 walk (03/12, user: "mày lấy cái hình mẫu ở nhánh unity kêu nó vẽ tay chân chuyển động theo nhưng giữ nguyên nhân vật hiện tại"):
# MALE_WALK_SET=v64 reads walk-v64/src/v64walk-<tag>-{whole,hl}-d<d>.png. The pictures have NO weapon, so this tool writes no walk grips
# / hand layer; Tools/male-v64-walk-grips.py puts the weapon on the tracked fist afterwards. MALE_ONLY=<class>, MALE_ANIMS=walk limit
# the install (other agents' classes / the attack stay untouched).
WALK_SET = os.environ.get("MALE_WALK_SET", "")
if WALK_SET:
    ANIMS["walk"] = ("walk-%s/src" % WALK_SET, "%swalk" % WALK_SET, False)
# V6.4 attack (03/12, user on the Archer: "attack của archer cho nó đứng dạng chân ra kéo cung đi đứng thẳng trông chán quá"):
# MALE_ATTACK_SET=v64 reads attack-v64/src/v64atk-<tag>-{whole,hl}-d<d>.png (one row of 8 frames per dir, bow drawn IN the body as the
# V6.2 attack: no grips). Redraws: VERSION_ATK_SET (class, kind, group) -> "-n". Run with MALE_ONLY=archer MALE_ANIMS=attack.
ATTACK_SET = os.environ.get("MALE_ATTACK_SET", "")
VERSION_ATK_SET = {}
NECK_ATK_SET = {"archer": {}}  # {cls: {d: (dx, dy)}} V6.4 attack head offsets chosen BY EYE on the neck strips
if ATTACK_SET:
    # 03/12 (user): the bow is SPLIT from the body for the V6.4 attack (bow tiers must show while shooting): the headless pictures have no
    # bow, the bow is the weapon layer gripped on the LEFT fist per frame (grips() with anim="attack"), like the walk.
    ANIMS["attack"] = ("attack-%s/src" % ATTACK_SET, "%satk" % ATTACK_SET, True)
# V6.4 attack bow grips: wide search around the idle grip (the bow is raised to aim), wide angle window, no median clamp (the pose moves);
# per-frame overrides read BY EYE on the proof grid {(d, f): (x, y, angle)} (detectors mis-pick, Sổ lỗi 03/12 Warrior walk)
ATK_NEAR_PX, ATK_ANG_RANGE = 170, 100
ATK_GRIP_FIX = {"archer": {}}
# frames drawn at (near) full draw use the "drawn" bow art (string pulled to the nock) = weapons[] view + DRAWN_VIEW when class.json has it
# (prompt: string pulled only on F3-F5, straight on F1-F2 / F6-F8); without that art the rest bow is drawn there
DRAWN_FRAMES, DRAWN_VIEW = {2, 3, 4}, 2


def src(cls, kind, g, anim="walk"):
    folder, prefix, _ = ANIMS[anim]
    n = VERSION.get((cls, kind, g) if anim == "walk" else (cls, anim, kind, g))
    if anim == "walk" and WALK_SET:
        n = VERSION_SET.get((cls, kind, g))
    if anim == "attack" and ATTACK_SET:
        n = VERSION_ATK_SET.get((cls, kind, g))
    return os.path.join(M._src(cls, folder), "%s-%s-%s-%s%s.png" % (prefix, TAG[cls], kind, g, "-%d" % n if n else ""))


def _paste(r, x0, y0):
    cell = np.zeros((CH, CW, 4), np.uint8)
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(CH, y0 + r.shape[0]), min(CW, x0 + r.shape[1])
    if ys1 > ys0 and xs1 > xs0:
        cell[ys0:ys1, xs0:xs1] = r[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return cell


def place_body(fig, k, cx_target):
    r = C.resize(fig, k)
    y0 = SOLE - r.shape[0] + 1
    x0 = CW // 2 - r.shape[1] // 2
    tmp = _paste(r, x0, y0)
    x0 += int(round(cx_target - WK2.chest_cx(tmp)))
    return _paste(r, x0, y0), (x0, y0, r.shape[1], r.shape[0])


def weapon_of(cls, P):
    c, styles, necks, weap = P
    return weap[cls]


IDLE_CACHE = os.path.join("D:/temp" if os.path.isdir("D:/temp") else HERE, "male-v62-anims-idle-cache.pkl")


def idle_data():
    """(c, styles, necks, weap) of the installed idle skins, cached on its own: A.prepare() keys its cache on EVERY file under
    archer/trickster-v6, so each new walk / attack picture rebuilt the whole idle (~8 min)."""
    files = sorted(os.path.join(dp, f) for cls in TAG for dp, _, fs in os.walk(M._src(cls)) for f in fs
                   if "walk" not in dp and "attack" not in dp) + [A.__file__, M.__file__]
    stamp = [(p, os.path.getmtime(p)) for p in files]
    if os.path.exists(IDLE_CACHE):
        with open(IDLE_CACHE, "rb") as fh:
            d = pickle.load(fh)
        if d["stamp"] == stamp:
            return d["v"]
    c, _, _, styles, necks, aweap = A.prepare()
    v = (c, styles, necks, {"archer": aweap, "mechanic": M.weapon_fits("mechanic", c)})
    with open(IDLE_CACHE, "wb") as fh:
        pickle.dump({"stamp": stamp, "v": v}, fh)
    return v


def prepare():
    """{cls: {...}} cached on D: (keyed by the walk pictures + this tool + the idle tools)."""
    files = sorted(os.path.join(dp, f) for cls in TAG for a in ("walk", "attack", ANIMS["walk"][0].split("/")[0], ANIMS["attack"][0].split("/")[0]) for dp, _, fs in os.walk(M._src(cls, a)) for f in fs)
    files += [__file__, A.__file__, M.__file__, WK2.__file__]
    stamp = [(p, os.path.getmtime(p)) for p in files]
    if os.path.exists(CACHE):
        with open(CACHE, "rb") as fh:
            d = pickle.load(fh)
        if d["stamp"] == stamp:
            return d["P"]
    c, styles, necks, weap = idle_data()
    out = {"c": c, "styles": styles, "necks": necks, "weap": weap}
    for anim in ANIMS:
        out[anim] = {cls: walk_cells(cls, c, weap[cls], anim) for cls in TAG}
    with open(CACHE, "wb") as fh:
        pickle.dump({"stamp": stamp, "P": out}, fh)
    return out


def body_top(img):
    """Top row of the clothes mass (collar / hood / scarf): first row whose non-skin opaque width is >= 45 % of the widest row, so thin
    things sticking up (quiver feathers, bottle caps, the neck stub) do not count (02/12: the Archer up-right quiver set the scale)."""
    m = (img[..., 3] > 128) & ~C.skin(img)
    w = m.sum(1)
    return int(np.nonzero(w >= 0.45 * w.max())[0].min())


def _sole_row(img):
    a = img[..., 3] > 128
    return int(np.nonzero(a.sum(1) > 25)[0].max())


def register_whole(wfig, body, k):
    """Whole frame in the cell by COLOUR on the body's px below its clothes top (02/12: the alpha IoU of warrior_v62_walk preferred a
    smaller whole figure because the weapon px outside the body enlarge the union): scale k*s, s 0.80-1.26, sole on the body's sole
    (+-4), x searched; error = mean colour difference over the body px (transparent whole px = 160)."""
    reg = np.zeros(body.shape[:2], bool)
    reg[body_top(body) + 10:] = True
    bm = (body[..., 3] > 128) & reg
    bm2 = bm[::2, ::2]
    brgb = body[::2, ::2, :3].astype(np.float32)
    bsole = _sole_row(body)
    bx = np.nonzero(bm.any(0))[0]
    bcx = (bx.min() + bx.max()) / 2.0
    best = None
    for s in np.arange(0.80, 1.261, 0.02):
        r = C.resize(wfig, k * s)
        rs = _sole_row(r)
        for dy in (-4, -2, 0, 2, 4):
            y0 = bsole - rs + dy
            for dx in range(-40, 41, 4):
                x0 = int(round(bcx - r.shape[1] / 2.0)) + dx
                c = _paste(r, x0, y0)[::2, ::2]
                e = np.abs(c[..., :3].astype(np.float32) - brgb).mean(-1)
                e = np.where(c[..., 3] > 128, np.minimum(e, 160.0), 160.0)[bm2].mean()
                if best is None or e < best[0]:
                    best = (e, s, x0, y0, r)
    e, s, x0, y0, r = best
    fine = best
    for ddy in (-1, 0, 1):
        for ddx in range(-3, 4):
            c = _paste(r, x0 + ddx, y0 + ddy)
            e2 = np.abs(c[..., :3].astype(np.float32) - body[..., :3].astype(np.float32)).mean(-1)
            e2 = np.where(c[..., 3] > 128, np.minimum(e2, 160.0), 160.0)[bm].mean()
            if e2 < fine[0] or fine is best:
                fine = (e2, s, x0 + ddx, y0 + ddy, r)
    e, s, x0, y0, r = fine
    return _paste(r, x0, y0), float(e), float(s)


def robust_collar(col, alt, tol=6):
    """02/12: collar_track (the head rides on it) jumped 15-25 px on single frames (the re-drawn hood / scarf matched a wrong place).
    alt = an independent per-frame vertical reading of the same body (Mechanic: top of the drawn neck stub, HL.neck_top; Archer: top of
    the scarf / clothes mass, body_top), shifted so its median equals the collar median (stub lengths differ between drawings). A frame
    whose collar dy is more than tol px from that reading takes the reading. dx: frames > tol px off the dir median take the median.
    Note: the passing frames (F3 / F7) really sit 12-25 px lower in ChatGPT's drawings (both readings agree): the head follows."""
    mx = float(np.median([c[0] for c in col]))
    off = float(np.median(alt)) - float(np.median([c[1] for c in col]))
    out = []
    for (cx, cy), a in zip(col, alt):
        if abs(cx - mx) > tol:
            cx = int(round(mx))
        if abs(cy - (a - off)) > tol:
            cy = int(round(a - off))
        out.append((cx, cy))
    return out


def _shift(img, dx):
    return M.shift(img, dx, 0)


def figures8(path):
    """The 8 frames of a one-row picture, left to right. Connected components first (C.key_figures); when a weapon / arrow joins two
    frames (02/12 attack sheets: 5-7 components), the keyed picture is cut into 8 strips at the emptiest column near each 1/8 line."""
    figs = C.key_figures(path)
    if len(figs) == FRAMES:
        return [f[0] for f in sorted(figs, key=lambda f: f[1])]
    W = int(max(x0 + f.shape[1] for f, cx, cy, x0, y0 in figs)) + 8
    Hh = int(max(y0 + f.shape[0] for f, cx, cy, x0, y0 in figs)) + 8
    canvas = np.zeros((Hh, W, 4), np.uint8)
    for f, cx, cy, x0, y0 in figs:
        sub = canvas[y0:y0 + f.shape[0], x0:x0 + f.shape[1]]
        m = f[..., 3] > sub[..., 3]
        sub[m] = f[m]
    colsum = (canvas[..., 3] > 60).sum(0)
    from PIL import Image as _I
    img_w = _I.open(path).size[0]
    cuts = [0]
    for k in range(1, FRAMES):
        c0 = int(k * img_w / FRAMES)
        lo, hi = max(1, c0 - 70), min(W - 1, c0 + 70)
        cuts.append(lo + int(np.argmin(colsum[lo:hi])) if hi > lo else c0)
    cuts.append(W)
    out = []
    for a, b in zip(cuts[:-1], cuts[1:]):
        strip = canvas[:, a:b]
        ys, xs = np.nonzero(strip[..., 3] > 60)
        out.append(strip[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy())
    print("  %s: %d components -> cut into 8 strips" % (os.path.basename(path), len(figs)))
    return out


def walk_cells(cls, c, weap, anim="walk"):
    """{d: {"body": [8], "whole": [8], "col": [(dx, dy)], "grip": [(x, y, ang, flip, err)], "k", "err"}} for the dirs drawn so far."""
    idle_b = c["cls"][cls]["bodies"]
    s, art, grip, fits = weap
    out = {}
    for g, nrows, dirs in GROUPS_OF.get(cls, GROUPS):
        wp, hp = src(cls, "whole", g, anim), src(cls, "hl", g, anim)
        if not (os.path.exists(wp) and os.path.exists(hp)):
            continue
        hrows = [figures8(hp)] if nrows == 1 else C.rows(C.key_figures(hp), nrows)
        wrows = [figures8(wp)] if nrows == 1 else C.rows(C.key_figures(wp), nrows)
        for r, d in dirs:
            hf, wf = hrows[r][:FRAMES], wrows[r][:FRAMES]
            ib = idle_b[d]
            idle_h = SOLE - body_top(ib) + 1
            k = idle_h / float(np.percentile([f.shape[0] - body_top(f) for f in hf], 75))
            cx = WK2.chest_cx(ib)
            bodies = [place_body(f, k, cx)[0] for f in hf]
            if anim == "attack":
                # feet planted: each frame centred on the idle FEET (the chest band holds the raised bow / cannon arm: d4 f0 slid
                # 40 px, 02/12)
                def feet_cx(img):
                    a = img[SOLE - 40:SOLE + 1, :, 3] > 128
                    xs = np.nonzero(a.any(0))[0]
                    return (xs.min() + xs.max()) / 2.0
                fx0 = feet_cx(ib)
                bodies = [_shift(b, int(round(fx0 - feet_cx(b)))) for b in bodies]
            # walk in place on the idle COLLAR (the chest band includes the swinging arms: 19 px off at Mechanic d0)
            cdx = int(round(np.median([WK2.collar_track(ib, b)[0][0] for b in bodies])))
            bodies = [_shift(b, -cdx) for b in bodies] if anim == "walk" else bodies
            if anim == "walk" and WALK_SET and d in LEG_MIRROR_SET.get(cls, {}):
                bodies = mirror_legs(bodies, LEG_MIRROR_SET[cls][d])
            e = {"body": bodies, "whole": [], "col": [], "err": [], "scale": [], "k": round(k, 3)}
            for b, w in zip(bodies, wf):
                wc, err, sc = register_whole(w, b, k)
                e["whole"].append(wc)
                e["err"].append(round(err, 1))
                e["scale"].append(round(sc, 2))
                e["col"].append(WK2.collar_track(ib, b)[0])
            if cls == "mechanic":
                n0 = HL.neck_top(ib, WK2.chest_cx(ib))
                alt = [HL.neck_top(b, n0[0])[1] - n0[1] for b in bodies]
            else:
                alt = [body_top(b) - body_top(ib) for b in bodies]
            e["alt"] = alt
            e["col"] = robust_collar(e["col"], alt)
            if anim == "attack":
                # feet planted, F8 = the idle pose (ChatGPT design): the weapon drawn in the body (cannon at the chest, bow arms) made
                # the collar track jump 30-70 px; every frame stays within 8 px of F8 (else F8)
                rx, ry = e["col"][-1]
                e["col"] = [(cx if abs(cx - rx) <= 8 else rx, cy if abs(cy - ry) <= 8 else ry) for cx, cy in e["col"]]
            e["grip"] = grips(e, fits[d], art, grip, anim, cls, d) if ANIMS[anim][2] else None
            out[d] = e
            print(cls, "d%d" % d, "k", e["k"], "whole err", e["err"], "scale", e["scale"], "collar", e["col"])
    return out

def grips(e, idle_fit, art, grip, anim="walk", cls=None, d=None):
    """Per-frame weapon pose on the whole frames near the idle grip carried by the collar track; robust per dir (walk). Attack (V6.4 bow
    layer): wide search / angle window, no clamp, ATK_GRIP_FIX overrides."""
    import female_baked_write as FW
    x0, y0, a0, flip, _ = idle_fit
    a = art[:, ::-1].copy() if flip else art
    gx = art.shape[1] - grip[0] if flip else grip[0]
    reads = []
    for (cdx, cdy), w in zip(e["col"], e["whole"]):
        rng, rad = (ATK_ANG_RANGE, ATK_NEAR_PX) if anim == "attack" else (ANG_RANGE, 45)
        x, y, ang, err = FW.weapon_fit(a, gx, grip[1], w, int(a0 - rng), int(a0 + rng), near=(x0 + cdx, y0 + cdy, rad))
        reads.append((x - cdx, y - cdy, ang, err))
    if anim == "attack":
        fix = ATK_GRIP_FIX.get(cls, {})
        return [(float(fix[(d, f)][0]), float(fix[(d, f)][1]), float(fix[(d, f)][2]), flip, -2.0) if (d, f) in fix
                else (float(r[0] + c[0]), float(r[1] + c[1]), float(r[2]), flip, float(r[3])) for f, (c, r) in enumerate(zip(e["col"], reads))]
    mx, my = np.median([r[0] for r in reads]), np.median([r[1] for r in reads])
    ma = np.median([r[2] for r in reads])
    out = []
    for (cdx, cdy), r in zip(e["col"], reads):
        x, y, ang, err = r
        if np.hypot(x - mx, y - my) > 25 or abs(ang - ma) > 25:
            x, y, ang, err = mx, my, ma, -1.0
        out.append((float(x + cdx), float(y + cdy), float(ang), flip, float(err)))
    return out


# MALE_WALK_SET per-frame head offsets (dx, dy) chosen BY EYE on the neck strips (03/12 V6.4 Mechanic: up-view backpack hides the hood,
# the neck stub showed ~10 px under the hair; down F3 passing frame collar 8 px lower than the head)
NECK_F_SET = {("mechanic", 4): {0: (0, 10), 1: (0, 10), 2: (0, 10), 4: (0, 6), 5: (0, 10), 7: (0, 10)},
              ("mechanic", 0): {3: (0, 8)}}


def neck_of(P, cls, d, f, anim="walk"):
    nx, ny = P["necks"][cls][d]
    cdx, cdy = P[anim][cls][d]["col"][f]
    fx, fy = NECK_F_SET.get((cls, d), {}).get(f, (0, 0)) if (anim == "walk" and WALK_SET) else (0, 0)
    if anim == "attack" and ATTACK_SET:  # V6.4 attack head fix per dir, by eye on archer-attack-neck.png (walk keeps NECK_DX / NECK_DY)
        fx, fy = NECK_ATK_SET.get(cls, {}).get(d, (0, 0))
    return nx + cdx + NECK_DX[cls].get(d, 0) + fx, ny + cdy + NECK_DY[cls].get(d, 0) + fy


def styles_of(P, cls):
    return A.archer_styles(P["styles"]) if cls == "archer" else P["styles"]


def collar_of(P, cls, body, d, neck):
    if cls == "archer":
        return np.zeros_like(body)
    return M2.collar_cell(body, M2.stubs_of(P["styles"], d), neck)


def weapon_layer(P, cls, d, f, anim="walk"):
    s, art, grip, fits = P["weap"][cls]
    x, y, ang, flip, _ = P[anim][cls][d]["grip"][f]
    tmp = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    return M.place_art(tmp, art, grip, x, y, ang, flip)


def behind(P, cls, d):
    return bool(P["c"]["cls"][cls]["behind"][d]) if "behind" in P["c"]["cls"][cls] else True


def compose(P, cls, d, f, style=None, anim="walk"):
    """One walk / attack cell as the game draws it: weapon behind < body < weapon front < fist < head < collar (attack: the weapon is
    part of the body, no weapon layer)."""
    e = P[anim][cls][d]
    body = e["body"][f]
    canvas = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    if e["grip"] is None:
        canvas.alpha_composite(Image.fromarray(body))
    else:
        wl = Image.fromarray(weapon_layer(P, cls, d, f, anim))
        beh = behind_flags(P, cls)[d]
        if beh:
            canvas.alpha_composite(wl)
        canvas.alpha_composite(Image.fromarray(body))
        if not beh:
            canvas.alpha_composite(wl)
            canvas.alpha_composite(Image.fromarray(M.fist(body, e["grip"][f][:2])))
    neck = neck_of(P, cls, d, f, anim)
    si = (A.STYLE if cls == "archer" else M.OWN_STYLE[cls]) if style is None else style
    h, _ = styles_of(P, cls)[si][d]
    canvas.alpha_composite(Image.fromarray(M.shift(h, neck[0] - NX, neck[1] - CHIN)))
    canvas.alpha_composite(Image.fromarray(collar_of(P, cls, body, d, neck)))
    return canvas


def behind_flags(P, cls):
    if cls == "archer":
        return P["c"]["cls"]["archer"]["behind"]
    if "mechBehind" not in P:
        s, art, grip, fits = P["weap"]["mechanic"]
        beh = {}
        for d in range(8):
            x, y, ang, flip, _ = fits[d]
            tmp = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
            wl = M.place_art(tmp, art, grip, x, y, ang, flip)
            beh[d] = M.behind_of(P["c"]["cls"]["mechanic"]["bodies"][d], P["c"]["cls"]["mechanic"]["whole"][d], wl)
        P["mechBehind"] = beh
    return P["mechBehind"]


def idle_compose(P, cls, d):
    c = P["c"]
    weap = P["weap"][cls]
    if cls == "archer":
        return A.compose(d, c, None, None, P["styles"], P["necks"], weap)
    c["cls"]["mechanic"]["behind"] = behind_flags(P, cls)
    return M2.compose_cls("mechanic", d, c, None, None, P["styles"], P["necks"], M.OWN_STYLE["mechanic"], weap)


# ---------------------------------------------------------------- proof
DIR_NAMES = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
BG = (214, 196, 160, 255)


def composite(P, cls, out_png, Y0=60, anim="walk"):
    """Rows = drawn dirs; per frame the whole ChatGPT frame | the layered game composite, half size."""
    dirs = sorted(P[anim][cls])
    cw, ch = CW // 2, (CH - Y0) // 2
    out = Image.new("RGBA", (cw * 2 * FRAMES, ch * len(dirs) + 14 * len(dirs)), BG)
    dr = ImageDraw.Draw(out)
    for r, d in enumerate(dirs):
        y = r * (ch + 14)
        dr.text((4, y), "%s d%d %s: whole | layered x 8 frames" % (cls, d, DIR_NAMES[d]), fill=(0, 0, 0, 255))
        for f in range(FRAMES):
            w = Image.fromarray(P[anim][cls][d]["whole"][f]).crop((0, Y0, CW, CH)).resize((cw, ch), Image.LANCZOS)
            l = compose(P, cls, d, f, anim=anim).crop((0, Y0, CW, CH)).resize((cw, ch), Image.LANCZOS)
            out.alpha_composite(w, (f * 2 * cw, y + 14))
            out.alpha_composite(l, ((f * 2 + 1) * cw, y + 14))
            dr.line([(f * 2 * cw, y + 14 + (SOLE - Y0) // 2), ((f * 2 + 2) * cw, y + 14 + (SOLE - Y0) // 2)], fill=(90, 60, 30, 255))
    out.save(out_png)
    print("wrote", out_png)


def neck_strips(P, cls, out_png, z=2, anim="walk"):
    """Per dir 2 rows (layered, whole): idle + 8 walk frames, crop round the neck point, 2x, red line = neck point row, grid 10 px."""
    dirs = sorted(P[anim][cls])
    cw, ch = 150, 125
    out = Image.new("RGBA", (cw * z * 9, (ch * z * 2 + 16) * len(dirs)), BG)
    dr = ImageDraw.Draw(out)
    for r, d in enumerate(dirs):
        y = r * (ch * z * 2 + 16)
        dr.text((4, y + 2), "%s d%d %s  (top: layered idle | walk f0-f7, bottom: approved whole idle | ChatGPT whole walk)" % (cls, d, DIR_NAMES[d]), fill=(0, 0, 0, 255))
        cells = [(idle_compose(P, cls, d), P["c"]["cls"][cls]["whole"][d], P["necks"][cls][d])]
        for f in range(FRAMES):
            cells.append((compose(P, cls, d, f, anim=anim), P[anim][cls][d]["whole"][f], neck_of(P, cls, d, f, anim)))
        ix, iy = P["necks"][cls][d]
        for i, (lay, whole, (nx, ny)) in enumerate(cells):
            box = (int(ix) - 75, int(iy) - 70, int(ix) + 75, int(iy) + 55)  # fixed box (idle neck): head drift vs the body shows
            for j, im in enumerate((lay, Image.fromarray(whole))):
                bg = Image.new("RGBA", (cw, ch), BG)
                bg.alpha_composite(im.crop(box))
                bg = bg.resize((cw * z, ch * z), Image.NEAREST)
                d2 = ImageDraw.Draw(bg)
                for gy in range(0, ch * z, 10 * z):
                    d2.line([(0, gy), (6, gy)], fill=(0, 0, 0, 255))
                d2.line([(0, 70 * z), (cw * z, 70 * z)], fill=(255, 0, 0, 120))
                d2.line([(0, int(ny - iy + 70) * z), (12, int(ny - iy + 70) * z)], fill=(0, 0, 255, 255), width=3)  # this frame's neck point
                out.paste(bg, (i * cw * z, y + 16 + j * ch * z))
    out.save(out_png)
    print("wrote", out_png)


def marker_px(img):
    """Px of the temporary BLUE leg marker (#0040FF) of the whole frames; the headless bodies (what the game draws) must have none."""
    r, g, b, a = (img[..., i].astype(int) for i in range(4))
    return int(((a > 128) & (b > 215) & (r < 70) & (g < 110)).sum())  # whole frames 700-3000 px; idle bodies 6-31 (gas bottle glints)


def report(P, cls, anim="walk"):
    for d, e in sorted(P[anim][cls].items()):
        print(cls, "d%d" % d, "blue marker px left in the game bodies:", [marker_px(b) for b in e["body"]])
        if e["grip"] is None:
            continue
        low = []
        for f in range(FRAMES):
            a = weapon_layer(P, cls, d, f, anim)[..., 3] > 128
            ys = np.nonzero(a.any(1))[0]
            low.append(int(SOLE - ys.max()) if len(ys) else None)
        print(cls, "d%d" % d, "grips", [(round(g[0]), round(g[1]), round(g[2]), round(g[4], 1)) for g in e["grip"]],
              "weapon bottom above sole", low)


def proof(out_dir, only=None):
    P = prepare()
    os.makedirs(out_dir, exist_ok=True)
    for anim in ANIMS:
        for cls in TAG:
            if only and cls != only or not P[anim][cls]:
                continue
            report(P, cls, anim)
            composite(P, cls, os.path.join(out_dir, "%s-%s-composite.png" % (cls, anim)), anim=anim)
            neck_strips(P, cls, os.path.join(out_dir, "%s-%s-neck.png" % (cls, anim)), anim=anim)


# ---------------------------------------------------------------- install
def install(root):
    res = os.path.join(root, "Assets/Resources")
    P = prepare()
    only, anims = os.environ.get("MALE_ONLY"), os.environ.get("MALE_ANIMS")
    for anim, cls in [(a, c) for a in ANIMS for c in TAG]:
        if only and cls != only or anims and anim not in anims.split(","):
            continue
        walk = P[anim][cls]
        if len(walk) < 8:
            print(cls, anim, "has only dirs", sorted(walk), "-> not installed")
            continue
        skin = os.path.join(res, "Data/classes/%s/test-skins/trickster-baked/" % cls)
        base = os.path.join(res, "Sprites/classes/%s/body/trickster-baked/" % cls)
        body = np.zeros((CH * 8, CW * FRAMES, 4), np.uint8)
        col, hand = np.zeros_like(body), np.zeros_like(body)
        heads, grips_ = [], []
        part = A.BOW[0] if cls == "archer" else M.WEAPON["mechanic"][0]
        beh = behind_flags(P, cls)
        with open(skin + "class.json", encoding="utf-8") as fh:
            drawn_ok = any(w.get("view") in (DRAWN_VIEW, DRAWN_VIEW + 1) for w in json.load(fh)["weapons"])
        for d in range(8):
            e = walk[d]
            for f in range(FRAMES):
                b = e["body"][f]
                neck = neck_of(P, cls, d, f, anim)
                sl = (slice(d * CH, (d + 1) * CH), slice(f * CW, (f + 1) * CW))
                body[sl] = b
                col[sl] = collar_of(P, cls, b, d, neck)
                heads.append({"anim": anim, "dir": d, "f": f, "x": round(float(neck[0]), 1), "y": round(float(neck[1]), 1), "w": 1, "angle": 0})
                if e["grip"] is not None:
                    x, y, ang, flip, _ = e["grip"][f]
                    if not beh[d]:
                        hand[sl] = M.fist(b, (x, y))
                    view = 1 if flip else 0
                    if anim == "attack" and ATTACK_SET and f in DRAWN_FRAMES and drawn_ok:
                        view += DRAWN_VIEW  # bow art at full draw (string pulled), same grip
                    grips_.append({"part": part, "anim": anim, "dir": d, "f": f, "x": round(x, 1), "y": round(y, 1), "angle": int(round(ang)),
                                   "behind": bool(beh[d]), "flip": False, "view": view})
        Image.fromarray(body).save(os.path.join(base, anim + ".png"))
        Image.fromarray(col).save(os.path.join(base, "collar/%s.png" % anim))
        Image.fromarray(hand).save(os.path.join(base, "hand/%s.png" % anim))
        with open(skin + "body.json", encoding="utf-8") as fh:
            bj = json.load(fh)
        bj["anims"] = [a for a in bj["anims"] if a["name"] != anim] + [{"name": anim, "frames": FRAMES}]
        bj["head"] = [h for h in bj["head"] if h["anim"] != anim] + heads
        with open(skin + "body.json", "w", encoding="utf-8") as fh:
            json.dump(bj, fh, indent=1)
        with open(skin + "class.json", encoding="utf-8") as fh:
            cj = json.load(fh)
        cj["grips"] = [g for g in cj["grips"] if g["anim"] != anim] + grips_
        with open(skin + "class.json", "w", encoding="utf-8") as fh:
            json.dump(cj, fh, indent=1)
        print("installed", cls, anim, "under", res)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "proof":
        proof(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
    elif cmd == "install":
        install(sys.argv[2])
    else:
        print(__doc__)
