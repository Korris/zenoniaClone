"""Mechanic + Archer V6.2 layered idle skins and the SHARED MALE HEAD SET male-v62 (01/12/2026; docs/sprite-rules.md "Chuẩn tỉ lệ V6.2",
rule 11 of the ChatGPT art rules).

Art (chat pham tan "Edit body layer"): edits of the approved whole idles Assets/ArtLibrary/classes/<class>/trickster-v6/{down,right3,left4}.png
  headless/src/v62-<mech|arch>-hl-<group>-1.png   body layer: head + weapon removed, neck stub kept (guide template sent with it)
  head/src/v62-<mech|arch>-head-<group>-1.png     head only, hair + brows grey (Mechanic: goggles kept, part of that style)
Every edit keeps the canvas: it goes to the cell through the mapping of the whole figure it edits (+ a small search).

Cell (V6.2): 406 x 510, chin row 257, sole 497 (B = 240): front figures scaled chin -> sole = 240, back figures take the front scale of
the same picture, sole on 497; x = jaw centre (front) / hair centre (back) on 203.
Shared heads: Sprites/heroes/heads/male-v62/head-<n>.png (+ -mask, R = hair) = 8 cells (Dir8) of 406 x 510; every style shifted so its
NECK POINT (top centre of the drawn neck stub) sits on (203, 257) in every dir; class.json hair[] ax / ay = (203, 257), body.json head[]
x / y = where that point goes on the body frame. Styles: 0 Spiky, 1 Swept (Warrior v6 heads as drawn in game, HEAD_GLOBAL included),
2 Goggles (Mechanic), 3 Messy (Archer). Each class lists its own style first (style 0 = its default), H cycles all 4.
Weapons: the trickster-baked cannon (Mechanic RIGHT hand) / bow (Archer LEFT hand), scale + per-dir pose fitted on the whole idle
(female_baked_write.weapon_fit), drawn behind the body unless the whole idle shows it over the body (then a fist layer covers the grip).

usage: python Tools/build-male-v62-skins.py check OUT.png            offline composite of the 3 male classes x 8 dirs + hair rows
       python Tools/build-male-v62-skins.py install ROOT             write Mechanic, Archer, shared heads and rewire the Warrior skin
                                                                      (run AFTER build-warrior-v6-layered-skin.py install ROOT)
"""
import importlib.util
import json
import os
import pickle
import sys
import tempfile

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import warrior_v6_layered_cells as C  # noqa: E402
import warrior_v6_head_layer as HL  # noqa: E402
import baked_hair_dye as dye  # noqa: E402

ROOT = C.ROOT
CW, CH, CHIN, SOLE, NX = 406, 510, 257, 497, 203.0
GROUPS = {"down": [0], "right3": [1, 2, 3], "left4": [7, 6, 5, 4]}
BACK = (3, 4, 5)
TAG = {"mechanic": "mech"}  # 01/12 scope: the Archer (style 3 "Messy", body, bow) comes from the Archer agent
HEADS = "Sprites/heroes/heads/male-v62/"
STYLE_NAMES = ["Spiky", "Swept", "Goggles", "Messy"]
OWN_STYLE = {"warrior": 0, "mechanic": 2, "archer": 3}
WEAPON = {"mechanic": ("weapon", "Sprites/classes/mechanic/weapons/trickster-baked/cannon", 30.5, 150.5),
          "archer": ("offhand", "Sprites/classes/archer/weapons/trickster-baked/bow", 47.0, 152.5)}
CACHE = os.path.join(tempfile.gettempdir(), "male-v62-cache.pkl")
# default hair colour: the Mechanic white hair read pink from the whole idle (magenta key spill on white) -> set by hand (cool white)
RAMP = {"mechanic": "#9AA0AA,#BFC4CC,#E8EAEE,#F7F8FA,#4A4E58"}


def _src(cls, *p):
    return os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-v6", *p)


