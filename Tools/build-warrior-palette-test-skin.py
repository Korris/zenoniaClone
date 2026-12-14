"""Warrior PALETTE TEST skin "greatsword-palette-test" (12/12/2026): ChatGPT redraw of the greatsword idle DOWN in the global master palette
(docs/reference/art-direction/master-palette/), installed as a separate test skin; the approved `greatsword` skin is never written.

Source (Assets/ArtLibrary/classes/warrior/greatsword/palette-test/src/, flat #00FF00, same framing):
  warrior-palette-A-chatgpt.png  whole look incl. ChatGPT's new greatsword
  warrior-palette-B-chatgpt.png  the same picture, only the sword removed (empty fists)

usage: python Tools/build-warrior-palette-test-skin.py fit|write|check [RES] [OUT.png]
  fit    key A / B, scale B to the installed idle-down (mean of hair top -> sole and chin -> sole), sole on row 498, feet centre on the old
         feet centre; prints the numbers and writes palette-test/fitted/{body-cell,sword}.png + fit.json
  write  (needs fit) copies Data/.../test-skins/greatsword + Sprites/.../body/greatsword to "greatsword-palette-test", then ONLY idle dir 0:
         body row 0 = fitted B (head painted in), collar / hand row 0 cleared, head anchor idle/0/0 removed (no shared head on top; wings
         also skip that frame), weapon grip idle/0/0 -> view 90 = the sword cut from A (A pixels where B is key, + big A/B differences next to
         them), drawn in FRONT of the body at angle 0 (reproduces A), for every tier item 0-9. Every other dir / anim = the old greatsword art.
  check  OUT.png: old (left) vs new (right) idle-down composed like the game, 3x, V6.2 lines; prints sole / chin / B / eye spacing.
Select in game: dev-start.json "warriorTestSkin": "greatsword-palette-test" (a dev-start.json next to the exe overrides the bundled one).
"""
import json, os, shutil, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import trickster_paperdoll_key as K  # noqa: E402
import warrior_greatsword_compose as WC  # noqa: E402
import v6_face_measure as FM  # noqa: E402

REPO = os.path.dirname(HERE)
SRC = os.path.join(REPO, "Assets/ArtLibrary/classes/warrior/greatsword/palette-test")
OLD, NEW = "greatsword", "greatsword-palette-test"
CW, CH, FEET = 406, 510, 498
SWORD_VIEW = 90
SWORD_SHEET = "Sprites/classes/warrior/weapons/greatsword-palette-test/sword-idle-down"
# (A with sword, B without) per art set; fitted files are palette-test/fitted/{body-cell,sword,fit}-<set>.*
SETS = {"sharp": ("warrior-palette-A-chatgpt.png", "warrior-palette-B-chatgpt.png"),
        "soft": ("warrior-palette-soft-A-chatgpt.png", "warrior-palette-soft-B-chatgpt.png"),
        "softfinal": ("warrior-softfinal-A-chatgpt.png", "warrior-softfinal-B-chatgpt.png"),
        # 14/12 `--soft-cel` DEMO (Tools/build-soft-cel-demo.py, ChatGPT "Soft Cel V2.0" 40 %): edit of the in-game idle-down (silver hair), own skin
        "softcel": ("warrior-softcel-A-chatgpt.png", "warrior-softcel-B-chatgpt.png")}
# set -> (skin name, sword sheet) when it is not the palette test skin; the soft-cel skin keeps the idle/0/0 head anchor with w 0 (head
# invisible, the wings still ride the neck anchor like every other frame)
OWN_SKIN = {"softcel": ("greatsword-soft-cel", "Sprites/classes/warrior/weapons/greatsword-soft-cel/sword-idle-down")}
V62 = [("hair top", 113), ("eye", 228), ("chin", 257), ("shoulder", 279), ("waist", 329), ("crotch", 382), ("knee", 430), ("shoe top", 437), ("sole", 497)]


def keyed(name):
    rgb = np.array(Image.open(os.path.join(SRC, "src", name)).convert("RGB"))
    alpha, col, _, _ = K.key_layers(rgb)
    rgba, _ = K.drop_small(K.to_rgba(alpha, col), 40)
    # small ENCLOSED key pockets (gap between hair tip and neck, between arm and coat) are not flood-filled: the art has no key green,
    # so a clearly green pixel is background, and a faintly green rim pixel gets G clamped (despill)
    c = rgb.astype(int)
    hard = (c[..., 1] > 150) & (c[..., 1] > np.maximum(c[..., 0], c[..., 2]) + 60)
    hard = ndimage.binary_dilation(hard, iterations=1) & (c[..., 1] > np.maximum(c[..., 0], c[..., 2]) + 25)
    rgba[hard] = 0
    rgba, n = olive_pockets(despill(rgba), c)
    print("key %s: olive pocket px fixed %d" % (name, n))
    return rgba, rgb.astype(int)


