"""Astral Kin Warrior WALK as layers (14/12/2026; user: one shared walking body per class, head + ears and tail per race).

Sources (ChatGPT Tan Pham, chat https://chatgpt.com/c/6b1fcbb5-7d68-83ec-9af0-3a09e8e461c5), Assets/ArtLibrary/astral-kin/walk/<dir>/:
  body.png   2 x 4 cells (384 x 512) on #FF00FF: the shared Warrior body walking, NO head, NO tail (ChatGPT edit of the approved whole
             lion walk whole.png, marker leg repainted)
  heads.png  ChatGPT edit of the approved idle sheet (sheets/warrior.png): only the three heads (lion / rabbit / fox) + a short neck stub,
             same size and place as the idle
  tails.png  same, only the three tails
Size rule: the head and tail layers are registered onto the approved idle sheet, so they are the idle heads / tails at the idle
scale (game px = idle sheet px * G, G as Tools/build-astral-kin-figures.py: lion 400 cell px tall). The body is scaled by its torso
(collar star .. belt gem template of the idle, one scale for the whole walk) so the body equals the idle body; the per-frame neck and
hip anchors are the idle neck / hip points carried by the same torso match, so head-on-collar sits exactly as on the idle.

Outputs:
  Resources/Sprites/astral-kin/walk/body/warrior-walk-<dir>.png      1 row x 8 cells (CW x CH)
  Resources/Sprites/astral-kin/walk/heads/warrior-<race>-<dir>.png   head + ears (one image, used for every walk frame of that dir)
  Resources/Sprites/astral-kin/walk/tails/warrior-<race>-<dir>.png
  Resources/Data/astral-kin/warrior-walk.json                        cells, ppu, per-frame neck / hip anchors, head / tail pivots
usage: python Tools/build-astral-kin-walk.py write [dir]     (dir: down)
       python Tools/build-astral-kin-walk.py check OUT_DIR    composites per race + neck strip vs idle + measured deltas
"""
import json
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from trickster_paperdoll_key import key_layers  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ART = os.path.join(ROOT, "Assets", "ArtLibrary", "astral-kin")
SRC = os.path.join(ART, "walk")
IDLE_SHEET = os.path.join(ART, "sheets", "warrior.png")
OUT_SPR = os.path.join(ROOT, "Assets", "Resources", "Sprites", "astral-kin", "walk")
OUT_DAT = os.path.join(ROOT, "Assets", "Resources", "Data", "astral-kin")
RACES = ["lion", "rabbit", "fox"]
# idle sheet (sheets/warrior.png) facts, lion: hair top 226, chin 452, sole 777, feet centre x 334.5 (Tools/build-astral-kin-figures.py
# scales the lion to 400 cell px: G = game px per idle-sheet px)
G = 400.0 / (777 - 226 + 1)
IDLE_SOLE = 777
RACE_FEET_X = {"lion": 334.5, "rabbit": 761.5, "fox": 1220.0}  # figures() feet centres in the idle sheet
TORSO = (290, 410, 465, 600)      # x0, x1, y0, y1 in the lion idle: star pin, cross straps, belt gem (arms excluded)
NECK = (None, 452)                # x filled from the head layer's neck stub; y = idle chin
HIP = (334.5, 572)                # belt centre of the lion idle = tail anchor
CW, CH, SOLE_ROW = 420, 470, 460  # game cell, feet centre at CW / 2, median sole on SOLE_ROW
PPU = 396.73 / 20.5 / 1.5         # = lineup.json ppu (hero cell ppu / SIZE_K): same on-screen size as the idle figures
TAIL_FRONT = {}                   # all tails behind the body (ChatGPT review 14/12: rabbit tail in front read as a belt accessory)
TAIL_SHIFT = {"rabbit": (8.0, -3.0)}  # game px: ChatGPT review 14/12, rabbit tail 6-10 px to image-right, 2-4 px up, more behind the hip
BOB = [0, 2, -2, -1, 0, 2, -2, -1]   # game px per walk frame (y down): low on the weight frames F2 / F6, high when the free leg passes (F3 / F7)
BODY_HUE_SHIFT = -14.0  # see hue_grade
CHIN_Y = {"lion": 452, "rabbit": 458, "fox": 457}  # heads.png chin rows (3x ruler crops)
CHIN_X = {"lion": 348.0, "rabbit": 757.0, "fox": 1203.0}  # heads.png: mouth / chin centre x (3x ruler crops); the head pivot. The lion neck stub ChatGPT drew sits 13 px LEFT of the face centre, so the stub is not the pivot (14/12 neck bug)
STUB_X = {"lion": 335.0, "rabbit": 759.5, "fox": 1208.5}  # heads.png (down): neck stub centre x, chins at 452 / 458 / 457     # rabbit cotton tail sits on the hip in front of the cape in the approved idle (down)


