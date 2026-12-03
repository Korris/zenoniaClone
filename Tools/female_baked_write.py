"""Install + check of the female `trickster-baked` skins (Tools/build-female-baked-skins.py fit / write / check, 01/12/2026).

Body: the class's "body" edit (hair tied short, no accessory) registered on its whole drawing; split at the neck cut like Mechanic /
Archer (Tools/class_baked_body.split: body below the cut + its own collar, collar overlay over the head's neck skin), except that the
overlay never covers hair of any shared female head (long front locks hang over the collar in front views too).
Heads: the SHARED female heads (Sprites/heroes/heads/female-v1, heads.json); every class wears all 3, its own lineup hairstyle first
(class.json hair[] style 0), the class accessory (accessory/<class>-acc.png, 8 cells, not dyed) rides every hairstyle (accSheet).
Weapons: staff (Wizard, Cleric) in the RIGHT hand, daggers (Assassin) right = weapon, left = offhand; grips at the painted fists (FISTS,
read on the `fit` grid and snapped to the fist colour), one size in every dir, drawn behind the body so the fist closes over the handle.
"""
import json
import os

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

import baked_hair_dye as dye
import class_baked_body as CB
import female_baked_figures as F
import female_baked_split as S

ROOT = F.ROOT
# FEMALE_RES = Resources folder written / read (v6: a BUILD COPY, never the repo while another agent mirrors from it)
RES = os.environ.get("FEMALE_RES", os.path.join(ROOT, "Assets/Resources"))
HEADS = "Sprites/heroes/heads/" + ("female-v6" if F.V6 else "female-v1")
DIR8 = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
OWN_STYLE = {"wizard": 3, "assassin": 1, "cleric": 2}  # Wizard: the new style (01/12), Twin Tails extra
# palettes.json indices: default hair colour (lineup 2) and own eye colour of each class
HAIR_COLOR = {"wizard": 6, "assassin": 7, "cleric": 2}
EYE_COLOR = {"wizard": 6, "assassin": 10, "cleric": 11}

# (right fist, left fist, hidden hands) per dir on the body cells, read on the `fit` grid; filled after the art exists
FISTS = {
    # fist blobs of the body cells (skin blobs in rows 250-345, scratch fists.py), R / L by the dir's facing; hidden = estimate
    "wizard": {0: ((120, 325), (278, 335), ""), 1: ((133, 330), (269, 325), ""), 2: ((179, 334), (233, 325), "L"),
               3: ((276, 336), (150, 330), "L"), 4: ((269, 336), (111, 337), ""), 5: ((262, 330), (137, 333), "R"),
               6: ((178, 326), (238, 333), "R"), 7: ((142, 331), (276, 333), "")},
    "assassin": {0: ((123, 323), (293, 322), ""), 1: ((121, 324), (263, 315), ""), 2: ((164, 325), (227, 315), "L"),
                 3: ((279, 325), (157, 323), ""), 4: ((280, 326), (117, 326), ""), 5: ((242, 323), (118, 324), "R"),
                 6: ((205, 325), (259, 323), "R"), 7: ((138, 325), (302, 322), "")},
    "cleric": {0: ((113, 315), (271, 323), ""), 1: ((142, 320), (280, 318), ""), 2: ((162, 324), (220, 314), "L"),
               3: ((269, 330), (150, 326), "L"), 4: ((261, 324), (122, 326), ""), 5: ((255, 326), (149, 326), "R"),
               6: ((175, 322), (235, 323), "R"), 7: ((134, 320), (265, 324), "")},
}

# the ref faces DOWN-RIGHT (user 03/12): head down-right over the body; other dirs = that carry turned with the facing (Tools/female-staff-carry-pose.py)
STAFF_CARRY_ANGLE = {0: -135, 1: 120, 2: 110, 3: 105, 4: 115, 5: -105, 6: -110, 7: -120}  # ChatGPT review V3 (03/12)  # clockwise from upright (head up)
STAFF_CARRY_FRONT = {1: 13, 2: 13}  # dir -> half band (px) cleared around the grip in the "-front" art

ITEMS = {
    # staff in the RIGHT fist, nearly upright (lineup 2: top above the head, foot by the ankle), always behind the body so the painted
    # fist closes over the shaft (drawn in front, the tall staff crossed the face in the side views); side views lean it 12 deg forward
    # 03/12 (user, ref docs/reference/staff-carry-across-body-reference.png = DOWN-RIGHT facing): staff carried low across the body,
    # head down-forward, butt up behind the shoulder; every dir turns that carry with the facing (STAFF_CARRY_ANGLE). Down-right / right
    # (right hand near): drawn over the body with a band of the shaft cleared under the painted fist ("-front"); other dirs behind.
    "wizard": [dict(part="weapon", src="staff.png", name="staff", length=380, grip=0.55, hand="R",
                    angle=STAFF_CARRY_ANGLE, front=STAFF_CARRY_FRONT)],
    "cleric": [dict(part="weapon", src="staff.png", name="staff", length=380, grip=0.55, hand="R",
                    angle=STAFF_CARRY_ANGLE, front=STAFF_CARRY_FRONT)],
    "assassin": [dict(part="weapon", src="dagger.png", name="dagger", length=140, grip=0.82, hand="R",
                      angle={0: -140, 1: -150, 2: 160, 3: 150, 4: 140, 5: 150, 6: -160, 7: -150}, front={2: 12}),
                 dict(part="offhand", src="dagger.png", name="dagger-off", length=140, grip=0.82, hand="L",
                      angle={0: 140, 1: 150, 2: 160, 3: -150, 4: -140, 5: -150, 6: -160, 7: 150}, front={6: 12}, mirror=True)],
}


# v6 (01/12): weaponless body edits + one weapon picture per class (weapon/<src>, drawn upright); every dir's grip / angle is found by
# registering the weapon art on the approved WHOLE drawing (weapon_fit), length = the median best length over the dirs
ITEMS_V6 = {
    "wizard": [dict(part="weapon", src="staff.png", name="staff", length=330, grip=0.55, hand="R", amin=-45, amax=45, front={})],
    "cleric": [dict(part="weapon", src="staff.png", name="staff", length=330, grip=0.55, hand="R", amin=-45, amax=45, front={})],
    "assassin": [dict(part="weapon", src="dagger.png", name="dagger", length=130, grip=0.80, hand="R", amin=-180, amax=180, front={}),
                 dict(part="offhand", src="dagger.png", name="dagger-off", length=130, grip=0.80, hand="L", amin=-180, amax=180,
                      front={})],
}