def despill(rgba):
    """Run on the keyed source AND again after the LANCZOS downscale (resampling re-mixes the pocket rims)."""
    rgba = rgba.copy()
    g = rgba[..., 1].astype(int); mx = np.maximum(rgba[..., 0], rgba[..., 2]).astype(int)
    rgba[..., 1] = np.where((rgba[..., 3] > 0) & (g > mx), mx, g).astype(np.uint8)  # no art hue has G above both R and B (red / gold / skin / brown / blue)
    # olive rim of those pockets (dark outline x key mix, G ~ R, B low) within 2 px of a hole: back to the outline's dark red-brown
    r, g = rgba[..., 0].astype(float), rgba[..., 1].astype(float)
    rim = ndimage.binary_dilation(rgba[..., 3] < 60, iterations=2) & (rgba[..., 3] > 0) & (np.maximum(r, g) < 140) & (g > 0.7 * r)
    rgba[..., 1] = np.where(rim, 0.55 * r, g).astype(np.uint8)
    return rgba


def olive_pockets(rgba, src):
    """Enclosed key pocket kept OPAQUE as dark olive (soft set: glove / sleeve gap, ~100,100,42): dark pixels with G ~ R and low B within
    4 px of a green-dominant SOURCE pixel -> dark brown (G = 0.6 R). Limited to pockets: olive-ish art elsewhere is left alone."""
    greenish = src[..., 1] > np.maximum(src[..., 0], src[..., 2]) + 5  # soft set pocket is painted olive (100,112,42), not key green
    r, g, b = [rgba[..., i].astype(float) for i in range(3)]
    olive = (rgba[..., 3] > 0) & (r < 150) & (g > 0.85 * r) & (b < 0.65 * g) & ndimage.binary_dilation(greenish, iterations=4)
    rgba[..., 1] = np.where(olive, 0.6 * r, g).astype(np.uint8)
    return rgba, int(olive.sum())


def landmarks(rgba, head_rows):
    """(top row, sole row, chin row, feet centre x) of a whole figure; chin by v6_face_measure on the rows above head_rows."""
    op = rgba[..., 3] > 128
    ys = np.nonzero(op.any(1))[0]
    head = rgba.copy()
    head[head_rows:] = 0
    m = FM.measure(rgba, head, "warrior")
    feet = op[ys[-1] - 30:ys[-1] + 1]
    fx = np.nonzero(feet.any(0))[0]
    return int(ys[0]), int(ys[-1]), int(m["chin"]), (fx[0] + fx[-1]) / 2.0, m


def old_cell(res):
    return np.array(WC.compose(res, OLD, "idle", 0, 0, weapon=False))