def key_rgba(path):
    """Flat #FF00FF key + rim despill (as build-astral-kin-figures.figures)."""
    rgb = np.asarray(Image.open(path).convert("RGB"))
    alpha, col, _g, _r = key_layers(rgb)
    rgba = np.dstack([np.clip(col, 0, 255), alpha * 255.0]).astype(np.uint8)
    c = rgba.astype(int)
    near = ndimage.binary_dilation(alpha < 0.5, iterations=3)
    hot = (c[..., 0] > 200) & (c[..., 2] > 150) & (c[..., 1] < 110) & (np.abs(c[..., 0] - c[..., 2]) < 90)
    pure = (c[..., 0] > 220) & (c[..., 2] > 160) & (c[..., 1] < 80) & (np.abs(c[..., 0] - c[..., 2]) < 90)
    rgba[(hot & near) | pure, 3] = 0
    ex = np.clip(np.minimum(c[..., 0], c[..., 2]) - c[..., 1] - 30, 0, 255) * near
    for ch in (0, 2):
        rgba[..., ch] = np.clip(c[..., ch] - ex, 0, 255).astype(np.uint8)
    return rgba


def gray(rgba):
    return cv2.cvtColor(np.ascontiguousarray(rgba[..., :3]), cv2.COLOR_RGB2GRAY).astype(np.float32)


def match(g, tpl, scales):
    best = (-1.0, 1.0, 0, 0)
    for s in scales:
        t = cv2.resize(tpl, None, fx=s, fy=s, interpolation=cv2.INTER_AREA)
        if t.shape[0] >= g.shape[0] or t.shape[1] >= g.shape[1]:
            continue
        r = cv2.matchTemplate(g, t, cv2.TM_CCOEFF_NORMED)
        _, v, _, loc = cv2.minMaxLoc(r)
        if v > best[0]:
            best = (float(v), float(s), loc[0], loc[1])
    return best


def parts(rgba, n):
    """The n biggest blobs left to right (+ small bits to the nearest), each as a full-size rgba."""
    a = rgba[..., 3] > 25
    lab, k = ndimage.label(a)
    sizes = ndimage.sum(a, lab, range(1, k + 1))
    big = [i + 1 for i in np.argsort(sizes)[::-1][:n]]
    cx = {i: np.where(lab == i)[1].mean() for i in big}
    big.sort(key=lambda i: cx[i])
    owner = np.zeros_like(lab)
    for j, i in enumerate(big):
        owner[lab == i] = j + 1
    for i in range(1, k + 1):
        if i in big or sizes[i - 1] < 30:
            continue
        x = np.where(lab == i)[1].mean()
        owner[lab == i] = 1 + int(np.argmin([abs(x - cx[b]) for b in big]))
    out = []
    for j in range(n):
        f = rgba.copy()
        f[owner != j + 1] = 0
        out.append(f)
    return out


def register_to_idle(layer, idle, box):
    """Shift (+ tiny scale) of a layer made by editing the idle sheet; matched on box (x0, x1, y0, y1) of the idle."""
    x0, x1, y0, y1 = box
    tpl = gray(idle)[y0:y1, x0:x1]
    g = gray(layer)
    pad = 40
    sub = g[max(0, y0 - pad):y1 + pad, max(0, x0 - pad):x1 + pad]
    v, s, lx, ly = match(sub, tpl, np.arange(0.97, 1.031, 0.005))
    # layer point (X, Y) = (sx0 + lx + (x - x0) * s, ...) for idle point (x, y)
    sx0, sy0 = max(0, x0 - pad), max(0, y0 - pad)
    return dict(v=v, s=s, dx=sx0 + lx - x0 * s, dy=sy0 + ly - y0 * s)


def to_idle_frame(layer, reg):
    """Warp a layer into idle-sheet coordinates using reg (idle -> layer)."""
    s, dx, dy = reg["s"], reg["dx"], reg["dy"]
    M = np.array([[1 / s, 0, -dx / s], [0, 1 / s, -dy / s]], np.float32)
    return cv2.warpAffine(layer, M, (layer.shape[1], layer.shape[0]), flags=cv2.INTER_LINEAR, borderValue=(0, 0, 0, 0))


def premul_resize(rgba, k):
    a = rgba[..., 3:4].astype(np.float32) / 255.0
    pm = np.concatenate([rgba[..., :3].astype(np.float32) * a, a * 255.0], 2)
    h, w = rgba.shape[:2]
    r = cv2.resize(pm, (max(1, round(w * k)), max(1, round(h * k))), interpolation=cv2.INTER_AREA)
    al = np.clip(r[..., 3:4], 0, 255)
    col = np.where(al > 0, r[..., :3] / np.maximum(al / 255.0, 1e-6), 0)
    return np.concatenate([np.clip(col, 0, 255), al], 2).astype(np.uint8)


def despill_edges(rgba):
    """Remove the magenta key fringe left on soft hair / fur edges after resizing (ChatGPT review 14/12: 'tiny magenta remnants
    around some hair edges'): semi-transparent edge pixels whose R and B both clearly exceed G are key, drop them; a mild pull on
    the rest of the edge."""
    c = rgba.astype(int)
    a = c[..., 3]
    edge = (a > 0) & (a < 250)
    ex = np.minimum(c[..., 0], c[..., 2]) - c[..., 1]
    out = rgba.copy()
    out[edge & (ex > 45), 3] = 0
    pull = np.clip(ex - 15, 0, 255) * edge
    for ch in (0, 2):
        out[..., ch] = np.clip(c[..., ch] - pull, 0, 255).astype(np.uint8)
    return out