def weapon_fit(art, gx, gy, whole, amin, amax, near=None, exclude=None):
    """(x, y, angle, err) of the weapon art (grip gx, gy) best matching the whole drawing cell: angle clockwise from upright as
    HeroLayeredView; score = mean RGB difference (capped) of the art's px over the whole + 150 x the share of art px off the drawing.
    near = (x, y, r): the grip only within r px of it; exclude = bool mask of the cell already taken (the other dagger)."""
    ys, xs = np.nonzero(art[..., 3] > 160)
    rng = np.random.default_rng(1)
    pick = rng.choice(len(ys), size=min(500, len(ys)), replace=False)
    py, px = ys[pick].astype(np.float32) - gy, xs[pick].astype(np.float32) - gx
    col = art[ys[pick], xs[pick], :3].astype(np.float32)
    H, W = whole.shape[:2]
    wrgb = whole[..., :3].astype(np.float32)
    wa = whole[..., 3] > 128
    if exclude is not None:
        wa = wa & ~exclude
    def score(x, y, ang):
        t = np.deg2rad(ang)
        c, s = np.cos(t), np.sin(t)
        # clockwise rotation in image coords (y down)
        rx = px[None] * c - py[None] * s
        ry = px[None] * s + py[None] * c
        X = np.rint(x[:, None] + rx).astype(int)
        Y = np.rint(y[:, None] + ry).astype(int)
        ok = (X >= 0) & (X < W) & (Y >= 0) & (Y < H)
        Xc, Yc = np.clip(X, 0, W - 1), np.clip(Y, 0, H - 1)
        on = ok & wa[Yc, Xc]
        d = np.minimum(np.abs(wrgb[Yc, Xc] - col[None]).sum(-1), 200.0)
        return np.where(on, d, 200.0).mean(1)
    gxs, gys = np.meshgrid(np.arange(0, W, 6), np.arange(60, H - 10, 6))
    gxs, gys = gxs.ravel().astype(np.float32), gys.ravel().astype(np.float32)
    if near is not None:
        m = (gxs - near[0]) ** 2 + (gys - near[1]) ** 2 <= near[2] ** 2
        gxs, gys = gxs[m], gys[m]
    best = None
    for ang in range(amin, amax + 1, 5):
        sc = score(gxs, gys, ang)
        i = int(np.argmin(sc))
        if best is None or sc[i] < best[0]:
            best = (float(sc[i]), float(gxs[i]), float(gys[i]), ang)
    e, x0, y0, a0 = best
    for ang in np.arange(a0 - 5, a0 + 5.1, 1.0):
        fx, fy = np.meshgrid(np.arange(x0 - 6, x0 + 7, 1.0), np.arange(y0 - 6, y0 + 7, 1.0))
        fx, fy = fx.ravel().astype(np.float32), fy.ravel().astype(np.float32)
        sc = score(fx, fy, ang)
        i = int(np.argmin(sc))
        if sc[i] < best[0]:
            best = (float(sc[i]), float(fx[i]), float(fy[i]), float(ang))
    return best[1], best[2], best[3], best[0]


def _json(rel):
    with open(os.path.join(RES, rel + ".json"), encoding="utf-8") as fh:
        return json.load(fh)


def _png(rel):
    p = os.path.join(RES, rel + ".png")
    return np.array(Image.open(p).convert("RGBA")) if os.path.exists(p) else None


def strip_cell(a, d, cw, ch):
    return a[:, d * cw:(d + 1) * cw] if a.shape[1] >= 8 * cw else a[d * ch:(d + 1) * ch]


def heads_union(d, cw, ch):
    """(alpha, hair) unions over the shared female heads, dir d."""
    hj = _json(HEADS + "/heads")
    alpha = np.zeros((ch, cw), bool)
    hair = np.zeros((ch, cw), bool)
    for st in hj["styles"]:
        h = strip_cell(_png(st["sheet"]), d, cw, ch)
        m = strip_cell(_png(st["mask"]), d, cw, ch)
        alpha |= h[..., 3] > 40
        hair |= (m[..., 0] > 128) & (h[..., 3] > 40)
    return alpha, hair


def body_cells(cls):
    """Body cells, each shifted sideways so its neck sits on the shared neck point x (heads.json neck[d][0]; the shared heads are centred
    there too, Tools/female_baked_split.head_cells): any hairstyle on any class body is straight over the neck (01/12)."""
    whole, infos = F.class_cells(cls, "whole")
    body, errs = S.edit_cells(cls, "body", whole, infos)
    frame = F.male_frame()
    for d in range(8):
        # the body drawing's own (bun) head, measured like the shared heads; v6: the whole drawing's (same roll as the class's head)
        nx = S.anchor_x(whole[d] if F.V6 else body[d], frame["cut"][d], d)
        r = int(round(frame["neck"][d][0] - nx)) if nx is not None else 0
        body[d] = np.roll(body[d], r, 1)
        if F.V6 and d in BODY_WARP_V6.get(cls, {}):
            import female_v6_body_landmarks as L
            src, dst = BODY_WARP_V6[cls][d]
            body[d] = L.warp(body[d], src, dst)
        WHOLE_ROLLED[(cls, d)] = np.roll(whole[d], r, 1)
        BODY_ROLLED[(cls, d)] = body[d]
    return body, errs


WHOLE_ROLLED = {}  # (cls, dir) -> the whole drawing cell moved like the body (weapon_fit works in the body's frame)


