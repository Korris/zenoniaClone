"""Warrior ATTACK from the 3D pose template + ChatGPT paint-over (04/12/2026, Tools/blender-3d-to-2d/chibi_v62_attack_pose.py).

ChatGPT EDITED the template strip (ref/attack-template-d<d>-<dir>-v1.png, 2172 x 724, 8 cells, game cell scaled 0.885, sole row 530)
into the Warrior (whole) and then into the HEADLESS body (src/sources.json {"<d>": [whole, headless]}). Because the edit keeps the
frame, each headless frame goes back to the game cell through the inverse template mapping + a small shift (alpha IoU with the
mannequin below the neck). Head / grips come from the 3D joint read-out (ref/attack-joints-v1.json), not from the painting:
  head[]  = 3D neck point + (installed idle neck - 3D idle-stance neck) of that dir + NECK_FIX[d] (set by eye on the neck strip)
  sword   = RIGHT fist (3D), angle = projected blade, behind when the fist / blade middle is farther than the chest; F8 = idle angle
  shield  = LEFT fist (3D), view d + 1, behind when the left fist is farther than the chest
Writes ONLY the attack: attack.png, hand/attack.png, collar/attack.png, body.json head[] attack entries, class.json attack grips (live +
the unity-branch-hold-pose backup class.json, which that tool reloads). Walk / idle untouched.

usage: python Tools/warrior-attack-3dpose-install.py check ROOT OUT_DIR    offline proofs (game composite, neck strip, gif) no write
       python Tools/warrior-attack-3dpose-install.py install ROOT          write into ROOT/Assets/Resources (a BUILD COPY)
"""
import importlib.util
import json
import math
import os
import shutil
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import warrior_v6_layered_cells as C  # noqa: E402