def whole_cells(cls):
    """({d: cell}, {d: (path, k, ox, oy)}) of the approved whole idle (cell px = picture px * k + (ox, oy))."""
    cells, place = {}, {}
    for g, ids in GROUPS.items():
        path = _src(cls, g + ".png")
        figs = sorted(C.key_figures(path), key=lambda f: f[1])[:len(ids)]
        figs = sorted(figs, key=lambda f: f[1])
        ks = []
        geo = {}
        for (f, cx, cy, x0, y0), d in zip(figs, ids):
            if d in BACK:
                continue
            chin = C.chin(f) - 3
            k = (SOLE - CHIN) / float(f.shape[0] - 1 - chin)
            ks.append(k)
            sk = C.skin(f)
            row = np.nonzero(sk[max(0, chin - 6):chin + 1].any(0))[0]
            jx = (row.min() + row.max()) / 2.0 if len(row) else f.shape[1] / 2.0
            geo[d] = (k, jx)
        kb = float(np.mean(ks))
        for (f, cx, cy, x0, y0), d in zip(figs, ids):
            if d in BACK:
                top = f[:int(0.3 * f.shape[0]), :, 3] > 128
                xs = np.nonzero(top.any(0))[0]
                k, jx = kb, (xs.min() + xs.max()) / 2.0
            else:
                k, jx = geo[d]
            r = C.resize(f, k)
            ky = r.shape[0] / float(f.shape[0])
            kx = r.shape[1] / float(f.shape[1])
            oy = SOLE - (r.shape[0] - 1) - y0 * ky
            ox = NX - jx * kx - x0 * kx
            place[d] = (path, (kx + ky) / 2.0, ox, oy)
            cells[d] = HL.warp(path, (kx + ky) / 2.0, ox, oy)
            cells[d] = HL.isolate(cells[d], _paste_mask(r, int(round(ox + x0 * kx)), int(round(oy + y0 * ky))))
    return cells, place