def fit(cls, out_png):
    cells, errs = body_cells(cls)
    print(cls, "body register err", [round(e, 1) for e in errs])
    cw, ch = cells[0].shape[1], cells[0].shape[0]
    y0, y1 = 220, 420
    im = Image.new("RGB", (cw * 8 * 2, (y1 - y0) * 2), (90, 90, 90))
    for i, c in enumerate(cells):
        part = Image.fromarray(c[y0:y1]).resize((cw * 2, (y1 - y0) * 2), Image.NEAREST)
        im.paste(part, (i * cw * 2, 0), part)
    d = ImageDraw.Draw(im)
    for i in range(8):
        for x in range(0, cw, 25):
            d.line([(i * cw * 2 + x * 2, 0), (i * cw * 2 + x * 2, im.height)], fill=(0, 255, 255) if x % 100 == 0 else (60, 60, 60))
        d.text((i * cw * 2 + 4, 4), "%d %s" % (i, DIR8[i]), fill=(255, 255, 0))
    for y in range(y0, y1, 25):
        d.line([(0, (y - y0) * 2), (im.width, (y - y0) * 2)], fill=(0, 255, 255) if y % 100 == 0 else (60, 60, 60))
        d.text((2, (y - y0) * 2 + 2), str(y), fill=(255, 255, 255))
    im.save(out_png)
    print("wrote", out_png)


def fist_px(cell):
    """Skin px (a bare fist) of a body cell."""
    return F.skin(cell)


def fists(cls, cells):
    out = {}
    for d in range(8):
        r, l, hidden = FISTS[cls][d]
        sk = fist_px(cells[d])
        res = []
        for hand, (x, y) in (("R", r), ("L", l)):
            if hand in hidden:
                res.append((x, y))
                continue
            yy, xx = np.ogrid[:sk.shape[0], :sk.shape[1]]
            m = sk & ((xx - x) ** 2 + (yy - y) ** 2 <= 16 ** 2)
            if m.sum() > 25:
                cy, cx = ndimage.center_of_mass(m)
                res.append((round(float(cx), 1), round(float(cy), 1)))
            else:
                res.append((x, y))
        out[d] = tuple(res)
    return out


def item_art(cls, it):
    p = os.path.join(F.art_dir(cls, "weapon"), it["src"])
    if F.V6:
        f = F.figures(p, 1)[0]
        a = F.resize(f, it["length"] / float(f.shape[0]))
    else:
        import trickster_class_idle_fit as tfit
        f = tfit.figures(p, 1)[0]
        a = tfit.resize(f, it["length"] / float(f.shape[0]))
    rgb = a[..., :3].astype(np.int32)
    tint = (np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1] > 25) & (a[..., 3] < 250)
    rgb[..., 1] = np.where(tint, np.minimum(rgb[..., 0], rgb[..., 2]), rgb[..., 1])
    a = a.copy()
    a[..., :3] = rgb.astype(np.uint8)
    if it.get("mirror"):
        a = a[:, ::-1].copy()
    gy = it["grip"] * a.shape[0]
    xs = np.where(a[int(gy), :, 3] > 128)[0]
    return a, ((xs.min() + xs.max()) / 2.0 if len(xs) else a.shape[1] / 2.0, gy)


def fists_v6(body, cut):
    """Bare fists of a weaponless v6 body cell, left to right: compact skin blobs (120-1600 px, under 60 px each way) between the chin
    and the hips."""
    sk = F.skin(body)
    sk[:cut + 35] = False
    sk[cut + 200:] = False
    lab, n = ndimage.label(sk)
    out = []
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        h, w = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
        m = (lab[sl] == i).sum()
        if 120 <= m <= 1600 and h < 60 and w < 60:
            cy, cx = ndimage.center_of_mass(lab == i)
            out.append((float(cx), float(cy)))
    return sorted(out)


BODY_ROLLED = {}
SOLE_MAX = 496  # the staff butt never ends below the sole line (01/12, user: Cleric staff tip poking out under the shoes, left dirs)


def butt_slide(fit, x, y, ang):
    """(x, y) grip moved UP along the staff's own axis until its lowest art px is at or above SOLE_MAX: the staff slides through the
    fist (straight shaft, fist painted on the body over it), angle as matched on the drawing. (A tilt clamp swung staves up to 40 deg.)"""
    a, gx, gy, _ = fit
    ys, xs = np.nonzero(a[..., 3] > 128)
    px, py = xs - gx, ys - gy
    r = np.deg2rad(ang)
    low = y + (px * np.sin(r) + py * np.cos(r)).max()
    over = low - SOLE_MAX
    if over <= 0:
        return x, y
    c = np.cos(r)  # axis "down" in the cell = (-sin, cos) for the clockwise rotation used by place(): move by `over` vertically
    t = over / max(c, 0.2)
    return x - (-np.sin(r)) * t, y - c * t


# per-class per-dir HEAD offset (dx, dy) on that class's body (body.json head[]; shared heads + shared neck point untouched), read on
# 4x crops whole vs layered (Tools/female_baked_body_offset.py explains why): Cleric left (d6) body edit sits ~14 px higher than the whole
# idle at the collar, chin rested on the collar (01/12, user: "Cleric idle left: head sunk into the body")
HEAD_OFFSET_V6 = {"wizard": {6: (0, -4)},  # V6.1: Cleric neck ~15-20 % shorter (head 2 px lower on her body, front / side dirs)
                  "cleric": {0: (0, 2), 1: (0, 2), 2: (0, 2), 6: (0, 2), 7: (0, 2)}}
# per-class per-dir vertical BODY warp (src rows -> dst rows, female_v6_body_landmarks.warp; body top = cut - 6, belt line, sole): ChatGPT
# drew the left4 / right3 body edits at other torso proportions (01/12, user: "Cleric idle LEFT: the shoulders sit higher than idle
# RIGHT"); rows read on 2x crops: Cleric left belt 287 vs 304-313 elsewhere, Assassin right (redrawn figure) belt 322 vs 333
BODY_WARP_V6 = {"assassin": {2: ([253, 322, 498], [256, 333, 498])}}

DAGGER_LEN = 125      # px tip -> pommel in the cell
DAGGER_OUT = 25       # deg the blade leans out from straight down
DAGGER_BAND = 11      # px of the hilt cleared in the "-front" art (the fist shows there)
# per dir: which hand's dagger is drawn IN FRONT of the body (fist over the hilt); the other behind. Facing right (d1, d2) = right hand
# near, facing left (d6, d7) = left hand near; down: both hands beside the body, both in front; back views: both behind
DAGGER_FRONT = {0: ("weapon", "offhand"), 1: ("weapon",), 2: ("weapon",), 3: (), 4: (), 5: (), 6: ("offhand",), 7: ("offhand",)}