ART = os.path.join(C.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-v6/attack-3dpose")
DIRS = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
SKIN = "Data/classes/warrior/test-skins/trickster-baked/"
SHEETS = "Sprites/classes/warrior/body/trickster-baked/"
BACKUP_CLASS = "D:/temp/zu-unity-style-backup/warrior/class.json"
SAVE = "D:/temp/zu-unity-style-backup/warrior/pre-3dpose-attack"
W, H, FEET, SCALE, CW_, CH_ = 2172, 724, 530, 0.885, 406, 510
FRAMES = 8
FIST_R = 17
FRONT_COLLAR_FIX = (0, 1, 7)  # face views: collar layer never over the chin / not the dark neck hole (see sheets())
K_MUL = {}  # {d: extra body scale} chosen by eye on the size proof
NECK_FIX = {0: (0, 6), 1: (0, 4)}  # by eye on the neck2 proof: the head floated over the painted hood ring  # {d: (dx, dy)} head correction chosen by eye on the neck strip
# {(d, f): {"R": (x, y), "L": (x, y)}} fists read by eye on the grid proof (warrior-attack-3dpose-proof.py grid d, cell px), only
# where the painted fist is > ~15 px from the 3D fist (04/12; f = 0-based frame)
GRIP_FIX = {
    (0, 0): {"L": (288, 345)}, (0, 1): {"R": (130, 290), "L": (256, 332)}, (0, 2): {"R": (143, 228)},
    (0, 4): {"R": (165, 438), "L": (285, 335)}, (0, 5): {"R": (165, 428), "L": (283, 330)},
    (1, 0): {"L": (268, 335)}, (1, 1): {"R": (150, 262), "L": (262, 335)}, (1, 2): {"R": (152, 262), "L": (257, 333)},
    (1, 3): {"R": (163, 298), "L": (270, 330)}, (1, 4): {"R": (272, 343), "L": (162, 320)}, (1, 6): {"R": (122, 352), "L": (262, 335)},
    (1, 7): {"R": (130, 360)},
    (2, 4): {"R": (290, 318)}, (2, 5): {"R": (248, 360)},
    (3, 0): {"R": (258, 355), "L": (112, 330)}, (3, 1): {"R": (255, 270)}, (3, 2): {"R": (125, 252), "L": (243, 297)},
    (3, 4): {"R": (298, 322)}, (3, 5): {"R": (275, 385)},
    (4, 0): {"L": (122, 330)}, (4, 1): {"R": (265, 262)}, (4, 2): {"R": (252, 250)},
    # d7 read on the INSTALLED (x1.067) grid, converted back to the unscaled cell
    (7, 0): {"R": (155, 345), "L": (224, 360)}, (7, 1): {"R": (143, 298), "L": (196, 360)}, (7, 2): {"R": (139, 273), "L": (196, 364)},
    (7, 4): {"R": (96, 351)},
    (5, 1): {"R": (247, 262)}, (5, 3): {"R": (255, 232)}, (5, 4): {"R": (88, 286)},
}


def _mod(name, path):
    sp = importlib.util.spec_from_file_location(name, path)
    m = importlib.util.module_from_spec(sp)
    sp.loader.exec_module(m)
    return m


def key(path):
    """RGBA of a #FF00FF picture resized to the template size, hard alpha."""
    im = Image.open(path).convert("RGB").resize((W, H), Image.LANCZOS)
    a = np.array(im).astype(np.int32)
    d = np.sqrt((a[..., 0] - 255) ** 2 + a[..., 1] ** 2 + (a[..., 2] - 255) ** 2)
    alpha = (d > 120).astype(np.uint8) * 255
    out = np.dstack([a.astype(np.uint8), alpha])
    # despill: magenta fringe -> darker neutral
    edge = (d > 120) & (d < 200)
    out[edge, 0] = np.minimum(out[edge, 0], out[edge, 1] + 40)
    out[edge, 2] = np.minimum(out[edge, 2], out[edge, 1] + 40)
    return out


def slots(rgba):
    """8 frame masks: connected components assigned to the cell slot of their centroid (tiny specks dropped)."""
    m = rgba[..., 3] > 0
    lab, n = ndimage.label(m)
    out = [np.zeros(m.shape, bool) for _ in range(FRAMES)]
    cw = W / 8.0
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        comp = lab[sl] == i
        if comp.sum() < 60:
            continue
        ys, xs = np.nonzero(comp)
        f = int(min(7, max(0, (xs.mean() + sl[1].start) // cw)))
        out[f][sl] |= comp
    return out


def origin(f):
    sw = round(CW_ * SCALE)
    return round(W / 8.0 * f + W / 16.0 - sw / 2.0), FEET - round(497 * SCALE)


def _place(rgba, mask, s, tx, ty):
    """Frame (mask) of a painted strip scaled by s about its bbox bottom-centre, moved so that point lands on (tx, ty); strip-size RGBA."""
    ys, xs = np.nonzero(mask)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    img = rgba[y0:y1, x0:x1].copy()
    img[~mask[y0:y1, x0:x1]] = 0
    w, h = max(1, round((x1 - x0) * s)), max(1, round((y1 - y0) * s))
    r = np.array(Image.fromarray(img).resize((w, h), Image.LANCZOS))
    out = np.zeros_like(rgba)
    ox, oy = int(round(tx - w / 2.0)), int(round(ty - h))
    ys0, xs0 = max(0, oy), max(0, ox)
    ys1, xs1 = min(H, oy + h), min(W, ox + w)
    out[ys0:ys1, xs0:xs1] = r[ys0 - oy:ys1 - oy, xs0 - ox:xs1 - ox]
    return out


def to_cell(placed, f):
    """Strip-placed frame (template geometry) -> game cell through the inverse template mapping."""
    x0, y0 = origin(f)
    sw, sh = round(CW_ * SCALE), round(CH_ * SCALE)
    c = np.array(Image.fromarray(placed).crop((x0, y0, x0 + sw, y0 + sh)).resize((CW_, CH_), Image.LANCZOS))
    c[..., 3] = np.where(c[..., 3] >= 128, 255, 0)
    c[c[..., 3] == 0] = 0
    return c


def register(rgba, body_m, tmpl_m, f, neck_row, scales=None):
    """(iou, s, tx, ty): scale (about the painted frame's bottom centre) + placement of that point on the template strip for the best
    alpha IoU with the mannequin below its neck. ChatGPT's edits drift up to ~30 px and a few % in size."""
    x0, y0 = origin(f)
    cut = y0 + int(neck_row * SCALE)
    tys, txs = np.nonzero(tmpl_m)
    bx, by = (txs.min() + txs.max()) / 2.0, float(tys.max() + 1)
    t = tmpl_m.copy()
    t[:cut] = False
    best = None
    xa, xb = max(0, x0 - 70), min(W, x0 + round(CW_ * SCALE) + 70)  # window around the frame (speed)
    t = t[:, xa:xb][::2, ::2]
    for s in (np.arange(0.88, 1.121, 0.02) if scales is None else scales):
        a0 = (_place(rgba, body_m, s, bx, by)[..., 3] > 127)[:, xa:xb]
        for dy in range(-16, 17, 2):
            for dx in range(-24, 25, 2):
                b = np.roll(np.roll(a0, dy, 0), dx, 1)[::2, ::2].copy()
                b[:cut // 2] = False
                v = (b & t).sum() / float((b | t).sum() or 1)
                if best is None or v > best[0]:
                    best = (v, s, bx + dx, by + dy)
    return best


def clothes_top(cell, cx=None, half=34):
    """Top row of the opaque non-skin px (hood / collar), ignoring a drawn neck stub (as warrior_v62_walk.clothes_top); cx = only the
    columns cx +- half (the neck band: a fist raised over the shoulder is not the collar)."""
    m = (cell[..., 3] > 128) & ~C.skin(cell)
    if cx is not None:
        m[:, :max(0, int(cx - half))] = False
        m[:, int(cx + half):] = False
    return int(np.nonzero(m.sum(1) > 6)[0].min())


def rescale(cell, k):
    """Cell scaled by k about the bottom centre of its opaque px (sole stays on its row)."""
    a = cell[..., 3] > 0
    ys, xs = np.nonzero(a)
    y1, cx = ys.max(), (xs.min() + xs.max()) / 2.0
    if abs(k - 1) < 0.005:
        return cell, (cx, y1)
    w, h = round(CW_ * k), round(CH_ * k)
    r = np.array(Image.fromarray(cell).resize((w, h), Image.LANCZOS))
    out = np.zeros_like(cell)
    ox, oy = int(round(cx - cx * k)), int(round(y1 - y1 * k))
    ys0, xs0 = max(0, oy), max(0, ox)
    ys1, xs1 = min(CH_, oy + h), min(CW_, ox + w)
    out[ys0:ys1, xs0:xs1] = r[ys0 - oy:ys1 - oy, xs0 - ox:xs1 - ox]
    out[..., 3] = np.where(out[..., 3] >= 128, 255, 0)
    out[out[..., 3] == 0] = 0
    return out, (cx, y1)


def gloves(cell):
    """Centres + sizes of the dark glove blobs of a body cell (the shorts are the same dark brown but much bigger blobs)."""
    a = cell[..., :3].astype(np.int32)
    m = (cell[..., 3] > 0) & (a.max(-1) < 95) & (a.max(-1) - a.min(-1) < 50)
    m = ndimage.binary_opening(m, iterations=3)  # kills the 2-3 px dark outlines, keeps the ~25 x 30 px gloves
    lab, n = ndimage.label(m)
    out = []
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        ys, xs = np.nonzero(lab[sl] == i)
        if 150 <= len(ys) <= 1400:
            out.append((xs.mean() + sl[1].start, ys.mean() + sl[0].start, len(ys)))
    return out


def snap(cell, xy, maxd=70, avoid=None):
    """The painted glove nearest the 3D fist (ChatGPT moves fists a little), else the 3D point."""
    best = None
    for gx, gy, n in gloves(cell):
        dd = math.hypot(gx - xy[0], gy - xy[1])
        if avoid is not None and math.hypot(gx - avoid[0], gy - avoid[1]) < dd:
            continue
        if dd <= maxd and (best is None or dd < best[0]):
            best = (dd, gx, gy)
    return (xy[0], xy[1]) if best is None else (best[1], best[2])


def blade_angle(jt):
    return math.degrees(math.atan2(jt["tip"][0] - jt["fistR"][0], -(jt["tip"][1] - jt["fistR"][1])))


def build(res):
    src = json.load(open(os.path.join(ART, "src/sources.json"), encoding="utf-8"))
    joints = json.load(open(os.path.join(ART, "ref/attack-joints-v1.json")))
    bj = json.load(open(os.path.join(res, SKIN, "body.json"), encoding="utf-8"))
    cj = json.load(open(os.path.join(res, SKIN, "class.json"), encoding="utf-8"))
    out = {"bodies": {}, "info": {}, "head": {}, "grips": []}
    for d in range(8):
        if str(d) not in src:
            if not os.environ.get("ATK_PARTIAL"):
                raise SystemExit("missing dir %d in sources.json" % d)
            old = np.array(Image.open(os.path.join(res, SHEETS, "attack.png")).convert("RGBA"))
            for f in range(FRAMES):  # keep the installed attack of this dir (offline checks only)
                out["bodies"][(d, f)] = old[d * CH_:(d + 1) * CH_, f * CW_:(f + 1) * CW_]
                he = next(h for h in bj["head"] if h["anim"] == "attack" and h["dir"] == d and h["f"] == f)
                out["head"][(d, f)] = (he["x"], he["y"])
                out["info"][(d, f)] = (0, 0, 0, 0, 0)
            out["grips"] += [g for g in cj["grips"] if g["anim"] == "attack" and g["dir"] == d]
            continue
        whole_p, hl_p = [os.path.join(ART, "src", n) for n in src[str(d)]]
        tm = key(os.path.join(ART, "ref/attack-template-d%d-%s-v1.png" % (d, DIRS[d])))
        hl = key(hl_p)
        tms, hls = slots(tm), slots(hl)
        ih = next(h for h in bj["head"] if h["anim"] == "idle" and h["dir"] == d)
        jn7 = joints["d%d_f7" % d]["neck"]
        cal = (ih["x"] - jn7[0], ih["y"] - jn7[1])
        # the mannequin's lowest px (toe + outline) sits ~3 px below the painted sole: offset so the idle-stance frame F8 lands on the
        # installed idle body's sole row
        ib = np.array(Image.open(os.path.join(res, SHEETS, "idle.png")).convert("RGBA"))[d * CH_:(d + 1) * CH_]
        isole = int(np.nonzero((ib[..., 3] > 0).any(1))[0].max())
        sole_off = isole - (int(np.nonzero(tms[7].any(1))[0].max()) - origin(7)[1]) / SCALE
        ig = {g["part"]: g for g in cj["grips"] if g["anim"] == "idle" and g["dir"] == d}
        # one body scale per dir (median of the free per-frame fits): per-frame scales made the body pump 10 % between frames
        free = [register(hl, hls[f], tms[f], f, joints["d%d_f%d" % (d, f)]["neck"][1] + 30)[1] for f in range(FRAMES)]
        dsc = float(np.median(free))
        print("d%d free scales %s -> %.2f" % (d, [round(float(x), 2) for x in free], dsc))
        # body size = idle (04/12: the painted bodies came out 5-12 % smaller than the approved idle, cyan outline proof): one factor
        # per dir from F8 (idle stance) clothes-top -> sole vs the installed idle body, applied about each frame's sole centre
        j7 = joints["d%d_f7" % d]
        v7, s7, tx7, ty7 = register(hl, hls[7], tms[7], 7, j7["neck"][1] + 30, [dsc])
        c7 = to_cell(_place(hl, hls[7], s7, tx7, ty7), 7)
        y7 = np.nonzero((c7[..., 3] > 0).any(1))[0].max()
        kfix = (isole - clothes_top(ib, ih["x"])) / float(y7 - clothes_top(c7, j7["neck"][0] + cal[0])) * K_MUL.get(d, 1.0)
        print("d%d body scale to idle x%.3f" % (d, kfix))
        for f in range(FRAMES):
            jt = joints["d%d_f%d" % (d, f)]
            v, sc, tx, ty = register(hl, hls[f], tms[f], f, jt["neck"][1] + 30, [dsc])
            cell = to_cell(_place(hl, hls[f], sc, tx, ty), f)
            tsole = int(np.nonzero(tms[f].any(1))[0].max())  # sole pinned on the mannequin's sole (strip rows -> cell rows)
            tsole_cell = (tsole - origin(f)[1]) / SCALE + sole_off
            ys = np.nonzero((cell[..., 3] > 0).any(1))[0]
            cell = np.roll(cell, int(round(tsole_cell - ys.max())), 0)
            cell, (ocx, oy1) = rescale(cell, kfix)
            tp = lambda x, y: (ocx + (x - ocx) * kfix, oy1 + (y - oy1) * kfix)  # unscaled cell px -> scaled
            out["bodies"][(d, f)] = cell
            ys = np.nonzero((cell[..., 3] > 0).any(1))[0]
            out["info"][(d, f)] = (round(v, 3), round(sc, 2), int(tx), int(ty), int(ys.max()) if len(ys) else -1)
            # head: x from the 3D neck, y rides on the painted collar (clothes top) like the idle: the 3D neck height floated the head
            # 20-30 px over the crouched painted bodies (ChatGPT keeps the hood lower than the mannequin's neck)
            fx, fy = NECK_FIX.get(d, (0, 0)) if not isinstance(NECK_FIX.get(d), dict) else NECK_FIX[d].get(f, (0, 0))
            hx = tp(jt["neck"][0] + cal[0], 0)[0]
            hy = clothes_top(cell, hx) + (ih["y"] - clothes_top(ib, ih["x"]))
            out["head"][(d, f)] = (round(hx + fx, 1), round(hy + fy, 1))
            chest = jt["chest"][2]
            # fists: the 3D read-out, corrected by eye where ChatGPT moved a fist (glove auto-detection hit the dark shorts / outlines)
            fix = GRIP_FIX.get((d, f), {})
            rx, ry = tp(*fix.get("R", jt["fistR"][:2]))
            lx, ly = tp(*fix.get("L", jt["fistL"][:2]))
            s_beh = jt["fistR"][2] > chest + 0.05 or jt["mid"][2] > chest + 0.15
            ang = blade_angle(jt)
            if f == FRAMES - 1:  # F8 = idle stance: the idle sword angle (unity hold), on the right fist
                ang = ig["weapon"]["angle"]
                if (d == 7) and ig["weapon"]["x"] > CW_ / 2:  # installed d7 idle holds the sword in the near (left) fist: mirror
                    ang = -abs(ang)
            h_beh = jt["fistL"][2] > chest + 0.05
            out["grips"].append({"part": "weapon", "anim": "attack", "dir": d, "f": f, "x": round(rx, 1), "y": round(ry, 1),
                                 "angle": int(round(ang)), "behind": bool(s_beh), "flip": False, "view": 0})
            out["grips"].append({"part": "offhand", "anim": "attack", "dir": d, "f": f, "x": round(lx, 1),
                                 "y": round(ly, 1), "angle": 0, "behind": bool(h_beh), "flip": False, "view": d + 1})
    return out


def fist_layer(cell, xy):
    yy, xx = np.mgrid[:CH_, :CW_]
    m = (xx - xy[0]) ** 2 + (yy - xy[1]) ** 2 <= FIST_R ** 2
    o = np.zeros_like(cell)
    o[m] = cell[m]
    return o


def sheets(res, b):
    M2 = _mod("male_v62_skins", os.path.join(HERE, "build-male-v62-skins.py"))
    cj = json.load(open(os.path.join(res, SKIN, "class.json"), encoding="utf-8"))
    stubs = {d: [] for d in range(8)}
    chin = {}  # {d: per-column first dark (outline) row at/below row 240 of the style-0 head = the chin line, head-cell px}
    h0 = np.array(Image.open(os.path.join(res, cj["hair"][0]["sheet"] + ".png")).convert("RGBA"))
    for d in range(8):
        hc = h0[:, d * CW_:(d + 1) * CW_]
        dark = (hc[..., 3] > 100) & (hc[..., :3].max(-1) < 90)
        row = np.full(CW_, 10 ** 6)
        for x in range(CW_):
            ys = np.nonzero(dark[240:300, x])[0]
            if len(ys):
                row[x] = 240 + ys[0]
        chin[d] = row
    for hd in cj["hair"]:
        h = np.array(Image.open(os.path.join(res, hd["sheet"] + ".png")).convert("RGBA"))
        for d in range(8):
            hc = h[:, d * CW_:(d + 1) * CW_]
            st = (hc[..., 3] > 100) & C.skin(hc)
            st[:M2.CHIN] = False
            stubs[d].append(st)
    body = np.zeros((CH_ * 8, CW_ * FRAMES, 4), np.uint8)
    hand, col = np.zeros_like(body), np.zeros_like(body)
    gw = {(g["dir"], g["f"]): g for g in b["grips"] if g["part"] == "weapon"}
    for d in range(8):
        for f in range(FRAMES):
            c = b["bodies"][(d, f)]
            sl = (slice(d * CH_, (d + 1) * CH_), slice(f * CW_, (f + 1) * CW_))
            body[sl] = c
            g = gw[(d, f)]
            if not g["behind"]:
                hand[sl] = fist_layer(c, (g["x"], g["y"]))
            cc = M2.collar_cell(c, stubs[d], b["head"][(d, f)])
            # the headless edits paint the neck opening as a DARK hole: keep the neck stub visible there (only fabric goes in front
            # of the neck), else a dark block with a straight top edge sat on the chin (04/12, d6 / d7)
            if d not in FRONT_COLLAR_FIX:  # side / back views: the collar layer as for walk (covers the neck stub)
                col[sl] = cc
                continue
            hole = cc[..., :3].max(-1) < 95
            cc[hole] = 0
            # never over the chin: only rows below the head's chin line (shifted to this frame's head anchor)
            hx, hy = b["head"][(d, f)]
            ox, oy = int(round(hx - M2.NX)), int(round(hy - M2.CHIN))
            line = np.full(CW_, 10 ** 6)
            xs = np.arange(CW_)
            src = xs - ox
            okx = (src >= 0) & (src < CW_)
            line[okx] = chin[d][src[okx]] + oy
            yy = np.arange(CH_)[:, None]
            cc[yy <= line[None, :]] = 0
            col[sl] = cc
    return body, hand, col


def install(root, write=True):
    res = os.path.join(root, "Assets/Resources")
    b = build(res)
    for k, v in sorted(b["info"].items()):
        print("d%d f%d iou %.3f scale %.2f foot (%d, %d) sole row %d" % (k + v))
    body, hand, col = sheets(res, b)
    if not write:
        return b, body, hand, col
    os.makedirs(SAVE, exist_ok=True) if not os.environ.get("ATK_NO_BACKUP") else None
    for rel in () if os.environ.get("ATK_NO_BACKUP") else (SHEETS + "attack.png", SHEETS + "hand/attack.png", SHEETS + "collar/attack.png", SKIN + "body.json", SKIN + "class.json"):
        dst = os.path.join(SAVE, rel.replace("/", "__"))
        if not os.path.exists(dst):
            shutil.copyfile(os.path.join(res, rel), dst)
    if not os.environ.get("ATK_NO_BACKUP") and not os.path.exists(os.path.join(SAVE, "backup-class.json")) and os.path.exists(BACKUP_CLASS):
        shutil.copyfile(BACKUP_CLASS, os.path.join(SAVE, "backup-class.json"))
    Image.fromarray(body).save(os.path.join(res, SHEETS, "attack.png"))
    Image.fromarray(hand).save(os.path.join(res, SHEETS, "hand/attack.png"))
    Image.fromarray(col).save(os.path.join(res, SHEETS, "collar/attack.png"))
    p = os.path.join(res, SKIN, "body.json")
    bj = json.load(open(p, encoding="utf-8"))
    for h in bj["head"]:
        if h["anim"] == "attack":
            h["x"], h["y"] = b["head"][(h["dir"], h["f"])]
            h["angle"] = 0
    json.dump(bj, open(p, "w", encoding="utf-8"), indent=1)
    for path in (os.path.join(res, SKIN, "class.json"),) + (() if os.environ.get("ATK_NO_BACKUP") else (BACKUP_CLASS,)):
        if not os.path.exists(path):
            continue
        cc = json.load(open(path, encoding="utf-8"))
        cc["grips"] = [g for g in cc["grips"] if g["anim"] != "attack"] + b["grips"]
        json.dump(cc, open(path, "w", encoding="utf-8"), indent=1)
        print("attack grips ->", path)
    print("installed the 3D-pose attack under", res)
    return b, body, hand, col


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "install":
        install(sys.argv[2])
    elif cmd == "check":
        install(sys.argv[2], write=False)
    else:
        print(__doc__)