def _paste_mask(r, x0, y0):
    m = np.zeros((CH, CW), bool)
    a = r[..., 3] > 128
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(CH, y0 + r.shape[0]), min(CW, x0 + r.shape[1])
    m[ys0:ys1, xs0:xs1] = a[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return m


def edit_cell(edit_path, place, ref, region, rng=12):
    """Edit picture mapped like the whole figure it edits, + a small search on the alpha IoU with ref inside region."""
    path, k, ox, oy = place
    make = lambda dx, dy: HL.isolate(HL.warp(edit_path, k, ox, oy, dx, dy), ref)
    v, dx, dy = HL.search(make, ref, region, rng=rng)
    return make(dx, dy), v


def scale_about(img, k, cx=NX, cy=float(SOLE)):
    """img scaled by k about (cx, cy) (the sole centre: feet stay on the sole line)."""
    if abs(k - 1) < 1e-3:
        return img
    r = C.resize(img, k)
    out = np.zeros_like(img)
    x0, y0 = int(round(cx - cx * k)), int(round(cy - cy * k))
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(CH, y0 + r.shape[0]), min(CW, x0 + r.shape[1])
    out[ys0:ys1, xs0:xs1] = r[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return out


def sole_fit(edit_path, place, whole, region):
    """Body edit whose figures ChatGPT moved / rescaled (01/12: Mechanic right3 soles 32 px high): the edit's own figure nearest the whole
    figure's place, scale 0.85-1.25 x the whole mapping with the SOLE on SOLE, x searched, best alpha IoU with the whole inside region."""
    path, k, ox, oy = place
    ref = whole[..., 3] > 128
    ys, xs = np.nonzero(ref)
    cxp = ((xs.min() + xs.max()) / 2.0 - ox) / k
    cyp = ((ys.min() + ys.max()) / 2.0 - oy) / k
    fig = min(C.key_figures(edit_path), key=lambda t: (t[1] - cxp) ** 2 + (t[2] - cyp) ** 2)[0]
    best = None
    for sc in np.arange(0.85, 1.251, 0.025):
        r = C.resize(fig, k * sc)
        y0 = SOLE - r.shape[0] + 1
        for x0 in range(-r.shape[1] // 2, CW - r.shape[1] // 2, 2):
            cell = np.zeros_like(whole)
            xs0, xs1 = max(0, x0), min(CW, x0 + r.shape[1])
            cell[max(0, y0):y0 + r.shape[0], xs0:xs1] = r[max(0, -y0):, xs0 - x0:xs1 - x0]
            v = HL.iou((cell[..., 3] > 128) & region, ref & region)
            if best is None or v > best[0]:
                best = (v, cell)
    return best[1], best[0]


def fm_chin(head):
    """Chin row as Tools/v6_face_measure.measure reads it (widest face-skin row, then down until the face narrows below 55 %)."""
    sk = C.skin(head) & (head[..., 3] > 128)
    lab, n = ndimage.label(sk)
    if not n:
        return None
    sz = ndimage.sum(sk, lab, range(1, n + 1))
    face = ndimage.binary_fill_holes(ndimage.binary_closing(lab == (int(np.argmax(sz)) + 1), iterations=2))
    w = face.sum(1)
    i = int(np.argmax(w))
    chin = i
    for y in range(i, len(w)):
        if w[y] < 0.55 * w[i]:
            break
        chin = y
    return chin


def neck_point(head):
    """(x, y): top centre of the drawn neck stub of a head-only cell (the narrow skin below the jaw / nape)."""
    a = head[..., 3] > 100
    sk = C.skin(head) & a
    ys = np.nonzero(sk.any(1))[0]
    if not len(ys):
        ys2 = np.nonzero(a.any(1))[0]
        xs = np.nonzero(a[ys2.max() - 5:ys2.max() + 1].any(0))[0]
        return (xs.min() + xs.max()) / 2.0, float(ys2.max())
    bot = ys.max()
    widths = []
    y = bot
    base = None
    while y > bot - 80:
        xs = np.nonzero(sk[y])[0]
        if len(xs) == 0:
            break
        w = xs.max() - xs.min() + 1
        if base is None and bot - y >= 3:
            base = np.median(widths) if widths else w
        if base is not None and w > 1.7 * base:
            break
        widths.append(w)
        y -= 1
    top = y + 1
    xs = np.nonzero(sk[top:top + 4].any(0))[0]
    return (xs.min() + xs.max()) / 2.0, float(top)


def shift(img, dx, dy):
    out = np.zeros_like(img)
    H, W = img.shape[:2]
    dx, dy = int(round(dx)), int(round(dy))
    ys0, ys1, xs0, xs1 = max(0, dy), min(H, H + dy), max(0, dx), min(W, W + dx)
    if ys1 > ys0 and xs1 > xs0:
        out[ys0:ys1, xs0:xs1] = img[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx]
    return out


def hair_mask(head):
    import female_baked_split as fsp
    a = head[..., 3] > 128
    ys = np.nonzero(a.any(1))[0]
    w = fsp.hair_weight(head, int(ys.max()) - 4, SOLE, head_only=True)
    m = np.zeros(head.shape, np.uint8)
    m[..., 0] = (np.clip(w, 0, 1) * 255 + 0.5).astype(np.uint8)
    m[..., 3] = 255
    return m


def warrior_module():
    spec = importlib.util.spec_from_file_location("WB", os.path.join(os.path.dirname(os.path.abspath(__file__)), "build-warrior-v6-layered-skin.py"))
    WB = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(WB)
    return WB


def build():
    if os.path.exists(CACHE):
        with open(CACHE, "rb") as fh:
            c = pickle.load(fh)
        srcs = sorted(p for cls in TAG for p in [os.path.join(dp, f) for dp, _, fs in os.walk(_src(cls)) for f in fs])
        if c.get("stamp") == [(p, os.path.getmtime(p)) for p in srcs]:
            return c
    srcs = sorted(p for cls in TAG for p in [os.path.join(dp, f) for dp, _, fs in os.walk(_src(cls)) for f in fs])
    out = {"stamp": [(p, os.path.getmtime(p)) for p in srcs], "cls": {}}
    for cls, tag in TAG.items():
        whole, place = whole_cells(cls)
        bodies, heads, info = {}, {}, {}
        for g, ids in GROUPS.items():
            for d in ids:
                ref = whole[d][..., 3] > 128
                below = np.zeros(ref.shape, bool)
                below[CHIN + 12:] = True
                above = np.zeros(ref.shape, bool)
                above[:CHIN + 2] = True
                hp_ = _src(cls, "headless/src/v62-%s-hl-%s-1.png" % (tag, g))
                bodies[d], vb = edit_cell(hp_, place[d], ref, below)
                bot = np.nonzero((bodies[d][..., 3] > 128).any(1))[0].max()
                if abs(bot - SOLE) > 2 or vb < 0.8:
                    bodies[d], vb = sole_fit(hp_, place[d], whole[d], below)
                heads[d], vh = edit_cell(_src(cls, "head/src/v62-%s-head-%s-1.png" % (tag, g)), place[d], ref & above, above)
                info[d] = (round(vb, 3), round(vh, 3))
        # chin on CHIN (V6.2): the whole mapping found the chin on the face skin, which runs into the neck in some drawings (Mechanic
        # down: chin 251). Measured on the head edit (top of the neck stub = chin), the whole figure (whole, body, head) is scaled about the
        # sole centre so the chin lands on 257; back dirs take the mean factor of the front dirs of the same picture.
        for g, ids in GROUPS.items():
            ks = {d: (SOLE - CHIN) / float(SOLE - fm_chin(heads[d])) for d in ids if d not in BACK}
            kb = float(np.mean(list(ks.values())))
            for d in ids:
                kk = ks.get(d, kb)
                whole[d], bodies[d], heads[d] = (scale_about(x, kk) for x in (whole[d], bodies[d], heads[d]))
                info[d] = info[d] + (round(kk, 3),)
        out["cls"][cls] = {"whole": whole, "bodies": bodies, "heads": heads, "info": info}
        print(cls, "fits (body IoU below chin, head IoU above chin):", info)
    with open(CACHE, "wb") as fh:
        pickle.dump(out, fh)
    return out


BANDAGE = {}


def shared_heads(c, WB, wc):
    """{style: {d: (head, mask)}} normalised to the neck point (203, 257), and {cls: {d: neck point on that class's body}}."""
    styles, necks = {}, {}
    for si in (0, 1):  # Warrior heads as drawn in game
        styles[si] = {}
        for d in range(8):
            h = WB.scaled_head(wc, "heads", si, d)
            m = WB.scaled_head(wc, "masks", si, d)
            nx, ny = neck_point(WB.scaled_head(wc, "heads", 0, d))  # one neck point per dir for both Warrior styles (same face)
            hb, mb, nrem = remove_bandage(h, m, (si, d))
            styles[si][d] = (shift(hb, NX - nx, CHIN - ny), shift(mb, NX - nx, CHIN - ny))
            BANDAGE[(si, d)] = nrem
    for si, cls in ((2, "mechanic"),):
        styles[si] = {}
        necks[cls] = {}
        for d in range(8):
            h = c["cls"][cls]["heads"][d]
            nx, ny = neck_point(h)
            necks[cls][d] = (nx, ny)
            hs = shift(h, NX - nx, CHIN - ny)
            styles[si][d] = (hs, hair_mask(hs))
    return styles, necks


# cheek plaster centre (x, y) per (style, dir) in the Warrior head cell (before the neck-point shift), read on a 10 px grid (01/12);
# back views show no plaster
BANDAGE_AT = {(0, 0): (236, 242), (0, 1): (199, 242), (0, 2): (230, 238), (0, 6): (174, 228), (0, 7): (218, 237),
              (1, 0): (235, 242), (1, 1): (200, 243), (1, 2): (230, 238), (1, 6): (173, 226), (1, 7): (219, 238)}
BANDAGE_R = 15


def remove_bandage(head, mask, key):
    """(head, mask, px removed): the Warrior cheek plaster taken off a shared head (01/12, user: bandage Warrior-only or gone; the heads
    are shared by every male class and the plaster sat in the Swept hair mask, so it got dyed). Inside a box round BANDAGE_AT: plaster =
    pale low-saturation px + its grey rim (never the dark face outline); filled with the surrounding SKIN colour (normalised Gaussian of
    the skin px only, like Tools/baked_remove_bandage.py); mask R cleared there."""
    import cv2
    if key not in BANDAGE_AT:
        return head, mask, 0
    cx, cy = BANDAGE_AT[key]
    a = head[..., 3] > 128
    rgb = head[..., :3].astype(np.float32)
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1)
    sk = C.skin(head) & a
    box = np.zeros(a.shape, bool)
    box[cy - BANDAGE_R:cy + BANDAGE_R + 1, cx - BANDAGE_R:cx + BANDAGE_R + 1] = True
    plaster = box & a & (((mn > 165) & (sat < 0.22)) | ((sat < 0.14) & (mx > 100)))
    lab, n = ndimage.label(plaster)
    if not n:
        return head, mask, 0
    sz = ndimage.sum(plaster, lab, range(1, n + 1))
    core = lab == (int(np.argmax(sz)) + 1)
    hole = ndimage.binary_fill_holes(ndimage.binary_dilation(core, iterations=2)) & box & a & (mx >= 95)
    # flat cheek base colour = median of the brighter half of the skin in a ring round the hole (a Gaussian fill picked up blush /
    # outline shading and left a dark smudge, 01/12), edges feathered 2 px into the drawing
    ring = ndimage.binary_dilation(hole, iterations=12) & ~ndimage.binary_dilation(hole, iterations=2) & sk
    vals = rgb[ring]
    lum = vals.mean(-1) if len(vals) else np.zeros(0)
    base = np.median(vals[lum >= np.percentile(lum, 50)], 0) if len(vals) > 20 else np.median(rgb[sk], 0)
    w = np.clip(ndimage.distance_transform_edt(hole) / 2.0, 0, 1)[..., None]
    out = head.copy()
    out[..., :3] = (rgb * (1 - w) + base[None, None] * w).clip(0, 255).astype(np.uint8)
    m2 = mask.copy()
    m2[..., 0] = np.where(hole, 0, mask[..., 0])
    return out, m2, int(hole.sum())


def warrior_necks(WB, wc, anim, d, p):
    """Neck point of the Warrior frame in body px: the in-game head's neck point + the frame's head offset."""
    nx, ny = neck_point(WB.scaled_head(wc, "heads", 0, d))
    ax, ay = WB.anchor(wc, anim, d, p)
    return nx + ax - HL.ANCHOR[0], ny + ay - HL.ANCHOR[1] + WARRIOR_DY.get(d, 0)


# Warrior down: the head (x0.94 x HEAD_GLOBAL) sat 7 px low for V6.2 (chin 264, B 234: measure-sprite-proportions FAIL); 4 px up meets
# the +-5 px tolerance with the neck still covered by the collar (01/12)
WARRIOR_DY = {0: -4}


def collar_cell(body, stubs, neck):
    m = np.zeros(body.shape[:2], bool)
    for st in stubs:
        m |= shift(st.astype(np.uint8), neck[0] - NX, neck[1] - CHIN).astype(bool)
    m = ndimage.binary_dilation(m, iterations=2)
    out = np.zeros_like(body)
    keep = m & (body[..., 3] > 0) & ~C.skin(body)
    out[keep] = body[keep]
    return out


def stubs_of(styles, d):
    out = []
    for si, dd in styles.items():
        h = dd[d][0]
        a = h[..., 3] > 100
        st = a & C.skin(h)
        st[:CHIN] = False
        out.append(st)
    return out


# cannon hangs muzzle-down along the leg (old trickster-baked grips, clockwise degrees from upright); the fit searches +-30 deg around it
BASE_ANGLE = {"mechanic": {0: -165, 1: -165, 2: 155, 3: 165, 4: 165, 5: 165, 6: -155, 7: -165}}


def weapon_fits(cls, c):
    """(scale, art, grip, {d: (x, y, angle, flip, err)}) of the class weapon fitted on the whole idle: one scale for all dirs (best total
    error over dirs 0 / 2 / 6), per dir position + angle within +-30 deg of BASE_ANGLE (a free +-180 search held the cannon across the body)."""
    import female_baked_write as FW
    part, sheet, gx, gy = WEAPON[cls]
    art0 = np.array(Image.open(os.path.join(ROOT, "Assets/Resources", sheet + ".png")).convert("RGBA"))
    whole = c["cls"][cls]["whole"]
    base = BASE_ANGLE[cls]

    def fit(art, sg, d):
        return FW.weapon_fit(art, gx * sg, gy * sg, whole[d], base[d] - 30, base[d] + 30)
    best = None
    for sg in np.arange(0.8, 1.81, 0.1):
        art = C.resize(art0, sg)
        e = sum(fit(art, sg, d)[3] for d in (0, 2, 6))
        if best is None or e < best[0]:
            best = (e, sg)
    sg = best[1]
    art = C.resize(art0, sg)
    fits = {}
    for d in range(8):
        x, y, ang, err = fit(art, sg, d)
        fits[d] = (x, y, ang, False, err)
    return sg, art, (gx * sg, gy * sg), fits


def place_art(canvas, art, grip, x, y, angle, flip):
    a = Image.fromarray(art[:, ::-1].copy() if flip else art)
    gx, gy = grip
    if flip:
        gx = art.shape[1] - gx
    import math
    pad = int(math.hypot(a.width, a.height)) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2), (0, 0, 0, 0))
    big.paste(a, (int(round(pad - gx)), int(round(pad - gy))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    tmp = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    tmp.paste(big, (int(round(x - pad)), int(round(y - pad))), big)
    canvas.alpha_composite(tmp)
    return np.array(tmp)


def behind_of(body, whole, wl):
    """Weapon in front where the whole idle shows the weapon over the headless body's opaque px (colour matches the weapon, not body)."""
    a = (wl[..., 3] > 128) & (body[..., 3] > 128)
    if a.sum() < 30:
        return True
    dw = np.abs(whole[..., :3].astype(np.float32) - wl[..., :3].astype(np.float32)).mean(-1)[a]
    db = np.abs(whole[..., :3].astype(np.float32) - body[..., :3].astype(np.float32)).mean(-1)[a]
    return float(np.mean(dw < db)) < 0.5


def ramp_of(head_grey, mask, whole):
    """Default hair colour (hairRamp csv) = the whole idle's hair colour at each Ramp5 knot of the grey head (registered same frame)."""
    w = (mask[..., 0] > 230) & (head_grey[..., 3] > 250) & (whole[..., 3] > 250)
    g = dye.luma(head_grey[..., :3][w].astype(np.float32) / 255.0)
    o = whole[..., :3][w].astype(np.float32) / 255.0
    tones = []
    for k in dye.KNOTS:
        sel = np.abs(g - k) < 0.06
        tones.append(np.median(o[sel], 0) if sel.sum() > 30 else np.median(o, 0))
    line, deep, shadow, base, light = tones
    line = line * 0.6
    hx = lambda t: "#%02X%02X%02X" % tuple(int(round(min(1, v) * 255)) for v in t)
    return ",".join(hx(t) for t in (deep, shadow, base, light, line))


def assemble():
    c = build()
    WB = warrior_module()
    wc = WB.build()
    styles, necks = shared_heads(c, WB, wc)
    return c, WB, wc, styles, necks


def compose_cls(cls, d, c, WB, wc, styles, necks, style, weap, tones=None):
    canvas = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    if cls == "warrior":
        res = os.path.join(ROOT, "Assets/Resources")
        ent = WB.weapons()
        body, hand, _ = WB.frame(wc, "idle", d, 0)
        grips = [g for g in WB.all_grips(wc) if g["anim"] == "idle" and g["dir"] == d]
        neck = warrior_necks(WB, wc, "idle", d, 0)
        sw = [g for g in grips if g["part"] == "weapon"][0]
        sh = [g for g in grips if g["part"] == "offhand"][0]
        s_art, s_grip = WB.item_art(ent, "weapon", sw["view"], 0, res)
        h_art, h_grip = WB.item_art(ent, "offhand", sh["view"], 0, res)
        if sw["behind"]:
            WB.place(canvas, s_art, s_grip, sw["x"], sw["y"], sw["angle"])
        if sh["behind"]:
            WB.place(canvas, h_art, h_grip, sh["x"], sh["y"], sh["angle"])
        canvas.alpha_composite(Image.fromarray(body))
        if not sw["behind"]:
            WB.place(canvas, s_art, s_grip, sw["x"], sw["y"], sw["angle"])
        if not sh["behind"]:
            WB.place(canvas, h_art, h_grip, sh["x"], sh["y"], sh["angle"])
        canvas.alpha_composite(Image.fromarray(hand))
    else:
        body = c["cls"][cls]["bodies"][d]
        neck = necks[cls][d]
        s, art, grip, fits = weap
        x, y, ang, flip, _ = fits[d]
        beh = c["cls"][cls]["behind"][d]
        if beh:
            place_art(canvas, art, grip, x, y, ang, flip)
        canvas.alpha_composite(Image.fromarray(body))
        if not beh:
            place_art(canvas, art, grip, x, y, ang, flip)
            canvas.alpha_composite(Image.fromarray(fist(body, (x, y))))
    h, m = styles[style][d]
    hd = dye.recolour(h, m, tones) if tones else h
    canvas.alpha_composite(Image.fromarray(shift(hd, neck[0] - NX, neck[1] - CHIN)))
    canvas.alpha_composite(Image.fromarray(collar_cell(body, stubs_of(styles, d), neck)))
    return canvas


def fist(body, xy, r=17):
    yy, xx = np.mgrid[:body.shape[0], :body.shape[1]]
    w = np.clip((r - np.sqrt((xx - xy[0]) ** 2 + (yy - xy[1]) ** 2)) / 3.0, 0, 1)
    out = body.copy()
    out[..., 3] = (body[..., 3] * w).astype(np.uint8)
    return out


def prep():
    c, WB, wc, styles, necks = assemble()
    weaps = {}
    for cls in TAG:
        weaps[cls] = weapon_fits(cls, c)
        s, art, grip, fits = weaps[cls]
        beh = {}
        for d in range(8):
            x, y, ang, flip, _ = fits[d]
            tmp = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
            wl = place_art(tmp, art, grip, x, y, ang, flip)
            beh[d] = behind_of(c["cls"][cls]["bodies"][d], c["cls"][cls]["whole"][d], wl)
        c["cls"][cls]["behind"] = beh
        print(cls, "weapon scale %.2f" % s, {d: (round(f[0]), round(f[1]), round(f[2]), f[3], beh[d], round(f[4], 1)) for d, f in fits.items()})
    return c, WB, wc, styles, necks, weaps


def check(out_png):
    c, WB, wc, styles, necks, weaps = prep()
    Y0, Y1 = 60, CH
    rows = [(cls, OWN_STYLE[cls], None) for cls in ("warrior", "mechanic")]
    hair_rows = [(cls, si) for cls in ("warrior", "mechanic", "archer") for si in range(4)]
    out = Image.new("RGBA", (CW * 8, (Y1 - Y0) * len(rows)), (214, 196, 160, 255))
    dr = ImageDraw.Draw(out)
    for r, (cls, si, _) in enumerate(rows):
        for d in range(8):
            cell = compose_cls(cls, d, c, WB, wc, styles, necks, si, weaps.get(cls)).crop((0, Y0, CW, Y1))
            out.alpha_composite(cell, (d * CW, r * (Y1 - Y0)))
        dr.text((4, r * (Y1 - Y0) + 4), cls, fill=(0, 0, 0, 255))
    out.save(out_png)
    hp = out_png.replace(".png", "-hair.png")
    hout = Image.new("RGBA", (CW * 2 * len(styles), (Y1 - Y0) * 2), (214, 196, 160, 255))
    dr = ImageDraw.Draw(hout)
    for r, cls in enumerate(("warrior", "mechanic")):
        for si in sorted(styles):
            for j, d in enumerate((0, 2)):
                cell = compose_cls(cls, d, c, WB, wc, styles, necks, si, weaps.get(cls)).crop((0, Y0, CW, Y1))
                hout.alpha_composite(cell, ((si * 2 + j) * CW, r * (Y1 - Y0)))
                dr.text(((si * 2 + j) * CW + 4, r * (Y1 - Y0) + 4), "%s %s d%d" % (cls, STYLE_NAMES[si], d), fill=(0, 0, 0, 255))
    hout.save(hp)
    print("wrote", out_png, hp)


def install(root):
    res = os.path.join(root, "Assets/Resources")
    c, WB, wc, styles, necks, weaps = prep()
    os.makedirs(os.path.join(res, HEADS), exist_ok=True)
    for si in sorted(styles):
        strip = np.zeros((CH, CW * 8, 4), np.uint8)
        mstrip = np.zeros_like(strip)
        for d in range(8):
            strip[:, d * CW:(d + 1) * CW], mstrip[:, d * CW:(d + 1) * CW] = styles[si][d]
        Image.fromarray(strip).save(os.path.join(res, HEADS, "head-%d.png" % si))
        Image.fromarray(mstrip).save(os.path.join(res, HEADS, "head-%d-mask.png" % si))

    have = list(range(4))  # head-3 Messy is written by Tools/build-archer-v62-skin.py install (run after this tool)

    def hair_list(cls):
        order = [OWN_STYLE[cls]] + [s for s in have if s != OWN_STYLE[cls]]
        return [{"style": i, "name": STYLE_NAMES[s], "sheet": HEADS + "head-%d" % s, "mask": HEADS + "head-%d-mask" % s,
                 "cellW": CW, "cellH": CH, "ax": NX, "ay": float(CHIN), "refW": 1} for i, s in enumerate(order)]
    for cls in TAG:
        skin = "Data/classes/%s/test-skins/trickster-baked/" % cls
        sheets = "Sprites/classes/%s/body/trickster-baked/" % cls
        base = os.path.join(res, sheets)
        for sub in ("", "collar", "hand"):
            os.makedirs(os.path.join(base, sub), exist_ok=True)
        body = np.zeros((CH * 8, CW, 4), np.uint8)
        col, hand = np.zeros_like(body), np.zeros_like(body)
        s, art, grip, fits = weaps[cls]
        part, sheet, _, _ = WEAPON[cls]
        for d in range(8):
            b = c["cls"][cls]["bodies"][d]
            body[d * CH:(d + 1) * CH] = b
            col[d * CH:(d + 1) * CH] = collar_cell(b, stubs_of(styles, d), necks[cls][d])
            if not c["cls"][cls]["behind"][d]:
                hand[d * CH:(d + 1) * CH] = fist(b, fits[d][:2])
        Image.fromarray(body).save(os.path.join(base, "idle.png"))
        Image.fromarray(col).save(os.path.join(base, "collar/idle.png"))
        Image.fromarray(hand).save(os.path.join(base, "hand/idle.png"))
        wsheet = "Sprites/classes/%s/weapons/trickster-baked/%s-v62" % (cls, os.path.basename(sheet))
        Image.fromarray(art).save(os.path.join(res, wsheet + ".png"))
        Image.fromarray(art[:, ::-1].copy()).save(os.path.join(res, wsheet + "-flip.png"))
        weapons = [{"part": part, "sheet": wsheet, "gx": round(grip[0], 1), "gy": round(grip[1], 1), "overHand": False, "view": 0, "item": 0},
                   {"part": part, "sheet": wsheet + "-flip", "gx": round(art.shape[1] - grip[0], 1), "gy": round(grip[1], 1), "overHand": False,
                    "view": 1, "item": 0}]
        grips = []
        heads = []
        for d in range(8):
            x, y, ang, flip, _ = fits[d]
            grips.append({"part": part, "anim": "idle", "dir": d, "f": 0, "x": round(float(x), 1), "y": round(float(y), 1), "angle": int(round(ang)),
                          "behind": bool(c["cls"][cls]["behind"][d]), "flip": False, "view": 1 if flip else 0})
            nx, ny = necks[cls][d]
            heads.append({"anim": "idle", "dir": d, "f": 0, "x": round(nx, 1), "y": round(ny, 1), "w": 1, "angle": 0})
        bj = {"note": "V6.2 %s layered idle (Tools/build-male-v62-skins.py): headless weaponless body + collar, shared male heads male-v62 on "
                      "head[] (the neck point of the drawn neck stub), weapon on grips." % cls,
              "cellW": CW, "cellH": CH, "feetY": SOLE, "bodyPx": 396.73, "sheets": sheets, "anims": [{"name": "idle", "frames": 1}], "head": heads}
        own = OWN_STYLE[cls]
        ramp = RAMP.get(cls) or ramp_of(c["cls"][cls]["heads"][0], hair_mask(c["cls"][cls]["heads"][0]), c["cls"][cls]["whole"][0])
        cj = {"note": "V6.2 %s layered idle skin, installed in a build copy (H = hairstyle of the shared male set, Shift+H = colour)." % cls,
              "body": skin + "body", "fixedOutfit": True, "hair": hair_list(cls), "headgear": [], "face": [], "hairRamp": ramp,
              "weapons": weapons, "grips": grips}
        with open(os.path.join(res, skin, "body.json"), "w", encoding="utf-8") as fh:
            json.dump(bj, fh, indent=1)
        with open(os.path.join(res, skin, "class.json"), "w", encoding="utf-8") as fh:
            json.dump(cj, fh, indent=1)
        print("installed", cls, "hairRamp", ramp)
    # Warrior: same shared heads, head[] = the neck point of each frame, collar from all 4 styles' stubs
    skin = os.path.join(res, "Data/classes/warrior/test-skins/trickster-baked/")
    with open(skin + "body.json", encoding="utf-8") as fh:
        bj = json.load(fh)
    for h in bj["head"]:
        p = 0 if h["anim"] == "idle" else h["f"] if h["anim"] == "walk" else WB.G.POSE_OF_FRAME[h["f"]]
        nx, ny = warrior_necks(WB, wc, h["anim"], h["dir"], p)
        h["x"], h["y"] = round(nx, 1), round(ny, 1)
    with open(skin + "body.json", "w", encoding="utf-8") as fh:
        json.dump(bj, fh, indent=1)
    with open(skin + "class.json", encoding="utf-8") as fh:
        cj = json.load(fh)
    cj["hair"] = hair_list("warrior")
    with open(skin + "class.json", "w", encoding="utf-8") as fh:
        json.dump(cj, fh, indent=1)
    wbase = os.path.join(res, "Sprites/classes/warrior/body/trickster-baked/collar/")
    for anim, n in (("idle", 1), ("walk", WB.WK.FRAMES), ("attack", WB.G.FRAMES)):
        sh = np.zeros((CH * 8, CW * n, 4), np.uint8)
        for d in range(8):
            for f in range(n):
                body, _, _ = WB.frame(wc, anim, d, f)
                p = 0 if anim == "idle" else f if anim == "walk" else WB.G.POSE_OF_FRAME[f]
                sh[d * CH:(d + 1) * CH, f * CW:(f + 1) * CW] = collar_cell(body, stubs_of(styles, d), warrior_necks(WB, wc, anim, d, p))
        Image.fromarray(sh).save(os.path.join(wbase, anim + ".png"))
    print("installed shared male heads + Warrior rewire under", res)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "check":
        check(sys.argv[2])
    elif cmd == "install":
        install(sys.argv[2])
    else:
        print(__doc__)