def daggers_forward_v6(cls, wrel, items):
    """Assassin v6 FORWARD grip (01/12, user): blade down and a little out, hilt in the fist, blade + hilt visible in every dir. Grip = the
    fist found on the weaponless body; angle = 180 deg (tip down) +- DAGGER_OUT away from the body centre (profiles: forward)."""
    weapons, grips = [], []
    arts = {}
    for it in items:
        it = dict(it, length=DAGGER_LEN)
        a, (gx, gy) = item_art(cls, it)
        Image.fromarray(a).save(os.path.join(RES, wrel, it["name"] + ".png"))
        fr_ = a.copy()
        fr_[max(0, int(gy - DAGGER_BAND)):int(gy + DAGGER_BAND)] = 0
        Image.fromarray(fr_).save(os.path.join(RES, wrel, it["name"] + "-front.png"))
        weapons.append({"part": it["part"], "sheet": wrel + it["name"], "gx": round(gx, 1), "gy": round(gy, 1), "overHand": False, "view": 0})
        weapons.append({"part": it["part"], "sheet": wrel + it["name"] + "-front", "gx": round(gx, 1), "gy": round(gy, 1),
                        "overHand": False, "view": 1})
        arts[it["part"]] = (a, gx, gy)
    cut = F.male_frame()["cut"]
    for d in range(8):
        body = BODY_ROLLED[(cls, d)]
        fl = fists_v6(body, cut[d])
        a = body[..., 3] > 128
        cx = float(np.nonzero(a[cut[d] + 40:cut[d] + 200].any(0))[0].mean())
        right_on_screen_right = d in (2, 3, 4, 5)
        if len(fl) >= 2:
            pos = {"weapon": fl[-1] if right_on_screen_right else fl[0], "offhand": fl[0] if right_on_screen_right else fl[-1]}
        else:  # profile: one fist visible (the near hand); the far hand a little behind it
            f0 = fl[0] if fl else (cx, cut[d] + 120.0)
            near = "weapon" if d in (1, 2, 3) else "offhand"
            far = "offhand" if near == "weapon" else "weapon"
            back = -1 if d in (1, 2, 3) else 1  # facing right: behind = screen left
            pos = {near: f0, far: (f0[0] + back * 14, f0[1] - 4)}
        for part in ("weapon", "offhand"):
            x, y = pos[part]
            if d == 2:
                side = 1
            elif d == 6:
                side = -1
            else:
                side = 1 if x >= cx else -1
            ang = side * (180 - DAGGER_OUT)
            front = part in DAGGER_FRONT[d]
            grips.append({"part": part, "anim": "idle", "dir": d, "f": 0, "x": round(x, 1), "y": round(y, 1), "angle": float(ang),
                          "behind": not front, "flip": False, "view": 1 if front else 0})
            print("  %s d%d %s fist (%.0f, %.0f) angle %d %s" % (cls, d, part, x, y, ang, "front" if front else "behind"))
    return weapons, grips


def _proj(fit, ang):
    """(min, max) of the art's rows relative to the grip after the clockwise rotation `ang`."""
    a, gx, gy, _ = fit
    ys, xs = np.nonzero(a[..., 3] > 128)
    r = np.deg2rad(ang)
    p = (xs - gx) * np.sin(r) + (ys - gy) * np.cos(r)
    return float(p.min()), float(p.max())