def fit(res, kind):
    nameA, nameB = SETS[kind]
    B, rgbB = keyed(nameB)
    A, rgbA = keyed(nameA)
    if B.shape != A.shape or kind in ("soft", "softcel"):  # softfinal B measured aligned to A (phase corr. -0.26, +0.37 px): no warp
        B = register(A, B)  # soft B: other canvas / framing / scale (Sổ lỗi 12/12)
        rgbB = B[..., :3].astype(int)
    t0, s0, c0, f0, _ = landmarks(old_cell(res), 300)
    tb, sb, cb, fb, _ = landmarks(B, int(tb_guess(B)))
    k_top, k_chin = (s0 - t0) / float(sb - tb), (s0 - c0) / float(sb - cb)
    k = (k_top + k_chin) / 2.0
    if kind != "sharp":
        # soft watercolour: v6 skin detector also takes the pale hair as skin => chin read ~150 px too high (Sổ lỗi 12/12):
        # scale by hair top -> sole only; the chin is read by eye on the check sheet (sharp set: both scales agreed within 0.7 %)
        k = k_top
    print("old: top %d chin %d sole %d feet-x %.1f | B src: top %d chin %d sole %d feet-x %.1f" % (t0, c0, s0, f0, tb, cb, sb, fb))
    print("scale hair->sole %.4f, chin->sole %.4f (diff %.1f %%) -> k %.4f" % (k_top, k_chin, 100 * abs(k_top - k_chin) / k, k))
    # sword = A pixels where B is key, plus clear A/B differences touching that region (hilt bits between the fists)
    opA, opB = A[..., 3] > 0, B[..., 3] > 128
    only = opA & ~opB
    lab, n = ndimage.label(only)
    sz = ndimage.sum(only, lab, range(1, n + 1))
    only = lab == int(np.argmax(sz)) + 1  # the blade, guard and pommel are one piece
    diff = (np.abs(rgbA - rgbB).max(2) > 40) & opA & ndimage.binary_dilation(only, iterations=6)
    sword = A.copy()
    sword[~(only | diff)] = 0
    W = int(round(A.shape[1] * k)); H = int(round(A.shape[0] * k))
    scale = lambda a: np.array(Image.fromarray(a).resize((W, H), Image.LANCZOS))
    Bs, Ss = despill(scale(B)), despill(scale(sword))
    dx, dy = int(round(f0 - fb * k)), int(round(s0 - sb * k))  # source -> cell offset
    # alpha_composite on a canvas covering both (paste with a mask would square the edge alpha); then crop the cell
    ox, oy = -min(0, dx), -min(0, dy)
    big = Image.new("RGBA", (max(CW, dx + W) + ox, max(CH, dy + H) + oy))
    big.alpha_composite(Image.fromarray(Bs), (dx + ox, dy + oy))
    body = big.crop((ox, oy, ox + CW, oy + CH))
    ys, xs = np.nonzero(Ss[..., 3] > 0)
    x0, y0 = xs.min(), ys.min()
    cut = Image.fromarray(Ss[y0:ys.max() + 1, x0:xs.max() + 1])
    gx, gy = 150.9, 356.7  # keep the old grip point; the art's own grip offset places it exactly where A has it
    out = os.path.join(SRC, "fitted"); os.makedirs(out, exist_ok=True)
    body.save(os.path.join(out, "body-cell-%s.png" % kind)); cut.save(os.path.join(out, "sword-%s.png" % kind))
    js = dict(k=k, dx=dx, dy=dy, grip=[gx, gy], sword_gx=gx - (dx + x0), sword_gy=gy - (dy + y0), old=[t0, c0, s0], src=[tb, cb, sb])
    json.dump(js, open(os.path.join(out, "fit-%s.json" % kind), "w"), indent=1)
    ab = np.array(body)[..., 3]
    lost = int((Bs[..., 3] > 0).sum() - (ab > 0).sum())
    print("body cell bbox x", np.nonzero((ab > 128).any(0))[0][[0, -1]], "y", np.nonzero((ab > 128).any(1))[0][[0, -1]], "clipped px", lost)
    print("sword art %dx%d grip (%.1f, %.1f)" % (cut.width, cut.height, js["sword_gx"], js["sword_gy"]))


def warp(rgba, s, tx, ty, size):
    """rgba scaled by s then moved by (tx, ty) onto a size canvas; bicubic on PREMULTIPLIED colour (no key-black fringe)."""
    a = rgba[..., 3:4].astype(float) / 255.0
    pm = np.concatenate([rgba[..., :3] * a, rgba[..., 3:4]], 2).astype(np.uint8)
    im = Image.fromarray(pm).transform(size, Image.AFFINE, (1 / s, 0, -tx / s, 0, 1 / s, -ty / s), resample=Image.BICUBIC)
    o = np.array(im).astype(float)
    al = np.maximum(o[..., 3:4], 1e-3) / 255.0
    o[..., :3] = np.clip(o[..., :3] / al, 0, 255)
    o[o[..., 3] == 0, :3] = 0
    return o.astype(np.uint8)