def crop_with_anchor(rgba, ax, ay):
    rgba = despill_edges(rgba)
    ys, xs = np.where(rgba[..., 3] > 0)
    x0, x1, y0, y1 = max(0, xs.min() - 2), xs.max() + 3, max(0, ys.min() - 2), ys.max() + 3
    return rgba[y0:y1, x0:x1], (ax - x0, ay - y0)


def layer_set(kind, src, idle, d, necks=None):
    """heads / tails: register each race onto the idle, return {race: (rgba game px, pivot game px)} + neck x."""
    lay = key_rgba(src)
    out, info = {}, {}
    for race, part in zip(RACES, parts(lay, 3)):
        fx = RACE_FEET_X[race]
        if kind == "heads":
            # cut the skin neck stub 3 px under the chin: the body's high stand collar shows there, as on the idle
            sx = int(STUB_X[race])
            part[CHIN_Y[race] + 3:, sx - 26:sx + 27] = 0
        if kind == "heads":
            box = (int(fx - 40), int(fx + 110), 330, 450)  # face: brows, eyes, mouth
        else:
            ys, xs = np.where(part[..., 3] > 0)
            box = (int(xs.min()), int(xs.max()), int(ys.min()), int(ys.max()))
        reg = register_to_idle(part, idle, box) if kind == "heads" else dict(v=1.0, s=1.0, dx=0.0, dy=0.0)
        if kind == "tails":
            # tails: register by the tail's own silhouette against the idle alpha around it (shift only)
            ia = idle[..., 3].astype(np.float32)
            pa = part[..., 3].astype(np.float32)
            x0, x1, y0, y1 = box
            pad = 30
            win = ia[max(0, y0 - pad):y1 + pad, max(0, x0 - pad):x1 + pad]
            best = (-1, 0, 0)
            t = pa[y0:y1, x0:x1]
            for ddy in range(-pad, pad + 1, 2):
                for ddx in range(-pad, pad + 1, 2):
                    yy, xx = pad + ddy, pad + ddx
                    if yy < 0 or xx < 0 or yy + t.shape[0] > win.shape[0] or xx + t.shape[1] > win.shape[1]:
                        continue
                    w = win[yy:yy + t.shape[0], xx:xx + t.shape[1]]
                    sc = float((np.minimum(w, t)).sum() / max(1.0, np.maximum(w, t).sum()))
                    if sc > best[0]:
                        best = (sc, ddx, ddy)
            reg = dict(v=best[0], s=1.0, dx=-float(best[1]), dy=-float(best[2]))
        warped = to_idle_frame(part, reg)
        if kind == "heads":
            # neck x = centre of the skin neck stub under the chin, read by eye on 3x ruler crops of heads.png (STUB_X, heads.png px),
            # taken into idle coordinates; y = the lion idle chin row for every race (keeps each head's idle height over the sole)
            ax, ay = (CHIN_X[race] - reg["dx"]) / reg["s"], float(NECK[1])
            piv = (ax - fx, ay - IDLE_SOLE)
        else:
            # tail anchored like the head: race neck x + (hip - lion neck) of the lion idle
            ax, ay = necks[race] + (HIP[0] - necks["lion"]), float(HIP[1])
        g = premul_resize(warped, G)
        img, (px, py) = crop_with_anchor(g, ax * G, ay * G)
        out[race] = (img, (round(px, 2), round(py, 2)))
        info[race] = dict(reg=reg, idlePivot=[round(ax, 1), round(ay, 1)])
    return out, info


def collar_opening(c):
    """Neck point of the headless down body: x = centre of the top 4 opaque rows (the rim of the high stand collar, the topmost
    part of the body), y = that rim row. (14/12 bug: the old 'biggest dark blob in the top 60 rows' grabbed a strap / shadow in F1 and
    put the neck 24 px off-centre; the neck-strip metric could not see it because it measured the head against that same anchor.)"""
    a = c[..., 3] > 128
    ys = np.where(a.any(1))[0]
    top = ys.min()
    xs = np.where(a[top:top + 4].any(0))[0]
    return (xs.min() + xs.max()) / 2.0, float(top)


CHIN_ABOVE_OPENING = 6   # walk px: chin sits this far above the opening's lower edge (idle: gold collar shows under the chin)
PLANTED = (1, 5)         # F2 / F6: weight on one foot, both soles down = the idle feet line


def hue_grade(rgba, shift=BODY_HUE_SHIFT, lo=215.0, hi=345.0, feather=20.0):
    """Pull ChatGPT's purple drift back to the idle blues: rotate hue by `shift` degrees for hues in [lo, hi] (feathered), sat > 0.12.
    Measured 14/12 on body v3 vs the lion idle: saturated cape hue 265 vs 252, dark vest / trousers 310 vs 295."""
    rgb = np.ascontiguousarray(rgba[..., :3])
    hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV_FULL).astype(np.float32)
    h = hsv[..., 0] * 360.0 / 256.0
    sat = hsv[..., 1] / 255.0
    wgt = np.clip((h - lo) / feather, 0, 1) * np.clip((hi - h) / feather, 0, 1) * np.clip((sat - 0.12) / 0.1, 0, 1)
    h2 = (h + shift * wgt) % 360.0
    hsv[..., 0] = h2 * 256.0 / 360.0
    out = rgba.copy()
    out[..., :3] = cv2.cvtColor(np.clip(hsv, 0, 255).astype(np.uint8), cv2.COLOR_HSV2RGB_FULL)
    return out