def staff_v6(cls, wrel, it, fit0, whole, cut, weapons, head_tol=15):
    """Staff (Wizard / Cleric) per dir (01/12, user: butt never below the sole AND the staff head at most ~15 px above the approved whole
    idle's): 1) match the art on each whole drawing (weapon_fit near the fist) -> head top row H_d, angle; 2) ONE shorter length for every
    dir so that, with the head top kept at H_d, the butt ends at or above SOLE_MAX in all dirs; 3) per dir the grip slides along the staff's
    axis so the head top = H_d (then butt_slide as a last guard, which may lift the head a little)."""
    fits, hd = [], []
    for d in range(8):
        fl = fists_v6(BODY_ROLLED[(cls, d)], cut[d])
        right_first = d in (3, 4, 5, 2)
        rf = (fl[-1] if right_first else fl[0]) if fl else None
        a, gx, gy, _ = fit0
        x, y, ang, e = weapon_fit(a, gx, gy, whole[d], it["amin"], it["amax"])
        if d in STAFF_FRONT.get(cls, ()) and staff_in_front(cls, d, fit0, (x, y, ang), whole[d], cut[d])[1] is None and fl:
            # forced-front dir whose match missed the holding hand: match again near the fists (the drawn front staff is at a fist)
            cands = [weapon_fit(a, gx, gy, whole[d], it["amin"], it["amax"], near=(f[0], f[1], 30)) for f in fl]
            x, y, ang, e = min(cands, key=lambda q: q[3])  # no fist constraint: the fists of the body edit
        # are not the hand that holds the staff in profile dirs (01/12: staff placed at the wrong hand in d2 / d6 / d7)
        lo, hi = _proj(fit0, ang)
        fits.append((x, y, ang, e))
        hd.append((y + lo, y + hi))  # head top row, butt row (full-length art as matched)
    # length from the dirs where the staff is clearly visible (front / side; back-view matches are weak: the head hides behind the hair)
    ratio = min(1.0, min((SOLE_MAX - hd[d][0]) / float(hd[d][1] - hd[d][0]) for d in (0, 1, 2, 6, 7) if hd[d][1] > hd[d][0]))
    ratio = max(ratio, 0.75)
    # back views: the matched head row is unreliable (head behind the hair, 01/12: Wizard up-left 106 px off) -> the front dirs' median
    top_front = float(np.median([hd[d][0] for d in (0, 1, 2, 6, 7)]))
    hd = [(top_front, b) if d in (3, 4, 5) else (t, b) for d, (t, b) in enumerate(hd)]
    it2 = dict(it, length=fit0[3]["length"] * ratio)
    a2, (gx2, gy2) = item_art(cls, it2)
    Image.fromarray(a2).save(os.path.join(RES, wrel, it["name"] + ".png"))
    weapons = [{"part": it["part"], "sheet": wrel + it["name"], "gx": round(gx2, 1), "gy": round(gy2, 1), "overHand": False, "view": 0}]
    fit2 = (a2, gx2, gy2, it2)
    grips = []
    for d, ((x, y, ang, e), (top, butt)) in enumerate(zip(fits, hd)):
        lo, hi = _proj(fit2, ang)
        r = np.deg2rad(ang)
        c = max(np.cos(r), 0.2)
        t = ((y + lo) - top) / c  # > 0: head lower than the drawing's -> slide up along the axis
        x2, y2 = x + np.sin(r) * t, y - np.cos(r) * t
        x2, y2 = butt_slide(fit2, x2, y2, ang)
        lo2, hi2 = _proj(fit2, ang)
        front, fist = staff_in_front(cls, d, fit0, (x, y, ang), whole[d], cut[d])
        front = front or d in STAFF_FRONT.get(cls, ())
        view = 0
        if front:
            hold = holding_fist(BODY_ROLLED[(cls, d)], cut[d], fit2, (x2, y2, ang))
            if hold is not None:
                # shaft moved sideways (perpendicular to its axis) through the fist of THIS body cell (01/12: Cleric d6 body edit fist 12 px
                # left of the whole idle's -> the staff floated beside it); the head row stays (sideways move only)
                px_ = (hold[0] - x2) * np.cos(r) + (hold[1] - y2) * np.sin(r)
                x2, y2 = x2 + px_ * np.cos(r), y2 + px_ * np.sin(r)
                fist = hold
        if front and fist is not None:
            # own "-front" art per dir: the band of the shaft under THIS dir's fist cleared (the grip slid along the axis, so the fist sits
            # at a different point of the shaft in each dir), drawn over the body; the painted fist shows through the gap
            dx, dy = fist[0] - x2, fist[1] - y2
            ay = -dx * np.sin(r) + dy * np.cos(r) + gy2
            fa = a2.copy()
            if HOLD_MASK[0] is not None and hold is not None:
                # only the staff px that land ON the fist are cleared (a full-width band left a gap under a small profile fist, 01/12)
                yy_, xx_ = np.nonzero(fa[..., 3] > 0)
                cx_ = np.rint(x2 + (xx_ - gx2) * np.cos(r) - (yy_ - gy2) * np.sin(r)).astype(int)
                cy_ = np.rint(y2 + (xx_ - gx2) * np.sin(r) + (yy_ - gy2) * np.cos(r)).astype(int)
                okk = (cx_ >= 0) & (cx_ < 406) & (cy_ >= 0) & (cy_ < 510)
                hit = np.zeros(len(yy_), bool)
                # the fist's bounding box (+3 px): skin alone misses the fist's outline / shading px, the shaft then still covered the fist
                fy_, fx_ = np.nonzero(HOLD_MASK[0])
                box = np.zeros_like(HOLD_MASK[0])
                box[max(0, fy_.min() - 3):fy_.max() + 4, max(0, fx_.min() - 3):fx_.max() + 4] = True
                hit[okk] = box[cy_[okk], cx_[okk]]
                fa[yy_[hit], xx_[hit]] = 0
            else:
                fa[max(0, int(ay - STAFF_BAND)):int(ay + STAFF_BAND)] = 0
            view = 10 + d
            nm = "%s-front-d%d" % (it["name"], d)
            Image.fromarray(fa).save(os.path.join(RES, wrel, nm + ".png"))
            weapons.append({"part": it["part"], "sheet": wrel + nm, "gx": round(gx2, 1), "gy": round(gy2, 1), "overHand": False, "view": view})
        print("  %s d%d staff len x%.2f grip (%.0f, %.0f) angle %.0f head %+.0f vs drawing, butt %.0f (sole %d) %s"
              % (cls, d, ratio, x2, y2, ang, (y2 + lo2) - top, y2 + hi2, SOLE_MAX, "FRONT" if view else "behind"))
        grips.append({"part": it["part"], "anim": "idle", "dir": d, "f": 0, "x": round(float(x2), 1), "y": round(float(y2), 1),
                      "angle": round(float(ang), 1), "behind": not view, "flip": False, "view": view})
    return weapons, grips


STAFF_BAND = 13  # px of shaft cleared under the fist in a front staff
# dirs where the approved whole idle holds the staff IN FRONT of the body but the colour test misses it (staff partly over the hair /
# sleeve, 01/12 read on whole vs layered crops)
STAFF_FRONT = {"wizard": (2,), "cleric": (2, 6)}  # Wizard d6: the whole idle hides the staff behind the body


HOLD_MASK = [None]  # skin mask of the last holding fist found


def holding_fist(body, cut, fit, place_, max_dist=28):
    """Centroid of the skin blob of the body cell (rows cut+20 .. cut+140, 60-1600 px) nearest to the staff's axis line, if within max_dist:
    the hand that holds the staff (fists_v6 misses fists merged with the sleeve and picks the bag hand)."""
    from scipy import ndimage as nd
    x, y, ang = place_
    r = np.deg2rad(ang)
    sk = F.skin(body)
    sk[:cut + 20] = False
    sk[cut + 140:] = False
    lab, n = nd.label(sk)
    best = None
    for i in range(1, n + 1):
        m = lab == i
        z = m.sum()
        if not 60 <= z <= 1600:
            continue
        cy, cx = nd.center_of_mass(m)
        dist = abs((cx - x) * np.cos(r) + (cy - y) * np.sin(r))  # distance to the axis (axis dir = (-sin, cos))
        if best is None or dist < best[0]:
            best = (dist, (float(cx), float(cy)), i)
    if best and best[0] <= max_dist:
        HOLD_MASK[0] = nd.binary_dilation(lab == best[2], iterations=1)
        return best[1]
    return None