def register(A, B):
    """Similarity (scale + shift; ChatGPT does not rotate) putting B on A, fitted on the figure ABOVE the sword (head + torso rows):
    coarse from the hair top + head-row centre, then a Dice search at 1/4 res and a ±3 px / ±0.5 % search at full res."""
    mA, mB = A[..., 3] > 128, B[..., 3] > 128

    def head(m):
        ys = np.nonzero(m.any(1))[0]
        band = m[ys[0]:ys[0] + int(0.25 * (ys[-1] - ys[0]))]
        xs = np.nonzero(band.any(0))[0]
        return ys[0], (xs[0] + xs[-1]) / 2.0, xs[-1] - xs[0]
    ta, ca, wa = head(mA)
    tb, cb, wb = head(mB)
    ybB = np.nonzero(mB.any(1))[0][-1]
    s0 = wa / float(wb)
    rows = (ta, int(ta + 0.55 * (ybB - tb) * s0))  # head + torso of A: the guard starts lower
    # params: scale s about B's head-top centre, plus extra shift (ex, ey); tx = ca - cb*s + ex, ty = ta - tb*s + ey
    mb4 = np.dstack([mB.astype(np.uint8) * 255] * 4)
    a_win = mA[rows[0]:rows[1]]
    best = (-1.0, s0, 0, 0)
    for q, scales, shifts in ((4, s0 * np.arange(0.96, 1.0401, 0.005), range(-24, 25, 4)), (1, None, range(-3, 4))):
        base = best
        if q == 1:
            scales = base[1] * np.arange(0.995, 1.0051, 0.001)
        for s in scales:
            wm = warp(mb4, s, ca - cb * s + base[2], ta - tb * s + base[3], (A.shape[1], A.shape[0]))[..., 3] > 128
            for dx in shifts:
                for dy in shifts:
                    b_ = np.roll(np.roll(wm, dy, 0), dx, 1)[rows[0]:rows[1]][::q, ::q]
                    a_ = a_win[::q, ::q]
                    dice = 2.0 * (a_ & b_).sum() / max(1, a_.sum() + b_.sum())
                    if dice > best[0]:
                        best = (dice, s, base[2] + dx, base[3] + dy)
    dice, s, ex, ey = best
    tx, ty = ca - cb * s + ex, ta - tb * s + ey
    print("register B->A: scale %.4f shift (%.1f, %.1f), Dice on head+torso rows %d-%d = %.4f" % (s, tx, ty, rows[0], rows[1], dice))
    return despill(warp(B, s, tx, ty, (A.shape[1], A.shape[0])))


def tb_guess(B):
    """Row a bit under the chin in the source (head rows for the chin finder): 47 % of the figure height from the top."""
    ys = np.nonzero((B[..., 3] > 128).any(1))[0]
    return ys[0] + 0.47 * (ys[-1] - ys[0])


def _row0(path, cell=None):
    im = Image.open(path).convert("RGBA")
    im.paste(Image.new("RGBA", (CW, CH)), (0, 0))
    if cell is not None:
        im.paste(cell, (0, 0))
    im.save(path)