def body_frames(src):
    lay = hue_grade(key_rgba(src))
    H, W = lay.shape[:2]
    cw, ch = W // 4, H // 2
    cells = [lay[(i // 4) * ch:(i // 4 + 1) * ch, (i % 4) * cw:(i % 4 + 1) * cw] for i in range(8)]
    ops = [collar_opening(c) for c in cells]
    ok = [o for o in ops if o]
    med = (float(np.median([o[0] for o in ok])), float(np.median([o[1] for o in ok])))
    ops = [o if o else med for o in ops]
    soles = [float(np.where(c[..., 3] > 128)[0].max()) for c in cells]
    sole_ref = float(np.mean([soles[i] for i in PLANTED]))
    # scale: the idle torso (star pin, straps, belt gem) matched in every frame, median (walk px per idle px)
    x0, x1, y0, y1 = TORSO
    tpl = gray(key_rgba(IDLE_SHEET))[y0:y1, x0:x1]
    s = float(np.median([match(gray(c), tpl, np.arange(0.60, 0.80, 0.0025))[1] for c in cells]))
    return cells, ops, s, G / s, soles, sole_ref


def write(d="down"):
    src = os.path.join(SRC, d)
    idle = key_rgba(IDLE_SHEET)
    heads, hinfo = layer_set("heads", os.path.join(src, "heads.png"), idle, d)
    tails, tinfo = layer_set("tails", os.path.join(src, "tails.png"), idle, d, {r: hinfo[r]["idlePivot"][0] for r in RACES})
    cells, ops, s, k, soles, sole_ref = body_frames(os.path.join(src, "body.png"))
    neck_dx = hinfo["lion"]["idlePivot"][0] - RACE_FEET_X["lion"]  # idle: lion neck x - feet centre (idle px)
    sheet = np.zeros((CH, CW * 8, 4), np.uint8)
    frames = []
    for i, (c, op) in enumerate(zip(cells, ops)):
        g = premul_resize(c, k)
        # neck (opening centre) -> CW / 2 + neck_dx * G, planted sole -> SOLE_ROW
        gx0 = int(round(CW / 2 + neck_dx * G - op[0] * k))
        gy0 = int(round(SOLE_ROW - sole_ref * k))
        dst = sheet[:, i * CW:(i + 1) * CW]
        h, w = g.shape[:2]
        sx0, sy0 = max(0, -gx0), max(0, -gy0)
        tx0, ty0 = max(0, gx0), max(0, gy0)
        ww, hh = min(w - sx0, CW - tx0), min(h - sy0, CH - ty0)
        dst[ty0:ty0 + hh, tx0:tx0 + ww] = g[sy0:sy0 + hh, sx0:sx0 + ww]
        nx, ny = op[0], sole_ref - (IDLE_SOLE - NECK[1]) * s  # chin -> planted sole = idle; torso does not bob in these frames
        neck = [round(nx * k + gx0, 2), round(ny * k + gy0, 2)]
        hip = [round(neck[0] + (HIP[0] - hinfo["lion"]["idlePivot"][0]) * G, 2), round(neck[1] + (HIP[1] - NECK[1]) * G, 2)]
        if BOB[i]:  # whole-frame bob: body, and (through the anchors) head + tail move together
            dst[:] = np.roll(dst, BOB[i], axis=0)
            if BOB[i] > 0:
                dst[:BOB[i]] = 0
            else:
                dst[BOB[i]:] = 0
            neck[1] = round(neck[1] + BOB[i], 2)
            hip[1] = round(hip[1] + BOB[i], 2)
        cc = c.astype(int)
        blue = int(((cc[..., 2] > 200) & (cc[..., 0] < 60) & (cc[..., 1] < 110) & (cc[..., 3] > 128)).sum())
        frames.append(dict(f=i, neck=neck, hip=hip, bob=BOB[i], markerPx=blue, sole=round((soles[i] - sole_ref) * k + SOLE_ROW + BOB[i], 1)))
    os.makedirs(os.path.join(OUT_SPR, "body"), exist_ok=True)
    os.makedirs(os.path.join(OUT_SPR, "heads"), exist_ok=True)
    os.makedirs(os.path.join(OUT_SPR, "tails"), exist_ok=True)
    os.makedirs(OUT_DAT, exist_ok=True)
    Image.fromarray(sheet).save(os.path.join(OUT_SPR, "body", "warrior-walk-%s.png" % d))
    races = {}
    for race in RACES:
        hi, hp = heads[race]
        ti, tp = tails[race]
        sh = TAIL_SHIFT.get(race, (0.0, 0.0))
        tp = (round(tp[0] - sh[0], 2), round(tp[1] - sh[1], 2))
        Image.fromarray(hi).save(os.path.join(OUT_SPR, "heads", "warrior-%s-%s.png" % (race, d)))
        Image.fromarray(ti).save(os.path.join(OUT_SPR, "tails", "warrior-%s-%s.png" % (race, d)))
        hdx = 0.0  # every head's pivot is its own neck stub centre: it goes on the body's collar opening
        races[race] = dict(head=dict(sprite="Sprites/astral-kin/walk/heads/warrior-%s-%s" % (race, d), pivot=list(hp), w=hi.shape[1], h=hi.shape[0], dx=round(hdx * G, 2)),
                           tail=dict(sprite="Sprites/astral-kin/walk/tails/warrior-%s-%s" % (race, d), pivot=list(tp), w=ti.shape[1], h=ti.shape[0],
                                     front=bool(TAIL_FRONT.get(race, False)) and d == "down"))
    path = os.path.join(OUT_DAT, "warrior-walk.json")
    data = json.load(open(path, encoding="utf-8")) if os.path.exists(path) else {}
    data.update({"note": "Astral Kin Warrior walk layers (Tools/build-astral-kin-walk.py). Pixel units = cell px, y down. Draw order: tail (unless front), body, head, tail if front. "
                 "Head: put the head pivot (its chin / neck point) on the frame neck (+ race dx). Tail: put its pivot on the frame hip; sway by code around the pivot.",
                 "cellW": CW, "cellH": CH, "feetX": CW / 2, "soleRow": SOLE_ROW, "ppu": PPU, "frameMs": 1000 / 15, "strideCellPx": 370.0})
    data.setdefault("dirs", {})[d] = dict(body="Sprites/astral-kin/walk/body/warrior-walk-%s" % d, bodyScaleVsIdle=round(s, 4), frames=frames, races=races)
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1)
    print("body scale %.4f walk px per idle px (k %.4f)" % (s, k))
    for fr in frames:
        print(fr)
    for race in RACES:
        print(race, "head reg", {kk: round(vv, 3) for kk, vv in hinfo[race]["reg"].items()}, "pivot", hinfo[race]["idlePivot"], "tail reg", {kk: round(vv, 3) for kk, vv in tinfo[race]["reg"].items()})


def body_cell(body, f):
    """Frame f of a body sheet: 4 x 2 grid (written for Unity, max texture 2048) or the old 8 x 1 row."""
    if body.shape[1] >= CW * 8:
        return body[:, f * CW:(f + 1) * CW]
    return body[(f // 4) * CH:(f // 4 + 1) * CH, (f % 4) * CW:(f % 4 + 1) * CW]


def regrid_body(path):
    """8 x 1 (3360 px wide) -> 4 x 2 (1680 x 940): Unity's default max texture size is 2048."""
    im = np.asarray(Image.open(path).convert("RGBA"))
    if im.shape[1] < CW * 8:
        return
    out = np.zeros((CH * 2, CW * 4, 4), np.uint8)
    for f in range(8):
        out[(f // 4) * CH:(f // 4 + 1) * CH, (f % 4) * CW:(f % 4 + 1) * CW] = im[:, f * CW:(f + 1) * CW]
    Image.fromarray(out).save(path)


def compose(d, race, f, data):
    """One composited walk frame (cell px) the way the game draws it."""
    D = data["dirs"][d]
    body = np.asarray(Image.open(os.path.join(ROOT, "Assets", "Resources", D["body"] + ".png")).convert("RGBA"))
    cell = Image.fromarray(body_cell(body, f).copy())
    canvas = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    fr = D["frames"][f]
    R = D["races"][race]
    head = Image.open(os.path.join(ROOT, "Assets", "Resources", R["head"]["sprite"] + ".png")).convert("RGBA")
    tail = Image.open(os.path.join(ROOT, "Assets", "Resources", R["tail"]["sprite"] + ".png")).convert("RGBA")
    tp = (round(fr["hip"][0] - R["tail"]["pivot"][0]), round(fr["hip"][1] - R["tail"]["pivot"][1]))
    hp = (round(fr["neck"][0] + R["head"]["dx"] - R["head"]["pivot"][0]), round(fr["neck"][1] - R["head"]["pivot"][1]))
    big = Image.new("RGBA", (CW + 400, CH + 400), (0, 0, 0, 0))
    o = 200
    if not R["tail"]["front"]:
        big.alpha_composite(tail, (tp[0] + o, tp[1] + o))
    big.alpha_composite(cell, (o, o))
    big.alpha_composite(head, (hp[0] + o, hp[1] + o))
    if R["tail"]["front"]:
        big.alpha_composite(tail, (tp[0] + o, tp[1] + o))
    return big, o


def frame_table(d, data):
    """Per-frame body size table (14/12 bugs: walk-left shrinking, walk-up narrow shoulders): bbox height (alpha > 40), neck -> sole,
    mantle width (rows neck+20..40), cape max width (rows neck+60..130), in game px. FAIL when a frame's neck -> sole differs from the
    idle chin -> sole (235.5) by > 4 px, or the mantle width differs from the direction median by > 4 px."""
    body = np.asarray(Image.open(os.path.join(ROOT, "Assets", "Resources", data["dirs"][d]["body"] + ".png")).convert("RGBA"))
    target = (IDLE_SOLE - NECK[1]) * G
    rows, mantles = [], []
    for f, fr in enumerate(data["dirs"][d]["frames"]):
        a = body_cell(body, f)[..., 3] > 40
        ys = np.where(a.any(1))[0]
        ny = fr["neck"][1]
        def width(y0, y1, agg):
            ws = [np.ptp(np.where(a[y])[0]) for y in range(int(y0), int(y1)) if a[y].any()]
            return float(agg(ws)) if ws else 0.0
        m, c = width(ny + 20, ny + 40, np.median), width(ny + 60, ny + 130, max)
        mantles.append(m)
        rows.append([f + 1, int(ys.max() - ys.min() + 1), round(ys.max() - ny, 1), m, c])
    med = float(np.median(mantles))
    print("%s  F  bboxH  neck->sole(target %.1f)  mantleW  capeW" % (d, target))
    bad = 0
    for r in rows:
        flag = "" if (target - 6 <= r[2] <= target + 8) and abs(r[3] - med) <= 4 else "  FAIL"  # -6: 4 px + the 2 px code bob; +8: the forward foot reaches lower (down view)
        bad += bool(flag)
        print("     F%d  %5d  %7.1f  %7.0f  %5.0f%s" % (r[0], r[1], r[2], r[3], r[4], flag))
    return rows, bad


def check(out_dir, d="down"):
    os.makedirs(out_dir, exist_ok=True)
    data = json.load(open(os.path.join(OUT_DAT, "warrior-walk.json"), encoding="utf-8"))
    frame_table(d, data)
    n = len(data["dirs"][d]["frames"])
    for race in RACES:
        idle = Image.open(os.path.join(ROOT, "Assets", "Resources", "Sprites", "astral-kin", "warrior-%s.png" % race)).convert("RGBA")
        W = (n + 1) * CW
        sheet = Image.new("RGBA", (W, CH + 200), (238, 214, 168, 255))
        # idle at the same scale: sole on SOLE_ROW, feet centre on CW / 2 (sprite bottom row = sole, feet centre = middle)
        sheet.alpha_composite(idle, (int(CW / 2 - idle.width / 2), int(SOLE_ROW - idle.height + 1) + 200 - 0 - 0 + 0 - 200 + 200))
        for f in range(n):
            big, o = compose(d, race, f, data)
            sheet.alpha_composite(big, ((f + 1) * CW - o, 200 - o))
        dr = ImageDraw.Draw(sheet)
        for f in range(n + 1):
            dr.line([(f * CW, 0), (f * CW, CH + 200)], fill=(200, 180, 140, 255))
        dr.line([(0, SOLE_ROW + 200), (W, SOLE_ROW + 200)], fill=(0, 0, 0, 255))
        sheet.convert("RGB").save(os.path.join(out_dir, "warrior-%s-walk-%s-strip.png" % (race, d)))
    print("wrote strips to", out_dir)


if __name__ == "__main__":
    cmd = sys.argv[1]
    if cmd == "write":
        dd = sys.argv[2] if len(sys.argv) > 2 else "down"
        if dd == "down":
            write(dd)
        else:
            import astral_kin_walk_dirs
            astral_kin_walk_dirs.write_dir(sys.modules[__name__], dd)
    elif cmd == "check":
        check(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "down")


def _skin(a):
    c = a[..., :3].astype(int)
    return (a[..., 3] > 128) & (c[..., 0] > 215) & (c[..., 1] > 165) & (c[..., 1] < 225) & (c[..., 2] > 130) & (c[..., 2] < 205) & (c[..., 0] - c[..., 2] > 25)


def _neck_numbers(img, nx, ny):
    """Around the neck point (cell px): last skin row under the chin in the 9 centre columns, face centre x (skin between
    ny - 60 and ny). Returns (neck exposure rows below ny, face centre x - nx)."""
    a = np.asarray(img)
    sk = _skin(a)
    x0, x1 = int(nx - 4), int(nx + 5)
    rows = [y for y in range(int(ny - 30), int(ny + 40)) if sk[y, x0:x1].mean() > 0.5]
    last = max(rows) if rows else ny
    band = sk[int(ny - 60):int(ny), int(nx - 60):int(nx + 60)]
    ys, xs = np.where(band)
    fcx = xs.mean() + nx - 60 if len(xs) else nx
    return round(last - ny, 1), round(fcx - nx, 1)


def neck_strip(out_dir, d="down"):
    """Zoomed chin / nape / collar: idle (left) next to every walk frame, per race; prints measured deltas."""
    data = json.load(open(os.path.join(OUT_DAT, "warrior-walk.json"), encoding="utf-8"))
    D = data["dirs"][d]
    n = len(D["frames"])
    Z, HW, UP, DN = 3, 75, 70, 55
    rows = []
    report = {}
    for race in RACES:
        idle = Image.open(os.path.join(ROOT, "Assets", "Resources", "Sprites", "astral-kin", "warrior-%s.png" % race)).convert("RGBA")
        cell = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
        cell.alpha_composite(idle, (int(CW / 2 - idle.width / 2), int(SOLE_ROW - idle.height + 1)))
        # idle neck point in that cell: race feet x = CW / 2 (sprite centred on feet), chin row from the sole
        R = D["races"][race]
        lion_dx = D["frames"][0]["neck"][0] - CW / 2  # approx: walk neck x - feet x (same idle offset by construction)
        inx = CW / 2 + lion_dx + R["head"]["dx"]
        iny = SOLE_ROW - (IDLE_SOLE - NECK[1]) * G
        ie, ix = _neck_numbers(cell, inx, iny)
        tiles = [cell.crop((int(inx - HW), int(iny - UP), int(inx + HW), int(iny + DN)))]
        res = []
        for f in range(n):
            big, o = compose(d, race, f, data)
            fr = D["frames"][f]
            nx, ny = fr["neck"][0] + R["head"]["dx"] + o, fr["neck"][1] + o
            e, x = _neck_numbers(big, nx, ny)
            res.append(dict(f=f + 1, neckExposureDelta=round(e - ie, 1), headXDelta=round(x - ix, 1)))
            tiles.append(big.crop((int(nx - HW), int(ny - UP), int(nx + HW), int(ny + DN))))
        report[race] = dict(idle=dict(neckExposure=ie, faceX=ix), frames=res)
        row = Image.new("RGBA", (len(tiles) * (2 * HW + 4), UP + DN), (238, 214, 168, 255))
        for i, t in enumerate(tiles):
            row.alpha_composite(t, (i * (2 * HW + 4), 0))
        rows.append(row)
    sheet = Image.new("RGBA", (rows[0].width, len(rows) * (UP + DN + 4)), (90, 70, 60, 255))
    for i, r in enumerate(rows):
        sheet.alpha_composite(r, (0, i * (UP + DN + 4)))
    sheet = sheet.resize((sheet.width * Z, sheet.height * Z), Image.NEAREST)
    dr = ImageDraw.Draw(sheet)
    for i in range(len(rows)):
        dr.line([(0, (i * (UP + DN + 4) + UP) * Z), (sheet.width, (i * (UP + DN + 4) + UP) * Z)], fill=(255, 0, 0, 120))
    os.makedirs(out_dir, exist_ok=True)
    sheet.convert("RGB").save(os.path.join(out_dir, "warrior-walk-%s-neck-strip.png" % d))
    with open(os.path.join(out_dir, "warrior-walk-%s-neck-deltas.json" % d), "w") as fh:
        json.dump(report, fh, indent=1)
    for race in RACES:
        print(race, report[race]["idle"], [(r["neckExposureDelta"], r["headXDelta"]) for r in report[race]["frames"]])


if __name__ == "__main__" and sys.argv[1] == "neck":
    neck_strip(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "down")


def beach(out_png, shot, d="down"):
    """Walk frames composited on a soft-cel Beach 1 screenshot at the in-game size of the idle lineup figures (found by matching the
    lion idle sprite in the shot): sticker check on the real ground."""
    data = json.load(open(os.path.join(OUT_DAT, "warrior-walk.json"), encoding="utf-8"))
    bg = Image.open(shot).convert("RGBA")
    g = cv2.cvtColor(np.asarray(bg.convert("RGB")), cv2.COLOR_RGB2GRAY).astype(np.float32)
    idle = np.asarray(Image.open(os.path.join(ROOT, "Assets", "Resources", "Sprites", "astral-kin", "warrior-lion.png")).convert("RGBA"))
    ti = cv2.cvtColor(np.ascontiguousarray(idle[..., :3]), cv2.COLOR_RGB2GRAY).astype(np.float32)
    tm = (idle[..., 3] > 128).astype(np.float32)
    best = (-1, 1, 0, 0)
    for sc in np.arange(0.20, 0.45, 0.005):
        t = cv2.resize(ti, None, fx=sc, fy=sc, interpolation=cv2.INTER_AREA)
        m = cv2.resize(tm, None, fx=sc, fy=sc, interpolation=cv2.INTER_AREA)
        r = cv2.matchTemplate(g, t, cv2.TM_CCORR_NORMED, mask=m)
        _, v, _, loc = cv2.minMaxLoc(r)
        if v > best[0]:
            best = (v, sc, loc[0], loc[1])
    v, sc, lx, ly = best
    print("idle lion in shot: match %.3f scale %.3f at %d,%d" % (v, sc, lx, ly))
    sole_y = ly + idle.shape[0] * sc
    out = bg.copy()
    # one row: lion F1 F3 F5 F7, rabbit F1 F3 F5 F7, fox F1 F3 F5 F7 on the sand under the idle lineup (same scale as the idle figures)
    step = 84 * sc / 0.285
    x0, y0 = lx - 110, sole_y + 470
    for ri, race in enumerate(RACES):
        for j, f in enumerate([0, 2, 4, 6]):
            big, o = compose(d, race, f, data)
            big = big.resize((max(1, int(big.width * sc)), max(1, int(big.height * sc))), Image.LANCZOS)
            fx_ = x0 + (ri * 4.4 + j) * step
            out.alpha_composite(big, (int(fx_ - (o + CW / 2) * sc), int(y0 - (o + SOLE_ROW) * sc)))
    out.convert("RGB").save(out_png)
    print("wrote", out_png)


if __name__ == "__main__" and sys.argv[1] == "beach":
    beach(sys.argv[2], sys.argv[3])


def neck_guides(out_dir, d="down"):
    """Independent neck check (after the 14/12 F1 bug): per race x frame, 3x crop of chin / collar of the composite with TWO vertical
    guides drawn from different sources: RED = centre of the body layer's stand-collar rim (top 4 opaque rows of the body cell),
    CYAN = centre of the head's neck (head pivot as placed). Prints red - cyan per frame (must be within 2 px)."""
    data = json.load(open(os.path.join(OUT_DAT, "warrior-walk.json"), encoding="utf-8"))
    D = data["dirs"][d]
    body = np.asarray(Image.open(os.path.join(ROOT, "Assets", "Resources", D["body"] + ".png")).convert("RGBA"))
    Z, HW, UP, DN = 3, 70, 60, 50
    rows, report = [], {}
    for race in RACES:
        R = D["races"][race]
        tiles, res = [], []
        for f, fr in enumerate(D["frames"]):
            cell = body_cell(body, f)
            a = cell[..., 3] > 128
            top = np.where(a.any(1))[0].min()
            xs = np.where(a[top:top + 4].any(0))[0]
            collar_x = (xs.min() + xs.max()) / 2.0
            if "collarX" in fr:  # side / back views: the body's own cyan neck-opening marker (measured on the body source)
                collar_x = fr["collarX"]
            big, o = compose(d, race, f, data)
            hx = round(fr["neck"][0] + R["head"]["dx"] - R["head"]["pivot"][0]) + R["head"]["pivot"][0]
            cx, cy = fr["neck"][0] + o, fr["neck"][1] + o
            t = big.crop((int(cx - HW), int(cy - UP), int(cx + HW), int(cy + DN))).convert("RGBA")
            bg = Image.new("RGBA", t.size, (238, 214, 168, 255))
            bg.alpha_composite(t)
            bg = bg.resize((t.width * Z, t.height * Z), Image.NEAREST)
            dr = ImageDraw.Draw(bg)
            rx = (collar_x + o - (cx - HW)) * Z
            hxx = (hx + o - (cx - HW)) * Z
            dr.line([(rx, 0), (rx, bg.height)], fill=(255, 0, 0, 255), width=1)
            dr.line([(hxx, 0), (hxx, bg.height)], fill=(0, 220, 255, 255), width=1)
            dr.text((4, 4), "F%d %+.1f" % (f + 1, collar_x - hx), fill=(0, 0, 0, 255))
            tiles.append(bg)
            res.append(round(float(collar_x - hx), 1))
        report[race] = res
        row = Image.new("RGBA", (sum(t.width + 4 for t in tiles), tiles[0].height), (80, 60, 50, 255))
        x = 0
        for t in tiles:
            row.alpha_composite(t, (x, 0))
            x += t.width + 4
        rows.append(row)
    sheet = Image.new("RGBA", (rows[0].width, sum(r.height + 6 for r in rows)), (80, 60, 50, 255))
    y = 0
    for r in rows:
        sheet.alpha_composite(r, (0, y))
        y += r.height + 6
    os.makedirs(out_dir, exist_ok=True)
    sheet.convert("RGB").save(os.path.join(out_dir, "warrior-walk-%s-neck-guides.png" % d))
    print("collar centre - head neck x (game px):", report)


if __name__ == "__main__" and sys.argv[1] == "guides":
    neck_guides(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else "down")


def unity_list():
    """JsonUtility cannot read dictionaries: mirror data["dirs"] into data["dirList"] (arrays only) for AstralKinWalkFigure.cs."""
    path = os.path.join(OUT_DAT, "warrior-walk.json")
    data = json.load(open(path, encoding="utf-8"))
    out = []
    for d in ("down", "up", "left", "right"):
        if d not in data["dirs"]:
            continue
        D = data["dirs"][d]
        races = [dict(race=r, headSprite=v["head"]["sprite"], headPivot=[float(x) for x in v["head"]["pivot"]], headDx=float(v["head"]["dx"]),
                      tailSprite=v["tail"]["sprite"], tailPivot=[float(x) for x in v["tail"]["pivot"]], tailFront=bool(v["tail"]["front"]))
                 for r, v in D["races"].items()]
        frames = [dict(neck=[float(x) for x in f["neck"]], hip=[float(x) for x in f["hip"]]) for f in D["frames"]]
        out.append(dict(dir=d, body=D["body"], frames=frames, races=races))
    data["dirList"] = out
    data["bodyGrid"] = [4, 2]  # body sheets: 4 columns x 2 rows of cellW x cellH, frame f at column f % 4, row f // 4 (top row first)
    for o in out:
        regrid_body(os.path.join(ROOT, "Assets", "Resources", o["body"] + ".png"))
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1)
    print("dirList:", [o["dir"] for o in out])


if __name__ == "__main__" and sys.argv[1] == "write":
    unity_list()