def staff_in_front(cls, d, fit, place_, whole, cut):
    """(front?, fist xy): does the approved whole idle show the staff OVER the body in dir d? The matched staff px that land on the body are
    compared with the whole drawing: if the staff's colours match there better than the weaponless body's own colours do, the staff is in
    front. fist = the bare fist nearest to the shaft (the hand that holds it)."""
    a, gx, gy, _ = fit
    x, y, ang = place_
    body = BODY_ROLLED[(cls, d)]
    ys, xs = np.nonzero(a[..., 3] > 160)
    r = np.deg2rad(ang)
    px, py = xs - gx, ys - gy
    X = np.rint(x + px * np.cos(r) - py * np.sin(r)).astype(int)
    Y = np.rint(y + px * np.sin(r) + py * np.cos(r)).astype(int)
    ok = (X >= 0) & (X < whole.shape[1]) & (Y >= 0) & (Y < whole.shape[0])
    X, Y, col = X[ok], Y[ok], a[ys[ok], xs[ok], :3].astype(np.int32)
    on = (body[Y, X, 3] > 128) & (Y > cut + 10)
    if on.sum() < 40:
        fl = fists_v6(body, cut)
        return False, None
    w = whole[Y[on], X[on], :3].astype(np.int32)
    ds = np.abs(w - col[on]).sum(-1).mean()
    db = np.abs(w - body[Y[on], X[on], :3].astype(np.int32)).sum(-1).mean()
    fl = fists_v6(body, cut)
    shaft = np.stack([X[on], Y[on]], 1)
    fist = None
    if fl:
        dists = [np.min(np.hypot(shaft[:, 0] - fx, shaft[:, 1] - fy)) for fx, fy in fl]
        if min(dists) < 40:
            fist = fl[int(np.argmin(dists))]
    print("    %s d%d staff-over-body diff %.0f vs body diff %.0f, fist %s" % (cls, d, ds, db, fist))
    return ds < db, fist


def weapons_v6(cls, wrel):
    """Weapon layers of a v6 class: art scaled to the length that fits the down drawing best, then grip / angle per dir by weapon_fit on
    the whole drawing (moved like the body). Always drawn behind the body (the painted fist closes over the handle)."""
    items = ITEMS_V6[cls]
    if cls == "assassin":
        return daggers_forward_v6(cls, wrel, items)
    weapons, grips, fits = [], [], {}
    whole = [WHOLE_ROLLED[(cls, d)] for d in range(8)]
    it0 = items[0]
    best = None
    for s_ in (0.8, 0.9, 1.0, 1.1, 1.2, 1.3):
        a, (gx, gy) = item_art(cls, dict(it0, length=it0["length"] * s_))
        r = weapon_fit(a, gx, gy, whole[0], it0["amin"], it0["amax"])
        if best is None or r[3] < best[0]:
            best = (r[3], s_)
    s_len = best[1]
    for it in items:
        it = dict(it, length=it["length"] * s_len)
        a, (gx, gy) = item_art(cls, it)
        Image.fromarray(a).save(os.path.join(RES, wrel, it["name"] + ".png"))
        weapons.append({"part": it["part"], "sheet": wrel + it["name"], "gx": round(gx, 1), "gy": round(gy, 1), "overHand": False, "view": 0})
        fits[it["part"]] = (a, gx, gy, it)
    cut = F.male_frame()["cut"]
    if len(items) == 1:
        return staff_v6(cls, wrel, items[0], fits[items[0]["part"]], whole, cut, weapons)
    for d in range(8):
        fl = fists_v6(BODY_ROLLED[(cls, d)], cut[d])
        right_first = d in (3, 4, 5, 2)  # back views: right hand on screen right; facing right: the forward (right) hand
        rf = (fl[-1] if right_first else fl[0]) if fl else None
        lf = (fl[0] if right_first else fl[-1]) if len(fl) >= 2 else None
        if len(items) == 1:
            a, gx, gy, it = fits[items[0]["part"]]
            x, y, ang, e = weapon_fit(a, gx, gy, whole[d], it["amin"], it["amax"], near=(rf[0], rf[1], 30) if rf else None)
            res = {it["part"]: (x, y, ang, e)}
        else:  # two daggers, each at its fist; a hidden fist: the best match away from the other dagger
            a, gx, gy, it = fits["weapon"]
            rr = weapon_fit(a, gx, gy, whole[d], -180, 175, near=(rf[0], rf[1], 30) if rf else None)
            yy, xx = np.ogrid[:whole[d].shape[0], :whole[d].shape[1]]
            excl = (xx - rr[0]) ** 2 + (yy - rr[1]) ** 2 <= 45 ** 2
            ll = weapon_fit(a, gx, gy, whole[d], -180, 175, near=(lf[0], lf[1], 30) if lf else None, exclude=excl)
            res = {"weapon": rr, "offhand": ll}  # offhand = the same art (not mirrored in v6: the fit used the unmirrored art)
        for part, (x, y, ang, e) in list(res.items()):
            if part == "weapon" and len(items) == 1:
                x, y = butt_slide(fits[part], x, y, ang)
                res[part] = (x, y, ang, e)
        for part, (x, y, ang, e) in res.items():
            grips.append({"part": part, "anim": "idle", "dir": d, "f": 0, "x": round(x, 1), "y": round(y, 1), "angle": round(ang, 1),
                          "behind": True, "flip": False, "view": 0})
            print("  %s d%d %s grip (%.0f, %.0f) angle %.0f err %.1f" % (cls, d, part, x, y, ang, e))
    return weapons, grips