def write(res, kind):
    global NEW, SWORD_SHEET
    if kind in OWN_SKIN:
        NEW, SWORD_SHEET = OWN_SKIN[kind]
    fdir = os.path.join(SRC, "fitted")
    fj = json.load(open(os.path.join(fdir, "fit-%s.json" % kind)))
    d_old, d_new = [os.path.join(res, "Data/classes/warrior/test-skins", s) for s in (OLD, NEW)]
    s_old, s_new = [os.path.join(res, "Sprites/classes/warrior/body", s) for s in (OLD, NEW)]
    for a, b in ((d_old, d_new), (s_old, s_new)):
        if os.path.exists(b):
            shutil.rmtree(b)
        shutil.copytree(a, b, ignore=shutil.ignore_patterns("*.meta"))
    _row0(os.path.join(s_new, "idle.png"), Image.open(os.path.join(fdir, "body-cell-%s.png" % kind)))
    _row0(os.path.join(s_new, "collar/idle.png")); _row0(os.path.join(s_new, "hand/idle.png"))
    sw = os.path.join(res, SWORD_SHEET + ".png"); os.makedirs(os.path.dirname(sw), exist_ok=True)
    shutil.copy(os.path.join(fdir, "sword-%s.png" % kind), sw)
    b = json.load(open(os.path.join(d_new, "body.json"), encoding="utf-8"))
    b["note"] = ("PALETTE TEST (12/12/2026, Tools/build-warrior-palette-test-skin.py, set '%s'): idle dir 0 = ChatGPT master-palette redraw, "
                 "head painted in (no head anchor); everything else = greatsword." % kind)
    b["sheets"] = "Sprites/classes/warrior/body/%s/" % NEW
    if kind in OWN_SKIN:
        for h in b["head"]:
            if h["anim"] == "idle" and h["dir"] == 0:
                h["w"] = 0  # head painted in: scale 0, anchor kept for the wings
    else:
        b["head"] = [h for h in b["head"] if not (h["anim"] == "idle" and h["dir"] == 0)]
    c = json.load(open(os.path.join(d_new, "class.json"), encoding="utf-8"))
    c["note"] = "Warrior palette test skin (dev-start warriorTestSkin \"%s\"): greatsword + idle-down redraw with its own sword (view %d)." % (NEW, SWORD_VIEW)
    c["body"] = "Data/classes/warrior/test-skins/%s/body" % NEW
    c["weapons"] = [w for w in c["weapons"] if w.get("view", 0) != SWORD_VIEW]
    c["weapons"] += [dict(part="weapon", sheet=SWORD_SHEET, gx=round(fj["sword_gx"], 1), gy=round(fj["sword_gy"], 1), overHand=False, view=SWORD_VIEW, item=i)
                     for i in range(10)]  # every tier: Weapon() looks up (view, item) before the tier's view-0 art
    for g in c["grips"]:
        if g["part"] == "weapon" and g["anim"] == "idle" and g["dir"] == 0:
            g.update(x=fj["grip"][0], y=fj["grip"][1], angle=0.0, behind=False, flip=False, view=SWORD_VIEW)
    if kind in OWN_SKIN:
        # wings worn (the demo build wears wings 3): standing still draws "hover", not "idle" (HeroRenderer.HoverAnim) => hover dir 0
        # = the same redrawn idle-down cell, head anchor w 0 and the redraw's sword grip, so the redraw shows with or without wings
        _row0(os.path.join(s_new, "hover.png"), Image.open(os.path.join(fdir, "body-cell-%s.png" % kind)))
        _row0(os.path.join(s_new, "collar/hover.png")); _row0(os.path.join(s_new, "hand/hover.png"))
        idle_h = next(h for h in b["head"] if h["anim"] == "idle" and h["dir"] == 0)
        for h in b["head"]:
            if h["anim"] == "hover" and h["dir"] == 0:
                h.update(x=idle_h["x"], y=idle_h["y"], w=0, angle=0)
        for g in c["grips"]:
            if g["part"] == "weapon" and g["anim"] == "hover" and g["dir"] == 0:
                g.update(x=fj["grip"][0], y=fj["grip"][1], angle=0.0, behind=False, flip=False, view=SWORD_VIEW)
    for p, o in ((os.path.join(d_new, "body.json"), b), (os.path.join(d_new, "class.json"), c)):
        with open(p, "w", encoding="utf-8") as fh:
            json.dump(o, fh, indent=1, ensure_ascii=False)
    print("installed", d_new, s_new, sw)


def check(res, out):
    cells = []
    for skin in (OLD, NEW):
        im = WC.compose(res, skin, "idle", 0, 0, pad=200)
        flat = Image.new("RGBA", im.size, (214, 196, 160, 255)); flat.alpha_composite(im)
        cells.append(flat.crop((200 - 170, 200 + 40, 200 + 430, 200 + 560)))
        a = np.array(WC.compose(res, skin, "idle", 0, 0, weapon=False))
        t, s, ch, fx, m = landmarks(a, 300)
        print("%-24s top %d chin %d sole %d B %d eye %.0f spacing %s (V6.2: sole 497 +-3, chin 257 +-5, B 240 +-5, spacing 50 +-6)" % (skin, t, ch, s, s - ch, m["eye"], m["spacing"]))
    W, H = cells[0].size
    sheet = Image.new("RGB", (W * 2 * 3, H * 3))
    for i, cimg in enumerate(cells):
        sheet.paste(cimg.convert("RGB").resize((W * 3, H * 3), Image.NEAREST), (i * W * 3, 0))
    d = ImageDraw.Draw(sheet)
    for name, y in V62:
        yy = (y - 40) * 3
        d.line([(0, yy), (sheet.width, yy)], fill=(0, 0, 0) if name == "sole" else (200, 0, 200), width=1)
        d.text((4, yy - 12), "%s %d" % (name, y), fill=(60, 0, 60))
    d.text((8, 8), "OLD greatsword", fill=(0, 0, 0)); d.text((W * 3 + 8, 8), "NEW greatsword-palette-test", fill=(0, 0, 0))
    sheet.save(out)
    print(out)


if __name__ == "__main__":
    cmd, arg = sys.argv[1], sys.argv[2]  # fit SET / write SET / check OUT.png
    res = sys.argv[3] if len(sys.argv) > 3 else os.path.join(REPO, "Assets/Resources")
    {"fit": lambda: fit(res, arg), "write": lambda: write(res, arg), "check": lambda: check(res, arg)}[cmd]()