def write(cls):
    frame = F.male_frame()
    cw, ch, feet = frame["cellW"], frame["cellH"], frame["feetY"]
    cells, errs = body_cells(cls)
    sheets = "Sprites/classes/%s/body/trickster-baked/" % cls
    os.makedirs(os.path.join(RES, sheets, "collar"), exist_ok=True)
    body_s = np.zeros((ch * 8, cw, 4), np.uint8)
    col_s = np.zeros_like(body_s)
    heads = []
    for d in range(8):
        cut = frame["cut"][d]
        alpha, hair = heads_union(d, cw, ch)
        b, _ = CB.split(cells[d], cut, alpha, hair, True, d in (0, 1, 2, 6, 7))
        if F.V6:
            # v6: the collar finder took the bottom of the body drawing's own (bun) head as collar (purple hair, an eye, d1): nothing of the
            # body above cut - 6; and the despilled residue of ChatGPT's half-transparent key blotches (magenta-ish, soft alpha) goes
            b[:cut - 6, :, 3] = 0
            rgb = b[..., :3].astype(np.int32)
            resid = (rgb[..., 0] - rgb[..., 1] > 70) & (rgb[..., 2] - rgb[..., 1] > 70) & (b[..., 3] < 235)
            lab, n = ndimage.label(resid)
            if n:
                sz = ndimage.sum(resid, lab, range(1, n + 1))
                b[..., 3] = np.where(np.isin(lab, np.nonzero(sz > 40)[0] + 1), 0, b[..., 3])
        # collar overlay (drawn OVER the head): only the body's px BELOW the chin cut, on the rows the head's neck skin reaches (+ a band
        # for headphones / scarves around the neck), never over hair (long front locks hang over the collar). The male rule also took
        # cloth just above the cut from the source drawing: here that drawing has its OWN chin, which then lay over the shared head's
        # face (Assassin 01/12: a second chin line + headphone band across the mouth).
        zone = np.zeros(alpha.shape, bool)
        zone[cut + 1:cut + 40] = True
        zone &= ndimage.binary_dilation(alpha, iterations=6)
        # the head-only drawings end their chin a few px below the cut in some dirs: never over the head's px in the first rows under it
        top = np.zeros(alpha.shape, bool)
        top[:cut + 8] = True
        zone &= ~ndimage.binary_dilation(alpha & top & ~hair, iterations=1)
        c = b.copy()
        c[..., 3] = np.where(zone & (b[..., 3] > 20) & ~ndimage.binary_dilation(hair, iterations=1), b[..., 3], 0)
        body_s[d * ch:(d + 1) * ch] = b
        col_s[d * ch:(d + 1) * ch] = c
        nx, ny = frame["neck"][d]
        hdx, hdy = HEAD_OFFSET_V6.get(cls, {}).get(d, (0, 0)) if F.V6 else (0, 0)
        heads.append({"anim": "idle", "dir": d, "f": 0, "x": cw / 2.0 + hdx, "y": float(round(np.mean(frame["cut"]) / 2.0)) + hdy, "w": 1,
                      "angle": 0, "neckX": nx, "neckY": ny})
    Image.fromarray(body_s).save(os.path.join(RES, sheets, "idle.png"))
    Image.fromarray(col_s).save(os.path.join(RES, sheets, "collar", "idle.png"))
    # accessory strip (8 cells, not dyed): accessory/<cls>-acc.png built by build-female-baked-skins.py acc
    acc_rel = sheets + "acc"
    # OFF (user 01/12: "dẹp hết mấy phụ kiện tóc trên đầu cho bớt lỗi"): ribbons / X-clip / flower misfit other hairstyles and clash with staves
    has_acc = False and os.path.exists(os.path.join(RES, acc_rel + ".png"))
    # weapons
    wrel = "Sprites/classes/%s/weapons/trickster-baked/" % cls
    os.makedirs(os.path.join(RES, wrel), exist_ok=True)
    weapons, grips = [], []
    if F.V6:
        weapons, grips = weapons_v6(cls, wrel)
    fist = fists(cls, cells) if (FISTS[cls] and not F.V6) else None
    for it in ([] if F.V6 else ITEMS[cls]):
        if not os.path.exists(os.path.join(F.art_dir(cls, "weapon"), it["src"])) or not fist:
            continue
        a, (gx, gy) = item_art(cls, it)
        Image.fromarray(a).save(os.path.join(RES, wrel, it["name"] + ".png"))
        weapons.append({"part": it["part"], "sheet": wrel + it["name"], "gx": round(gx, 1), "gy": round(gy, 1), "overHand": False, "view": 0})
        if it["front"]:
            band = list(it["front"].values())[0]
            fr = a.copy()
            fr[max(0, int(gy - band)):int(gy + band)] = 0
            Image.fromarray(fr).save(os.path.join(RES, wrel, it["name"] + "-front.png"))
            weapons.append({"part": it["part"], "sheet": wrel + it["name"] + "-front", "gx": round(gx, 1), "gy": round(gy, 1),
                            "overHand": False, "view": 1})
        for d in range(8):
            r, l = fist[d]
            x, y = r if it["hand"] == "R" else l
            front = d in it["front"]
            grips.append({"part": it["part"], "anim": "idle", "dir": d, "f": 0, "x": x, "y": y, "angle": it["angle"][d], "behind": not front,
                          "flip": False, "view": 1 if front else 0})
    hj = _json(HEADS + "/heads")
    pal = _json("Data/hero-layered/palettes")
    wc = _json("Data/classes/warrior/test-skins/trickster-baked/class")
    n = len(hj["styles"])
    k = OWN_STYLE[cls]
    hair_entries, face_entries = [], []
    ax, ay = cw / 2.0, float(round(np.mean(frame["cut"]) / 2.0))
    for st in hj["styles"]:
        s = (st["style"] - k) % n  # the class's own lineup hairstyle is style 0
        e = {"style": s, "forFace": 0, "name": st["name"], "sheet": st["sheet"], "mask": st["mask"], "backSheet": st["back"],
             "neck": hj["neck"], "cellW": cw, "cellH": ch, "ax": ax, "ay": ay, "refW": 1}
        if has_acc:
            e["accSheet"] = acc_rel
        hair_entries.append(e)
        face_entries.append({"style": 0, "forHair": s, "name": "Sweet", "gender": "female", "sheet": st["iris"], "mask": st["irisMask"],
                             "eyeRamp": ",".join(pal["hairRamps"][EYE_COLOR[cls]]) if isinstance(pal["hairRamps"][EYE_COLOR[cls]], list)
                             else pal["hairRamps"][EYE_COLOR[cls]], "cellW": cw, "cellH": ch, "ax": ax, "ay": ay, "refW": 1})
    hair_entries.sort(key=lambda e: e["style"])
    face_entries.sort(key=lambda e: e["forHair"])
    data = "Data/classes/%s/test-skins/trickster-baked/" % cls
    os.makedirs(os.path.join(RES, data), exist_ok=True)
    note = ("%s test skin 'trickster-baked' (Tools/build-female-baked-skins.py): idle 8 painted dirs, class body from the whole female "
            "drawing + the SHARED FEMALE heads (%s, own lineup hairstyle = style 0, HairBack behind the body) + class hair accessory "
            "(accSheet) + weapon layer; collar/ = the body's collar over the head's neck." % (cls.title(), HEADS))
    body = {"note": note, "cellW": cw, "cellH": ch, "feetY": feet, "bodyPx": frame["bodyPx"], "sheets": sheets,
            "anims": [{"name": "idle", "frames": 1}], "head": heads}
    hr = pal["hairRamps"][HAIR_COLOR[cls]]
    out = {"note": note, "body": data + "body", "fixedOutfit": True, "headgear": [], "weapons": weapons, "grips": grips,
           "hair": hair_entries, "face": face_entries, "defaultFace": 0, "hairRamp": ",".join(hr) if isinstance(hr, list) else hr,
           "eyeRamps": wc.get("eyeRamps"), "eyeRampNames": wc.get("eyeRampNames")}
    for kk, v in (("body", body), ("class", out)):
        with open(os.path.join(RES, data, kk + ".json"), "w", encoding="utf-8") as fh:
            json.dump(v, fh, indent=1)
    print("%s: wrote %sidle.png (+ collar), weapons %s, body register err %s" % (cls, sheets, [w["sheet"] for w in weapons],
                                                                                [round(e, 1) for e in errs]))


def place(canvas, art, gx, gy, x, y, angle, flip):
    """Item art with its grip (gx, gy) on cell point (x, y), rotated `angle` degrees clockwise from upright (as HeroLayeredView)."""
    im = Image.fromarray(art[:, ::-1] if flip else art)
    if flip:
        gx = art.shape[1] - gx
    pad = int(np.hypot(*art.shape[:2])) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2))
    big.alpha_composite(im, (int(round(pad - gx)), int(round(pad - gy))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    tmp = Image.new("RGBA", canvas.size)
    tmp.paste(big, (int(round(x - pad)), int(round(y - pad))))
    canvas.alpha_composite(tmp)


def ramp_csv(r):
    return r if isinstance(r, str) else ",".join(r)


def compose(cls, d, style=0, hair_ramp=None, eye_ramp=None):
    """One Dir8 cell as the game draws it: hair back (order 0), weapons behind (1), body (2), head (3), iris plate (4), accessory,
    collar, weapons in front; colours as HeroRecolor (Tools/baked_hair_dye.recolour)."""
    b = _json("Data/classes/%s/test-skins/trickster-baked/body" % cls)
    c = _json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
    cw, ch = b["cellW"], b["cellH"]
    hd = next(h for h in c["hair"] if h["style"] == style)
    canvas = Image.new("RGBA", (cw, ch))
    tones = dye.ramp_tones(hair_ramp or c["hairRamp"])
    he = next((h for h in b["head"] if h["dir"] == d), None)
    ox, oy = (int(round(he["x"] - hd["ax"])), int(round(he["y"] - hd["ay"]))) if he else (0, 0)
    sh = lambda a: np.roll(np.roll(a, oy, 0), ox, 1) if (ox or oy) else a  # head layers move with the head anchor, as in game
    back = sh(strip_cell(_png(hd["backSheet"]), d, cw, ch))
    bmask = sh(strip_cell(_png(hd["backSheet"] + "-mask"), d, cw, ch))
    canvas.alpha_composite(Image.fromarray(dye.recolour(back, bmask, tones)))
    gr = [g for g in c["grips"] if g["dir"] == d and g.get("anim", "idle") == "idle"]  # idle only (walk grips drew 8 more staves)
    arts = {}
    for g in gr:
        w = next(x for x in c["weapons"] if x["part"] == g["part"] and x["view"] == g["view"])
        arts[g["part"]] = (_png(w["sheet"]), w)
        if g["behind"]:
            place(canvas, arts[g["part"]][0], w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
    canvas.alpha_composite(Image.fromarray(_png(b["sheets"] + "idle")[d * ch:(d + 1) * ch]))
    head = sh(strip_cell(_png(hd["sheet"]), d, cw, ch))
    mask = sh(strip_cell(_png(hd["mask"]), d, cw, ch))
    canvas.alpha_composite(Image.fromarray(dye.recolour(head, mask, tones)))
    fe = next((f for f in c.get("face", []) if f.get("forHair") == style), None)
    if fe:
        fc, fm = sh(strip_cell(_png(fe["sheet"]), d, cw, ch)), sh(strip_cell(_png(fe["mask"]), d, cw, ch))
        canvas.alpha_composite(Image.fromarray(dye.recolour(fc, fm, dye.ramp_tones(eye_ramp or fe["eyeRamp"]))))
    if hd.get("accSheet") and _png(hd["accSheet"]) is not None:
        canvas.alpha_composite(Image.fromarray(strip_cell(_png(hd["accSheet"]), d, cw, ch)))
    canvas.alpha_composite(Image.fromarray(_png(b["sheets"] + "collar/idle")[d * ch:(d + 1) * ch]))
    for g in gr:
        if not g["behind"]:
            a, w = arts[g["part"]]
            place(canvas, a, w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
    return np.array(canvas)


def check(cls, out_dir):
    """<out>/<cls>-8dir-3hair.png: rows = hairstyle 0 / 1 / 2 (class default colours) + 3 looks (hair 0 silver / eye red, hair 1
    charcoal / eye olive, hair 2 sakura / eye ocean), 8 dirs, on sand; <cls>-heads-zoom-3x.png: head / neck crops of the same at 3x."""
    os.makedirs(out_dir, exist_ok=True)
    pal = _json("Data/hero-layered/palettes")
    c = _json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
    n = len(c["hair"])
    hr = [ramp_csv(r) for r in pal["hairRamps"]]
    looks = [(s, None, None) for s in range(n)] + [(0, hr[3], hr[10]), (1 % n, hr[1], hr[9]), (2 % n, hr[7], hr[11])]
    rows, zrows = [], []
    for st, h, e in looks:
        cells, zr = [], []
        for d in range(8):
            cell = compose(cls, d, st, h, e)
            bg = Image.new("RGBA", (cell.shape[1], cell.shape[0]), (214, 196, 160, 255))
            bg.alpha_composite(Image.fromarray(cell))
            a = np.array(bg)
            cells.append(a)
            zr.append(np.array(Image.fromarray(a[60:300, 83:323]).resize((240 * 3, 240 * 3), Image.NEAREST)))
        rows.append(np.concatenate(cells, 1))
        zrows.append(np.concatenate(zr, 1))
    Image.fromarray(np.concatenate(rows, 0)).convert("RGB").save(os.path.join(out_dir, "%s-8dir-3hair.png" % cls))
    Image.fromarray(np.concatenate(zrows, 0)).convert("RGB").save(os.path.join(out_dir, "%s-heads-zoom-3x.png" % cls))
    print("wrote", out_dir)







