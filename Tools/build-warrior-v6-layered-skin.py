"""v6 Warrior LAYERED test skin (01/12/2026): HEADLESS weaponless v6 body (idle 1 frame + attack 8 frames, 8 Dir8 rows each, left dirs
drawn, not mirrored) + a swappable GREY head layer per hairstyle (H = style, Shift+H = colour, HeroRecolor through the hair mask) on a
per-frame head anchor (warrior_v6_head_layer) + the swappable sword / shield of the "trickster-baked" skin on per-frame grips
(warrior_v6_layered_grips). Replaces the Warrior trickster-baked test skin ONLY under the given root.

usage: python Tools/build-warrior-v6-layered-skin.py check OUT.png        offline composite as the game draws it (8 dirs x idle + 8 frames)
       python Tools/build-warrior-v6-layered-skin.py hair OUT.png         offline: each hairstyle x 8 dirs (idle) x a few colours + attack
       python Tools/build-warrior-v6-layered-skin.py install ROOT         write sheets + json under ROOT/Assets/Resources (a BUILD COPY:
                                                                          another agent installs test skins into the repo, do not race it)
Sheets: Sprites/classes/warrior/body/trickster-baked/{idle,attack}.png (rows = Dir8, columns = frames, cell 406 x 510, feet 498),
hand/{idle,attack}.png (only the right fist, drawn over the sword), collar/idle.png emptied; heads head-v6-<n>.png (+ -mask, R = hair) =
8 cells in a row, pivot ANCHOR (the idle body frame); body.json head[] x / y = ANCHOR + the frame's neck offset.
Order in game (HeroLayeredView): sword / shield behind (+1) < body (+2) < head (+3) < sword front (+4) < shield front (+5) < hand (+6).
Attack timing = the Warrior lock slash: 8 frames at WarriorSlashFeel.FrameStartMs (0, 30, 70, 95, 120 impact, 175, 245, 320 of 400 ms).
"""
import json
import math
import os
import pickle
import sys
import tempfile

import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import warrior_v6_layered_cells as C  # noqa: E402
import warrior_v6_layered_grips as G  # noqa: E402
import warrior_v6_head_layer as HL  # noqa: E402
import warrior_v6_walk as WK  # noqa: E402
import warrior_v62_walk as WK2  # noqa: E402
import warrior_v6_v61_adjust as V61  # noqa: E402

REPO = C.ROOT
WEAPONS_JSON = os.path.join(C.SRC, "layered/weapons.json")
SKIN = "Data/classes/warrior/test-skins/trickster-baked/"
SHEETS = "Sprites/classes/warrior/body/trickster-baked/"
FIST_R = 17  # px around the right fist copied into the hand layer
HAIR_RAMP = "#FB9343,#FC9544,#FDD876,#FDDF89,#B4501E"  # default = the approved v6 yellow (median idle colour at each Ramp5 knot of the grey head; line darkened)
CACHE = os.path.join("D:/temp" if os.path.isdir("D:/temp") else tempfile.gettempdir(), "warrior-v6-layered-cache.pkl")  # C: full (02/12)


def attack_head_offsets(atk, heads):
    """{(dir, pose): (dx, dy)} of the style-0 head on each original attack frame."""
    # attack head offsets (01/12, feet fix): the style-0 head registered on the head of the ORIGINAL attack frame (the whole drawing,
    # feet on feetY) by alpha IoU above its chin; the neck-top tracking of the redrawn headless bodies jumped 20-120 px (fists / arms).
    headoff = {}
    for d in range(8):
        for p in range(len(atk[d])):
            o = atk[d][p]
            ref = o[..., 3] > 128
            region = np.zeros(ref.shape, bool)
            region[:HL.chin_row(o) + 2] = True
            h0 = heads[0][d]

            def make(dx, dy, h0=h0):
                out = np.zeros_like(h0)
                H, W = h0.shape[:2]
                ys0, ys1, xs0, xs1 = max(0, dy), min(H, H + dy), max(0, dx), min(W, W + dx)
                out[ys0:ys1, xs0:xs1] = h0[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx]
                return out
            v, dx, dy = HL.search(make, ref, region, rng=60, step=3)
            headoff[(d, p)] = (dx, dy)
    print("attack head offsets:", headoff)
    return headoff


def _shift(img, dx, dy):
    out = np.zeros_like(img)
    H, W = img.shape[:2]
    ys0, ys1, xs0, xs1 = max(0, dy), min(H, H + dy), max(0, dx), min(W, W + dx)
    if ys1 > ys0 and xs1 > xs0:
        out[ys0:ys1, xs0:xs1] = img[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx]
    return out


def _head_err(body, head, ref, dx, dy, band):
    """Mean colour difference (alpha mismatch = 255) of body + head shifted (dx, dy) vs ref inside band (y0, y1, x0, x1)."""
    y0, y1, x0, x1 = band
    b = body[y0:y1, x0:x1].astype(np.float32)
    h = _shift(head, dx, dy)[y0:y1, x0:x1].astype(np.float32)
    r = ref[y0:y1, x0:x1].astype(np.float32)
    a = h[..., 3:4] / 255.0
    rgb = b[..., :3] * (1 - a) + h[..., :3] * a
    al = np.maximum(b[..., 3], h[..., 3]) > 128
    ra = r[..., 3] > 128
    diff = np.abs(rgb - r[..., :3]).mean(-1)
    diff[al != ra] = 255
    m = al | ra
    return float(diff[m].mean()) if m.any() else 255.0


def head_bottom(c, d):
    """Lowest row of the in-game head of dir d (style 0) that is wider than 40 px (jaw / nape, not the thin drawn neck stub)."""
    head = scaled_head(c, "heads", 0, d)
    return int(np.nonzero(((head[..., 3] > 128).sum(1)) > 40)[0].max())


def back_neck_match(c):
    """Back views (3 up-right, 4 up, 5 up-left): the colour registration of attack_refit is decided by the hair (no face), and the redrawn
    headless back bodies left 10-20 px of bare neck between hair and hood (01/12, user: attack neck too long). There the head dy is set so
    that (body neck top - head bottom) equals that dir's idle value (idle already matches the approved whole idle via NECK_FIX)."""
    for d in (3, 4, 5):
        hb = head_bottom(c, d)
        n0 = c["necks"][("idle", d, 0)]
        idle_gap = n0[1] - (hb + NECK_FIX.get(d, (0, 0))[1])
        for (dd, p), (dx, dy) in list(c["headfit"].items()):
            if dd != d:
                continue
            body = c["bodies"][("attack", d, p)]
            n = HL.neck_top(body, n0[0])
            c["necks"][("attack", d, p)] = n
            c["headfit"][(d, p)] = (dx, int(round(n[1] - idle_gap - hb)))
    c["backNeck"] = True


def attack_refit(c, atk):
    """Per attack frame (01/12, user: attack neck off-centre and too long): the ORIGINAL whole attack frame (with its painted head, feet on
    feetY) is the truth. 1) body: headless figure rescaled 0.97-1.36 x and x-searched (feet stay on feetY) for the best alpha IoU with the
    whole frame below its shoulders; 2) head: the in-game head of that dir (scaled_head, style 0) shifted (dx, dy) for the least colour
    difference with the whole frame in the head / neck / collar band. c["headfit"][(d, p)] = (dx, dy) is the final offset of the head
    from ANCHOR: NECK_FIX is NOT added on attack (it is an idle correction)."""
    fit = {}
    for d in range(8):
        head = scaled_head(c, "heads", 0, d)
        for p in range(len(atk[d])):
            key = ("attack", d, p)
            ref = atk[d][p]
            ra = ref[..., 3] > 128
            ys = np.nonzero(ra.any(1))[0]
            top, h = int(ys.min()), int(ys.max() - ys.min())
            region = np.zeros(ra.shape, bool)
            region[top + int(0.5 * h):] = True
            base, _ = HL.body_cell(key, ref)
            s0 = HL.BODY_SCALE[key]
            best = None
            for k in np.arange(0.97, 1.361, 0.03):  # the fit's chin -> sole height counted the neck stub: bodies came out short
                b, _ = HL.body_cell(key, ref, s0 * k)
                v = HL.iou((b[..., 3] > 128) & region, ra & region)
                if best is None or v > best[0]:
                    best = (v, b, k)
            body = best[1]
            c["bodies"][key] = body
            band = (max(0, top - 4), min(C.CELL_H, top + int(0.62 * h)), 40, C.CELL_W - 40)
            hb = None
            for dy in range(-48, 49, 3):
                for dx in range(-30, 31, 3):
                    e = _head_err(body, head, ref, dx, dy, band)
                    if hb is None or e < hb[0]:
                        hb = (e, dx, dy)
            e, bx, by = hb
            for dy in range(by - 2, by + 3):
                for dx in range(bx - 2, bx + 3):
                    e2 = _head_err(body, head, ref, dx, dy, band)
                    if e2 < hb[0]:
                        hb = (e2, dx, dy)
            fit[key[1:]] = (hb[1], hb[2])
            print("refit", d, p, "body x%.2f iou %.3f" % (best[2], best[0]), "head", hb[1:], "err %.1f" % hb[0])
    c["headfit"] = fit
    c["attackRefit"] = True
    back_neck_match(c)


def fix_back_bodies(c, atk):
    """Back-view attack bodies (up-right, up, up-left) rescaled so their neck stub top sits NECK_TUCK px above the bottom of the head
    placed on that frame (01/12: the back views have no chin, the chin guess left the up bodies ~20 % small under a floating head)."""
    for d in (3, 4, 5):
        h0 = c["heads"][0][d]
        hair = (h0[..., 3] > 128) & ~C.skin(h0)  # hair only: the head cell also carries a drawn neck stub below the nape
        hb = int(np.nonzero(hair.any(1))[0].max())
        for p in range(len(atk[d])):
            key = ("attack", d, p)
            body, _ = HL.body_cell(key, atk[d][p])  # fresh fit as the base (the cached body may already be rescaled)
            s_cur = HL.BODY_SCALE[key]
            top = int(np.nonzero((body[..., 3] > 128).any(1))[0].min())
            dx, dy = c["headoff"][(d, p)]
            target = hb + dy + NECK_FIX.get(d, (0, 0))[1] - NECK_TUCK
            fig_h = (C.FEET - top + 1) / s_cur
            c["bodies"][key], _ = HL.body_cell(key, atk[d][p], (C.FEET - target + 1) / fig_h)
            c["necks"][key] = HL.neck_top(c["bodies"][key], c["necks"][("idle", d, 0)][0])
    c["backFixed"] = True


NECK_TUCK = 16


WALK_CACHE = os.path.join("D:/temp" if os.path.isdir("D:/temp") else tempfile.gettempdir(), "warrior-v62-walk-cache.pkl")  # C: fills up (02/12)


def apply_walk(c):
    """V6.2 walk redo (02/12, Tools/warrior_v62_walk.py): for the dirs whose new pictures exist, replaces the walk bodies of the old walk
    and adds c["walkFit"] {(d, f): head (dx, dy) vs ANCHOR, read on the WHOLE frame}, c["walkGrips"] {d: per-frame sword / shield fits},
    c["walkWhole"] {d: whole cells}, c["walkInfo"]. Cached on its own (the walk pictures change often)."""
    files = [p for p in WK2.FILES if os.path.exists(p)]
    here = os.path.dirname(os.path.abspath(__file__))
    stamp = [(p, os.path.getmtime(p)) for p in files] + [(f, os.path.getmtime(os.path.join(here, f))) for f in ("warrior_v62_walk.py", "warrior_v6_layered_grips.py")]
    stamp.append(c["stamp"])
    w = None
    if os.path.exists(WALK_CACHE):
        with open(WALK_CACHE, "rb") as fh:
            w = pickle.load(fh)
        if w.get("stamp") != stamp:
            w = None
    if w is None:
        idle_b = {d: c["bodies"][("idle", d, 0)] for d in range(8)}
        bodies, wholes, info = WK2.cells(idle_b)
        print("v62 walk fits (k, [(iou whole->body, scale)]):", info)
        fit, err = {}, {}
        for d, frames in bodies.items():
            fx, fy = NECK_FIX.get(d, (0, 0))
            for f, b in enumerate(frames):
                (dx, dy), err[(d, f)] = WK2.collar_track(idle_b[d], b)
                fit[(d, f)] = (fx + dx, fy + dy)  # the idle head offset (NECK_FIX) carried by the collar
        print("v62 walk head offsets (collar-tracked):", fit, "err", err)
        res = os.path.join(REPO, "Assets/Resources")
        ent = weapons()
        sword = item_art(ent, "weapon", 0, 0, res)
        shields = {v: item_art(ent, "offhand", v, 0, res) for v in range(1, 9)}
        # V6.4 dirs (03/12): no sword drawn in the pictures -> sword / shield on the fists tracked in the new bodies (all_grips fallback)
        v62b = {d: v for d, v in bodies.items() if d not in WK2.V64}
        idle_fists = {d: G.WALK_IDLE_FISTS.get(d, G.FISTS[d]["idle"]) for d in range(8)}
        v64f = WK.fists({d: bodies[d] for d in WK2.V64 if d in bodies}, idle_fists, idle_b)
        print("v64 walk fists (R, L):", v64f)
        if WK2.CARRY:  # 02/12 sword-carry redo: hilt + angle read from the new whole frames, no idle clamp
            gr, rep = WK2.grips_carry(v62b, wholes, {d: G.WALK_IDLE_FISTS.get(d, G.FISTS[d]["idle"]) for d in range(8)}, idle_b, sword, place, lambda d, f: 0)
            print("v62 walk sword (angle, tip clearance above the sole before the shoe squash):", rep)
        else:
            gr = WK2.grips(bodies, wholes, {d: G.WALK_IDLE_FISTS.get(d, G.FISTS[d]["idle"]) for d in range(8)}, idle_b, sword, shields, place)
        print("v62 walk grips:", gr)
        w = {"stamp": stamp, "bodies": bodies, "wholes": wholes, "info": info, "fit": fit, "err": err, "grips": gr, "v64fists": v64f}
        with open(WALK_CACHE, "wb") as fh:
            pickle.dump(w, fh)
    for d, frames in w["bodies"].items():
        for f, b in enumerate(frames):
            c["bodies"][("walk", d, f)] = b
            c["necks"][("walk", d, f)] = HL.neck_top(b, c["necks"][("idle", d, 0)][0])
            _shoes.pop(("walk", d, f), None)
    c["walkFit"], c["walkGrips"], c["walkWhole"], c["walkInfo"] = w["fit"], w["grips"], w["wholes"], w["info"]
    for d, seq in w.get("v64fists", {}).items():  # V6.4: the hand layer + sword / shield grips follow the fists of the new bodies
        seq = list(star_fists(w["bodies"][d], seq, d))  # after the cache: the star picker changes without the slow walk refit
        for f in range(len(seq)):
            if (d, f) in V64_FIST_FIX:  # by-eye fists are GAME px (installed sheet): back to the body cell before the shoe squash
                lost = shoe_body(c, ("walk", d, f))[1]
                seq[f] = tuple((x, y - lost) for x, y in V64_FIST_FIX[(d, f)])
        c["walkFists"][d] = seq
    # neck = idle neck, measured: the collar tracking can be off by a few px (the walk collars are redrawn), so each frame's head dy is
    # moved by (its visible neck - the idle neck of that dir) (neck_len: first clothes row under the jaw - jaw row)
    # 02/12 rewrite: corrected on the VISIBLE neck (neck_metrics: skin run under the jaw as the game draws it) and the head dx over the
    # body's neck stub, both = the idle of that dir; 3 passes (the collar layer follows the head)
    # NO automatic neck correction any more (02/12): both neck readers misread the walk bodies (the hood lining / dark neck hole under the
    # chin is not skin and not collar). The head rides on the collar track; WALK_DY / WALK_DX (anchor()) are set per dir by LOOKING at
    # the zoomed neck strips (idle | walk | whole ChatGPT frame, 2 px grid, Tools: walkneck) until the chin / nape sits on the collar
    # like the idle and the whole frame.
    return c


def star_blobs(cell, y0=300, y1=388):
    """Centres of the gold stars on the backs of the V6.4 walk gloves (both gloves carry one): bright yellow blobs about 12-26 px square
    at hand height (the shorts' orange stripes are narrower, the belt studs smaller; the stars on the shorts sit below y1)."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    yel = (cell[..., 3] > 128) & (r > 0.85) & (g > 0.6) & (b < 0.5) & (r - b > 0.45)
    yel[:y0] = False
    yel[y1:] = False
    lab, n = ndimage.label(yel)
    out = []
    for i in range(1, n + 1):
        ys, xs = np.nonzero(lab == i)
        w, h = xs.max() - xs.min() + 1, ys.max() - ys.min() + 1
        if 12 <= w <= 26 and 10 <= h <= 24 and len(xs) >= 50:
            out.append((float(xs.mean()), float(ys.mean())))
    return out


# V6.4 arm phase (ChatGPT's walk table, + = right arm forward): which star is the sword (right) fist. Side views: the more forward glove
# when the right arm swings forward, the more backward one when it swings back; other dirs: the right hand's screen side.
V64_ARM_PHASE = [1, 0.6, 0, -0.6, -1, -0.6, 0, 0.6]
V64_FORWARD = {2: 1, 6: -1}  # +x is forward facing right
V64_R_SIDE = {0: -1, 1: -1, 7: -1, 3: 1, 4: 1, 5: 1}  # right fist on the screen left (-1) / right (+1)


def star_fists(frames, tracked, d):
    """V6.4 walk fists (R, L) per frame from the glove stars (see V64_ARM_PHASE); a frame with one star keeps the tracker's other fist,
    neutral frames follow continuity. V64_FIST_FIX (by eye) still wins after this."""
    out, prev = [], list(tracked[0])
    for f, cell in enumerate(frames):
        st = sorted(star_blobs(cell))  # by x
        cur = list(tracked[f])
        ph = V64_ARM_PHASE[f % 8]
        if len(st) >= 2:
            a, b = st[0], st[-1]  # screen-left, screen-right
            if d in V64_FORWARD and abs(ph) > 0.1:
                fwd, back = (b, a) if V64_FORWARD[d] > 0 else (a, b)
                cur = [fwd, back] if ph > 0 else [back, fwd]
            elif d in V64_R_SIDE:
                cur = [a, b] if V64_R_SIDE[d] < 0 else [b, a]
            else:
                cur = min(([a, b], [b, a]), key=lambda p: np.hypot(p[0][0] - prev[0][0], p[0][1] - prev[0][1]))
        elif len(st) == 1:
            k = int(np.argmin([np.hypot(st[0][0] - p[0], st[0][1] - p[1]) for p in prev]))
            cur[k] = st[0]
        out.append(tuple(cur))
        prev = cur
    return out


def build():
    c = build_base()
    return apply_walk(c)


def build_base():
    """Everything the skin needs, cached (registration is slow): bodies, hands, head offsets, heads, masks."""
    srcs = sorted(os.path.join(dp, f) for dp, _, fs in os.walk(C.SRC) for f in fs if f.endswith(".png") and "/src" in dp.replace("\\", "/")
                  and not f.startswith("v62walk-")  # the V6.2 walk pictures have their own cache (apply_walk)
                  and "/walk-v64/" not in dp.replace("\\", "/") + "/"  # V6.4 walk pictures too (03/12)
                  and "/weapons/" not in dp.replace("\\", "/"))  # weapon set art (02/12, not body art) must not rebuild the 40 min body cache
    stamp = [(p, os.path.getmtime(p)) for p in srcs] + [(f, os.path.getmtime(os.path.join(os.path.dirname(__file__), f)))
                                                         for f in ("warrior_v6_layered_cells.py", "warrior_v6_head_layer.py", "warrior_v6_walk.py")]
    if os.path.exists(CACHE):
        with open(CACHE, "rb") as fh:
            c = pickle.load(fh)
        if c["stamp"] == stamp:
            if "headoff" not in c or "backFixed" not in c or "attackRefit" not in c:  # cache from before the attack fixes (01/12)
                atk = C.attack_cells()[0]
                if "headoff" not in c:
                    c["headoff"] = attack_head_offsets(atk, c["heads"])
                attack_refit(c, atk)
                with open(CACHE, "wb") as fh:
                    pickle.dump(c, fh)
            if "backNeck" not in c:
                back_neck_match(c)
                with open(CACHE, "wb") as fh:
                    pickle.dump(c, fh)
            return c
    idle, _, _, _ = C.idle_cells()
    atk, ks = C.attack_cells()
    print("attack scales per picture:", {k: round(v, 3) for k, v in ks.items()})
    bodies, fits = {}, {}
    for d in range(8):
        bodies[("idle", d, 0)], fits[("idle", d)] = HL.body_cell(("idle", d, 0), idle[d])
        for p in range(len(atk[d])):
            bodies[("attack", d, p)], fits[("attack", d, p)] = HL.body_cell(("attack", d, p), atk[d][p])
        # one body scale per dir (the poses of a row are drawn at one size; the chin of the back views is a guess, 01/12: up / up-left
        # poses 2-3 came out ~15 % small): poses more than 4 % off the median are redone at the median
        sc = [HL.BODY_SCALE[("attack", d, p)] for p in range(len(atk[d]))]
        med = float(np.median(sc))
        for p in range(len(atk[d])):
            if abs(sc[p] / med - 1) > 0.04:
                bodies[("attack", d, p)], fits[("attack", d, p)] = HL.body_cell(("attack", d, p), atk[d][p], med)
    print("body fits (alpha IoU below the chin):", {k: round(v, 3) for k, v in fits.items()})
    necks = {}
    for d in range(8):
        n0 = HL.neck_top(bodies[("idle", d, 0)])
        necks[("idle", d, 0)] = n0
        for p in range(len(atk[d])):
            necks[("attack", d, p)] = HL.neck_top(bodies[("attack", d, p)], n0[0])
    heads, info = HL.heads(idle)
    print("head fits:", info)
    headoff = attack_head_offsets(atk, heads)
    masks = {si: {d: HL.hair_mask(heads[si][d]) for d in range(8)} for si in heads}
    walk = WK.cells({d: bodies[("idle", d, 0)] for d in range(8)})
    wfists = WK.fists(walk, {d: G.WALK_IDLE_FISTS.get(d, G.FISTS[d]["idle"]) for d in range(8)}, {d: bodies[("idle", d, 0)] for d in range(8)})
    for d, frames in walk.items():
        for f, cell in enumerate(frames):
            bodies[("walk", d, f)] = cell
            necks[("walk", d, f)] = HL.neck_top(cell, necks[("idle", d, 0)][0])
    c = {"stamp": stamp, "bodies": bodies, "necks": necks, "heads": heads, "masks": masks, "walkFists": wfists, "walkDirs": sorted(walk),
         "headoff": headoff}
    attack_refit(c, atk)
    with open(CACHE, "wb") as fh:
        pickle.dump(c, fh)
    return c


# Head offset (dx, dy) per dir, every anim (01/12, user: neck longer in the left / up idles than in the approved whole idle): the composite
# (headless idle body + style-0 head) registered on the whole idle of the same dir (cells.idle_cells: the weaponless edit of the approved
# idle, same frame) by the colour difference in the head + neck band gave dx and a first dy (up / left 2-7 px); dy then raised by eye on
# docs/reference/character-trickster-style/v6-warrior-neck-fix.png until the chin / nape meets the hood like the approved whole idle.
# Cause: the heads were placed by their own outline on the edit, the headless left4 / back bodies (ChatGPT) kept a longer neck stub.
NECK_FIX = {2: (-1, 0), 3: (0, -1), 4: (-1, 12), 5: (0, 11), 6: (2, 13), 7: (3, 10)}


# Head scale per dir about the idle neck top (01/12, user: is the head bigger in some dir?). Measured on the approved whole idle and the
# layered heads (Tools/warrior_v6_head_size_check.py, docs/reference/character-trickster-style/v6-warrior-head-size-check.png): hair box
# height within 3 % in every dir, but the DOWN face is drawn bigger (iris height 28 px vs 22-24 in the other 7 dirs, eye -> chin about
# +12 %): ChatGPT drew the down picture group at a bigger face scale, as in the female set. 0.94 meets both halfway (face +5 %, hair -3 %).
HEAD_SCALE = {0: 0.94}

# v6.1 (01/12, user approved ChatGPT's compromise, docs/reference/character-trickster-style/chibi-reference-compare-chatgpt.txt):
# head x0.94 in every dir (times HEAD_SCALE: down 0.88), neck 2 px shorter (head lowered, every anim; the visible neck is ~10-12 px),
# shoes 18 % lower / 8 % narrower by warp (V61.shoe_squash; the figure above moves down by the lost rows, head and fists with it).
# Eyes: V61.eye_shrink exists but EYE_K stays 1.0: at 0.87 the lash line left dark ghosts around the shrunk eye (zoomed check,
# docs/reference/character-trickster-style/v61-warrior-adjust.png) -> smaller eyes need a ChatGPT redraw (rule 11).
HEAD_GLOBAL = 0.93  # 01/12 face normalisation (v6_face_measure.py): Warrior face 36 % of chin->sole -> 34 % like the reference / females
NECK_DROP = 2
WALK_DY = {0: 18, 1: 16, 2: 14, 3: 10, 4: 0, 5: 2, 6: 11, 7: 8}  # V6.2 walk: extra head dy per dir, set by eye on the neck strips (02/12)
V64_DY = {4: -30}  # 04-12 evening, 3D-template walk: up view head sat low (hair hid the hood; user: "walk up sao cổ ngắn vậy"). V6.4 walk (03/12): extra head dy per dir, by eye on Tools/warrior-v64-walk-proof.py neck strips
V64_DX = {}
# V6.4 walk: {(dir, frame): ((right fist = sword), (left fist = shield))} in GAME px (installed walk.png cell), read on 20 px grid strips
# of the installed sheet (03/12): the patch tracker jumps between the two gloves when the arms swing past each other. Right view: the
# sword hand is the near glove (star); left view: the shield hand is the near glove, the sword fist the far one.
V64_FIST_FIX = {
    (2, 0): ((277, 342), (135, 365)), (2, 1): ((235, 362), (267, 342)), (2, 2): ((185, 380), (262, 340)), (2, 3): ((132, 365), (260, 345)),
    (2, 4): ((127, 362), (260, 340)), (2, 5): ((140, 367), (265, 352)), (2, 6): ((177, 380), (260, 357)), (2, 7): ((242, 357), (142, 362)),
    (6, 0): ((135, 330), (245, 362)), (6, 1): ((145, 350), (190, 372)), (6, 2): ((235, 350), (202, 377)), (6, 3): ((250, 362), (165, 362)),
    (6, 4): ((255, 355), (132, 345)), (6, 5): ((240, 355), (175, 365)), (6, 6): ((240, 350), (195, 375)), (6, 7): ((140, 330), (240, 362)),
    (0, 0): ((137, 365), (270, 365)), (0, 1): ((140, 367), (270, 367)), (0, 2): ((140, 367), (267, 367)), (0, 3): ((140, 365), (265, 365)),
    (0, 4): ((137, 350), (275, 342)), (0, 5): ((142, 367), (270, 365)), (0, 6): ((142, 365), (265, 365)), (0, 7): ((140, 352), (267, 355)),
    (4, 0): ((272, 367), (137, 365)), (4, 1): ((267, 355), (140, 367)), (4, 2): ((267, 345), (135, 367)), (4, 3): ((265, 355), (135, 372)),
    (4, 4): ((265, 347), (132, 367)), (4, 5): ((265, 355), (135, 355)), (4, 6): ((262, 345), (132, 367)), (4, 7): ((260, 347), (132, 367)),
    (1, 0): ((165, 357), (270, 345)), (1, 1): ((145, 362), (275, 350)), (1, 2): ((142, 377), (272, 362)), (1, 3): ((132, 365), (265, 342)),
    (1, 4): ((120, 347), (272, 345)), (1, 5): ((142, 367), (275, 345)), (1, 6): ((145, 357), (280, 350)), (1, 7): ((145, 367), (267, 340)),
}
# 04/12 evening: all 8 walk dirs redrawn over the 3D pose template (walk-v64/src/*-3d.png): the by-eye fists above belong
# to the old pictures, so they are dropped for every redrawn dir (the tracker reads the new fists).
V64_3DPOSE_DIRS = {0, 1, 2, 3, 4, 5, 6, 7}
V64_FIST_FIX = {k: v for k, v in V64_FIST_FIX.items() if k[0] not in V64_3DPOSE_DIRS}
# d1 (down-right) 3D-template walk: the tracker put the shield fist on a star of the shorts; fists read on the 2x grid
# (warrior-v64-walk-proof.py grid 1), ((right fist = sword), (left fist = shield)) in game px, 04-12 evening
V64_FIST_FIX.update({
    (1, 0): ((165, 330), (255, 360)), (1, 1): ((175, 365), (258, 355)), (1, 2): ((158, 372), (258, 342)),
    (1, 3): ((112, 355), (275, 315)), (1, 4): ((110, 345), (268, 312)), (1, 5): ((115, 345), (268, 318)),
    (1, 6): ((155, 358), (268, 335)), (1, 7): ((225, 338), (258, 355)),
})
# d5 / d6 / d7 (left views) read the same way (04-12 evening): the tracker jumped to the hips / shorts for the shield fist
V64_FIST_FIX.update({
    (5, 0): ((240, 330), (122, 337)), (5, 1): ((245, 337), (120, 340)), (5, 2): ((252, 342), (117, 342)),
    (5, 3): ((280, 337), (120, 292)), (5, 4): ((280, 337), (122, 290)), (5, 5): ((280, 337), (125, 292)),
    (5, 6): ((255, 340), (117, 340)), (5, 7): ((240, 330), (125, 337)),
    (6, 0): ((157, 312), (250, 370)), (6, 1): ((147, 327), (247, 370)), (6, 2): ((205, 330), (207, 372)),
    (6, 3): ((235, 350), (145, 335)), (6, 4): ((235, 350), (155, 330)), (6, 5): ((225, 350), (167, 355)),
    (6, 6): ((210, 345), (207, 372)), (6, 7): ((155, 325), (240, 365)),
    (7, 0): ((150, 307), (305, 352)), (7, 1): ((147, 317), (287, 362)), (7, 2): ((150, 355), (245, 370)),
    (7, 3): ((165, 350), (235, 337)), (7, 4): ((160, 350), (215, 335)), (7, 5): ((160, 350), (227, 360)),
    (7, 6): ((147, 347), (245, 372)), (7, 7): ((142, 320), (302, 352)),
})
WALK_DX = {2: -6}  # V6.2 walk: extra head dx per dir (d2 / d6: head over the torso, not pushed forward), by eye (02/12)
SHOE_KY, SHOE_KX = 0.82, 0.92
EYE_K = 1.0
_shoes = {}


def shoe_body(c, key):
    """(body with smaller shoes, lost rows) of a body cell key, cached."""
    if key not in _shoes:
        b, lost, _ = V61.shoe_squash(c["bodies"][key], SHOE_KY, SHOE_KX)
        _shoes[key] = (b, lost)
    return _shoes[key]


def scaled_head(c, key, si, d):
    """Head cell (key "heads") or its mask (key "masks") of style si, dir d, scaled by HEAD_SCALE about the idle neck top of that dir."""
    img = c[key][si][d]
    if key == "heads" and EYE_K != 1.0 and d in (0, 1, 2, 6, 7):
        img = V61.eye_shrink(img, c["masks"][si][d], EYE_K)[0]
    k = HEAD_SCALE.get(d, 1.0) * HEAD_GLOBAL
    if k == 1.0:
        return img
    nx, ny = c["necks"][("idle", d, 0)]
    H, W = img.shape[:2]
    r = C.resize(img, k)
    out = np.zeros_like(img)
    x0, y0 = int(round(nx - nx * k)), int(round(ny - ny * k))
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(H, y0 + r.shape[0]), min(W, x0 + r.shape[1])
    out[ys0:ys1, xs0:xs1] = r[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    if key == "masks":
        out[..., 3] = 255
    return out


def anchor(c, anim, d, p):
    """Head anchor of a frame: ANCHOR + neck offset from the idle body of the same dir (+ NECK_FIX of that dir, every anim)."""
    fx, fy = NECK_FIX.get(d, (0, 0))
    lost = shoe_body(c, (anim, d, p))[1] + NECK_DROP  # v6.1: shorter shoes pull the figure down, shorter neck
    if anim == "attack":  # registered on the whole attack frame with the in-game head: no NECK_FIX on top (attack_refit)
        ox, oy = c["headfit"][(d, p)]
        return HL.ANCHOR[0] + ox, HL.ANCHOR[1] + oy + lost
    if anim == "walk" and (d, p) in c.get("walkFit", {}):  # V6.2 walk: registered on ChatGPT's whole walk frame (apply_walk)
        ox, oy = c["walkFit"][(d, p)]
        if d in WK2.V64:  # V6.4 walk: own by-eye corrections (neck strips)
            return HL.ANCHOR[0] + ox + V64_DX.get(d, 0), HL.ANCHOR[1] + oy + lost + V64_DY.get(d, 0)
        return HL.ANCHOR[0] + ox + WALK_DX.get(d, 0), HL.ANCHOR[1] + oy + lost + WALK_DY.get(d, 0)
    n0, n =c["necks"][("idle", d, 0)], c["necks"][(anim, d, p)]
    return HL.ANCHOR[0] + (n[0] - n0[0]) + fx, HL.ANCHOR[1] + (n[1] - n0[1]) + fy + lost


def frame(c, anim, d, f):
    """(body, hand, (ax, ay)) of a game frame."""
    p = 0 if anim == "idle" else f if anim == "walk" else G.POSE_OF_FRAME[f]
    body, lost = shoe_body(c, (anim, d, p))
    if anim == "walk" and d in c.get("walkGrips", {}):
        fist = c["walkGrips"][d][f][0][:2]  # the fitted sword grip = the right fist
    else:
        fist = G.FISTS[d]["idle"][0] if anim == "idle" else c["walkFists"][d][f][0] if anim == "walk" else G.FISTS[d]["atk"][p][0]
    return body, fist_layer(body, (fist[0], fist[1] + lost)), anchor(c, anim, d, p)


def collar_cell(c, anim, d, f):
    """Collar layer of a frame (01/12, user: neck drawn OUTSIDE the hood in right / left / up; HeroLayeredView now draws head 7-9 over the
    body 2 and the body's collar 10 over the head): the body's own clothes (non-skin px) where the placed head's NECK STUB lies (head
    skin below its jaw, both hairstyles, dilated 2 px), so the hood / collar covers the bottom of the neck; hair never goes under it."""
    body, _, (ax, ay) = frame(c, anim, d, f)
    dx, dy = int(round(ax - HL.ANCHOR[0])), int(round(ay - HL.ANCHOR[1]))
    stub = np.zeros(body.shape[:2], bool)
    for si in range(len(HL.STYLES)):
        h = scaled_head(c, "heads", si, d)
        a = h[..., 3] > 100
        rows = np.nonzero(a.sum(1) > 40)[0]
        if not len(rows):
            continue
        jaw = rows.max()
        st = a & C.skin(h)
        st[:jaw + 3] = False
        stub |= _shift(st.astype(np.uint8), dx, dy).astype(bool)
    stub = ndimage.binary_dilation(stub, iterations=2)
    out = np.zeros_like(body)
    keep = stub & (body[..., 3] > 0) & ~C.skin(body)
    out[keep] = body[keep]
    return out


def collar_sheet(c, anim, nframes):
    W, H = C.CELL_W, C.CELL_H
    sh = np.zeros((H * 8, W * nframes, 4), np.uint8)
    for d in range(8):
        for f in range(nframes):
            sh[d * H:(d + 1) * H, f * W:(f + 1) * W] = collar_cell(c, anim, d, f)
    return sh


def sheets(c):
    W, H = C.CELL_W, C.CELL_H
    si = np.zeros((H * 8, W, 4), np.uint8)
    sa = np.zeros((H * 8, W * G.FRAMES, 4), np.uint8)
    hi, ha = np.zeros_like(si), np.zeros_like(sa)
    for d in range(8):
        b, h, _ = frame(c, "idle", d, 0)
        si[d * H:(d + 1) * H], hi[d * H:(d + 1) * H] = b, h
        for f in range(G.FRAMES):
            b, h, _ = frame(c, "attack", d, f)
            sa[d * H:(d + 1) * H, f * W:(f + 1) * W], ha[d * H:(d + 1) * H, f * W:(f + 1) * W] = b, h
    return si, sa, hi, ha


def walk_sheets(c):
    W, H = C.CELL_W, C.CELL_H
    sw = np.zeros((H * 8, W * WK.FRAMES, 4), np.uint8)
    hw = np.zeros_like(sw)
    for d in range(8):
        for f in range(WK.FRAMES):
            b, h, _ = frame(c, "walk", d, f)
            sw[d * H:(d + 1) * H, f * W:(f + 1) * W], hw[d * H:(d + 1) * H, f * W:(f + 1) * W] = b, h
    return sw, hw


def all_grips(c):
    """Idle + attack grips (warrior_v6_layered_grips) + walk: idle sword angle / order and shield view per dir on the tracked fists."""
    out = G.grips()
    for g in out:  # v6.1 shorter shoes: fists moved down with the figure
        p = 0 if g["anim"] == "idle" else G.POSE_OF_FRAME[g["f"]]
        g["y"] = round(g["y"] + shoe_body(c, (g["anim"], g["dir"], p))[1], 1)
    for d in range(8):
        for f in range(WK.FRAMES):
            lw = shoe_body(c, ("walk", d, f))[1]
            if d in c.get("walkGrips", {}):  # V6.2 walk: sword / shield fitted per frame on the whole frame (apply_walk)
                (sx, sy, sa, sb, _), (hx, hy, ha, hb, _) = c["walkGrips"][d][f]
                out.append(G._g("weapon", "walk", d, f, (sx, sy + lw), sa, sb))
                if d in WK2.CARRY_OVER_SHIELD and not sb:  # 02/12: walk down, the sword is drawn over the shield (as ChatGPT drew it)
                    out[-1]["overShield"] = True
                out.append(G._g("offhand", "walk", d, f, (hx, hy + lw), ha, hb, view=d + 1))
                continue
            r, l = c["walkFists"][d][f]
            r, l = (r[0], r[1] + lw), (l[0], l[1] + lw)
            out.append(G._g("weapon", "walk", d, f, r, G.SWORD[d]["idle"], G.SWORD_BEHIND[d]["idle"]))
            out.append(G._g("offhand", "walk", d, f, l, 0, G.SHIELD_BEHIND[d], view=d + 1))
    return out


def fist_layer(cell, xy):
    """The body pixels within FIST_R of the right fist (soft 3 px edge): drawn over the sword so the fist closes over the hilt."""
    yy, xx = np.mgrid[:cell.shape[0], :cell.shape[1]]
    dist = np.sqrt((xx - xy[0]) ** 2 + (yy - xy[1]) ** 2)
    w = np.clip((FIST_R - dist) / 3.0, 0, 1)
    out = cell.copy()
    out[..., 3] = (cell[..., 3] * w).astype(np.uint8)
    return out


def weapons():
    with open(WEAPONS_JSON, encoding="utf-8") as fh:
        return json.load(fh)["weapons"]


def item_art(entries, part, view, item, res):
    for w in entries:
        if w["part"] == part and w["view"] == view and w["item"] == item:
            return np.array(Image.open(os.path.join(res, w["sheet"] + ".png")).convert("RGBA")), (w["gx"], w["gy"])
    return None, None


def place(canvas, art, grip, x, y, angle):
    """Alpha-composites art rotated clockwise by angle about grip, grip at (x, y) of canvas (PIL image)."""
    a = Image.fromarray(art)
    gx, gy = grip
    pad = int(math.hypot(a.width, a.height)) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2), (0, 0, 0, 0))
    big.paste(a, (int(round(pad - gx)), int(round(pad - gy))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    tmp = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    tmp.paste(big, (int(round(x - pad)), int(round(y - pad))), big)
    canvas.alpha_composite(tmp)


def head_art(c, si, d, tones=None):
    import baked_hair_dye as dye
    h = scaled_head(c, "heads", si, d)
    return dye.recolour(h, scaled_head(c, "masks", si, d), tones or dye.ramp_tones(HAIR_RAMP))


def compose(c, anim, d, f, entries, res, style=0, tones=None, sword_item=0, shield_item=0):
    """One cell drawn in the game's order."""
    body, hand, (ax, ay) = frame(c, anim, d, f)
    grips = [g for g in all_grips(c) if g["anim"] == anim and g["dir"] == d and g["f"] == f]
    W, H = body.shape[1], body.shape[0]
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sw = [g for g in grips if g["part"] == "weapon"][0]
    sh = [g for g in grips if g["part"] == "offhand"][0]
    s_art, s_grip = item_art(entries, "weapon", sw["view"], sword_item, res)
    h_art, h_grip = item_art(entries, "offhand", sh["view"], shield_item, res)
    over = any(w["overHand"] for w in entries if w["part"] == "offhand" and w["view"] == sh["view"])
    over = over and not (sw.get("overShield") and not sw["behind"])  # an overShield sword puts even an OverHand shield under it
    if sw["behind"]:
        place(canvas, s_art, s_grip, sw["x"], sw["y"], sw["angle"])
    if sh["behind"]:
        place(canvas, h_art, h_grip, sh["x"], sh["y"], sh["angle"])
    canvas.alpha_composite(Image.fromarray(body))
    # HeroLayeredView order (02/12 fixed: this proof used to draw the head UNDER the front weapons): body 2, front sword 3, front shield 4
    # (swapped when the weapon grip has overShield), hand 5, head 7-9, collar 10
    front = []
    if not sw["behind"]:
        front.append((3, s_art, s_grip, sw))
    if not sh["behind"] and not over:
        front.append((4, h_art, h_grip, sh))
    if sw.get("overShield") and not sw["behind"]:
        front = [(4 if o == 3 else 3, a, gp, g) for o, a, gp, g in front]
    for _, a, gp, g in sorted(front, key=lambda t: t[0]):
        place(canvas, a, gp, g["x"], g["y"], g["angle"])
    canvas.alpha_composite(Image.fromarray(hand))
    if not sh["behind"] and over:
        place(canvas, h_art, h_grip, sh["x"], sh["y"], sh["angle"])
    head = Image.fromarray(head_art(c, style, d, tones))
    tmp = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    tmp.paste(head, (int(round(ax - HL.ANCHOR[0])), int(round(ay - HL.ANCHOR[1]))), head)
    canvas.alpha_composite(tmp)
    canvas.alpha_composite(Image.fromarray(collar_cell(c, anim, d, f)))  # body collar over the head's neck (HeroLayeredView Ord.Collar)
    return canvas


def check(out_png, res=None):
    res = res or os.path.join(REPO, "Assets/Resources")
    c = build()
    entries = weapons()
    W, H = C.CELL_W, C.CELL_H
    Y0, Y1 = 40, H
    sheet = Image.new("RGBA", (W * 9, (Y1 - Y0) * 8), (214, 196, 160, 255))
    dr = ImageDraw.Draw(sheet)
    for d in range(8):
        for i in range(9):
            anim, f = ("idle", 0) if i == 0 else ("attack", i - 1)
            cell = compose(c, anim, d, f, entries, res).crop((0, Y0, W, Y1))
            sheet.alpha_composite(cell, (i * W, d * (Y1 - Y0)))
            dr.text((i * W + 4, d * (Y1 - Y0) + 4), "d%d %s" % (d, "idle" if i == 0 else "f%d" % (i - 1)), fill=(0, 0, 0, 255))
    sheet.save(out_png)
    print("wrote", out_png)


def hair_sheet(out_png, res=None, colours=(None, 3, 7)):
    """Rows: each style x each colour (None = default, else palettes.json hairRamps index) x 8 dirs idle; last rows: attack f1 / f4 / f6."""
    import baked_hair_dye as dye
    res = res or os.path.join(REPO, "Assets/Resources")
    c = build()
    entries = weapons()
    W = C.CELL_W
    Y0, Y1 = 40, C.CELL_H
    rows = [("idle", si, col) for si in range(len(HL.STYLES)) for col in colours] + [("attack", si, None) for si in range(len(HL.STYLES))]
    sheet = Image.new("RGBA", (W * 8, (Y1 - Y0) * len(rows)), (214, 196, 160, 255))
    dr = ImageDraw.Draw(sheet)
    for r, (anim, si, col) in enumerate(rows):
        tones = dye.palette_tones(col) if col is not None else None
        for d in range(8):
            f = 0 if anim == "idle" else (1, 4, 6, 4, 1, 4, 6, 4)[d]
            cell = compose(c, anim, d, f, entries, res, style=si, tones=tones).crop((0, Y0, W, Y1))
            sheet.alpha_composite(cell, (d * W, r * (Y1 - Y0)))
        dr.text((4, r * (Y1 - Y0) + 4), "%s %s %s" % (HL.STYLES[si][0], anim, "default" if col is None else "palette %d" % col), fill=(0, 0, 0, 255))
    sheet.save(out_png)
    print("wrote", out_png)


def walk_check(out_png, res=None):
    res = res or os.path.join(REPO, "Assets/Resources")
    c = build()
    entries = weapons()
    W = C.CELL_W
    Y0, Y1 = 40, C.CELL_H
    sheet = Image.new("RGBA", (W * 9, (Y1 - Y0) * 8), (214, 196, 160, 255))
    dr = ImageDraw.Draw(sheet)
    for d in range(8):
        for i in range(9):
            anim, f = ("idle", 0) if i == 0 else ("walk", i - 1)
            cell = compose(c, anim, d, f, entries, res).crop((0, Y0, W, Y1))
            sheet.alpha_composite(cell, (i * W, d * (Y1 - Y0)))
            dr.text((i * W + 4, d * (Y1 - Y0) + 4), "d%d %s" % (d, "idle" if i == 0 else "walk f%d" % (i - 1)), fill=(0, 0, 0, 255))
    sheet.save(out_png)
    print("wrote", out_png)


def neck_metrics(c, anim, d, f, raw=None):
    """(visible neck px, head dx) of a frame AS THE GAME DRAWS IT (body, head, collar; no weapons), 02/12 rewrite (user: long necks while
    the old neck_len read 0 px off):
    - neck = median over the 9 columns at the jaw centre of the run of SKIN px straight under the jaw (lowest head row wider than 40 px:
      chin on front views, nape hair on back views) down to the first non-skin px (collar / hood / shirt);
    - head dx = jaw centre x - centre of the body's own drawn neck stub (skin px from clothes_top - 16 to clothes_top + 4): head over
      the torso vs pushed forward / back. raw = (head dx, dy) vs ANCHOR to use instead of the frame's (for the fit search)."""
    body, _, (ax, ay) = frame(c, anim, d, f)
    dx, dy = raw if raw is not None else (int(round(ax - HL.ANCHOR[0])), int(round(ay - HL.ANCHOR[1])))
    head = head_art(c, 0, d)
    a = head[..., 3] > 128
    jaw0 = int(np.nonzero(a.sum(1) > 40)[0].max())
    xs = np.nonzero(a[jaw0])[0]
    cx = int(round((xs.min() + xs.max()) / 2.0)) + dx
    jaw = jaw0 + dy
    canvas = Image.fromarray(body)
    tmp = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    hi = Image.fromarray(head)
    tmp.paste(hi, (dx, dy), hi)
    canvas.alpha_composite(tmp)
    if raw is None:
        canvas.alpha_composite(Image.fromarray(collar_cell(c, anim, d, f)))
    img = np.array(canvas)
    r, g, b = (img[..., i].astype(int) for i in range(3))
    # collar = bright hood red (the rim) or the light shirt; NOT skin, NOT the dark neck hole, NOT the pink hood lining (which reads as
    # neck to the eye: it is what made the walk necks look long, and what both earlier readers took for collar or skipped wrongly)
    collar = (img[..., 3] > 128) & ~C.skin(img) & (((r > 165) & (g < 95) & (b < 100)) | ((r > 200) & (g > 195) & (b > 150)))
    runs = []
    for x in range(cx - 4, cx + 5):
        ys = np.nonzero(collar[jaw + 1:min(img.shape[0], jaw + 70), x])[0]
        runs.append(int(ys.min()) + 1 if len(ys) else 70)
    ct = WK2.clothes_top(body)
    bs = C.skin(body) & (body[..., 3] > 128)
    sx = np.nonzero(bs[max(0, ct - 16):ct + 5].any(0))[0]
    stub_cx = (sx.min() + sx.max()) / 2.0 if len(sx) else float("nan")
    return float(np.median(runs)), float(cx - stub_cx)


def neck_len(c, anim, d, f):
    return neck_metrics(c, anim, d, f)[0]


def neck_len_old(c, anim, d, f):
    """OLD (misread, kept for the comparison): median over the 25 columns round the neck of (first clothes row of the body at / below
    jaw - 40) - jaw row. Wrong on the walk bodies: the hood rim beside / behind the neck counts as 'collar', and apply_walk then moved
    the head by that reading, so it always reported 0 px off while the visible neck was long."""
    body, _, (ax, ay) = frame(c, anim, d, f)
    dx, dy = int(round(ax - HL.ANCHOR[0])), int(round(ay - HL.ANCHOR[1]))
    head = scaled_head(c, "heads", 0, d)
    a = head[..., 3] > 128
    jaw0 = int(np.nonzero(a.sum(1) > 40)[0].max())
    xs = np.nonzero(a[jaw0])[0]
    cx = int(round((xs.min() + xs.max()) / 2.0)) + dx
    jaw = jaw0 + dy
    cl = (body[..., 3] > 128) & ~C.skin(body)
    tops = []
    for x in range(cx - 12, cx + 13):
        ys = np.nonzero(cl[jaw - 40:, x])[0]
        if len(ys):
            tops.append(jaw - 40 + ys.min())
    return float(np.median(tops) - jaw) if tops else float("nan")


def walk_proof(out_png, res=None):
    """8 dirs x 8 frames, each pair = (ChatGPT whole frame | layered as the game draws it) + idle layered first, half size; prints the neck
    length per frame vs idle (px)."""
    res = res or os.path.join(REPO, "Assets/Resources")
    c = build()
    entries = weapons()
    W = C.CELL_W
    Y0, Y1 = 60, C.CELL_H
    ch = Y1 - Y0
    sheet = Image.new("RGBA", (W * 17, ch * 8), (214, 196, 160, 255))
    dr = ImageDraw.Draw(sheet)
    report = {}
    for d in range(8):
        cell = compose(c, "idle", d, 0, entries, res).crop((0, Y0, W, Y1))
        sheet.alpha_composite(cell, (0, d * ch))
        dr.text((4, d * ch + 4), "d%d idle neck %.0f" % (d, neck_len(c, "idle", d, 0)), fill=(0, 0, 0, 255))
        necks = []
        for f in range(WK.FRAMES):
            if d in c.get("walkWhole", {}):
                wc = Image.fromarray(c["walkWhole"][d][f]).crop((0, Y0, W, Y1))
                sheet.alpha_composite(wc, ((1 + 2 * f) * W, d * ch))
            cell = compose(c, "walk", d, f, entries, res).crop((0, Y0, W, Y1))
            sheet.alpha_composite(cell, ((2 + 2 * f) * W, d * ch))
            n = neck_len(c, "walk", d, f)
            necks.append(n)
            dr.text(((1 + 2 * f) * W + 4, d * ch + 4), "whole f%d" % f, fill=(0, 0, 0, 255))
            dr.text(((2 + 2 * f) * W + 4, d * ch + 4), "layered f%d neck %.0f" % (f, n), fill=(0, 0, 0, 255))
        report[d] = (neck_len(c, "idle", d, 0), necks)
    sheet = sheet.resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS)
    sheet.save(out_png)
    print("wrote", out_png)
    for d, (i, ns) in report.items():
        print("neck d%d idle %.0f walk %s (max diff %.0f)" % (d, i, [round(n) for n in ns], max(abs(n - i) for n in ns)))
    # blade tip clearance above the sole (game rows, shoe squash included): the game sword (item 0) gripped at the walk grip
    gl = G.SWORD_GRIP[0][1] if hasattr(G, "SWORD_GRIP") else 207.7
    bad = 0
    for d in range(8):
        row = []
        for f in range(WK.FRAMES):
            g = [g for g in all_grips(c) if g["anim"] == "walk" and g["dir"] == d and g["f"] == f and g["part"] == "weapon"][0]
            tip = g["y"] - gl * math.cos(math.radians(g["angle"]))
            row.append(round(C.FEET - tip))
            bad += (C.FEET - tip) < WK2.SOLE_CLEAR
        print("tip clearance d%d %s (angle %s)" % (d, row, [g["angle"] for g in all_grips(c) if g["anim"] == "walk" and g["dir"] == d
                                                             and g["part"] == "weapon"]))
    print("frames with the tip closer than %d px to the sole: %d" % (WK2.SOLE_CLEAR, bad))
    return report


def install(root):
    res = os.path.join(root, "Assets/Resources")
    c = build()
    si, sa, hi, ha = sheets(c)
    base = os.path.join(res, SHEETS)
    os.makedirs(os.path.join(base, "hand"), exist_ok=True)
    os.makedirs(os.path.join(base, "collar"), exist_ok=True)
    Image.fromarray(si).save(os.path.join(base, "idle.png"))
    Image.fromarray(sa).save(os.path.join(base, "attack.png"))
    Image.fromarray(hi).save(os.path.join(base, "hand/idle.png"))
    Image.fromarray(ha).save(os.path.join(base, "hand/attack.png"))
    sw, hw = walk_sheets(c)
    Image.fromarray(sw).save(os.path.join(base, "walk.png"))
    Image.fromarray(hw).save(os.path.join(base, "hand/walk.png"))
    Image.fromarray(collar_sheet(c, "idle", 1)).save(os.path.join(base, "collar/idle.png"))
    Image.fromarray(collar_sheet(c, "attack", G.FRAMES)).save(os.path.join(base, "collar/attack.png"))
    Image.fromarray(collar_sheet(c, "walk", WK.FRAMES)).save(os.path.join(base, "collar/walk.png"))
    hair = []
    W, H = C.CELL_W, C.CELL_H
    for i, (name, _) in enumerate(HL.STYLES):
        strip = np.zeros((H, W * 8, 4), np.uint8)
        mstrip = np.zeros((H, W * 8, 4), np.uint8)
        for d in range(8):
            strip[:, d * W:(d + 1) * W] = scaled_head(c, "heads", i, d)
            mstrip[:, d * W:(d + 1) * W] = scaled_head(c, "masks", i, d)
        Image.fromarray(strip).save(os.path.join(base, "head-v6-%d.png" % i))
        Image.fromarray(mstrip).save(os.path.join(base, "head-v6-%d-mask.png" % i))
        hair.append({"style": i, "name": name, "sheet": SHEETS + "head-v6-%d" % i, "mask": SHEETS + "head-v6-%d-mask" % i,
                     "cellW": W, "cellH": H, "ax": HL.ANCHOR[0], "ay": HL.ANCHOR[1], "refW": 1})
    head = []
    for d in range(8):
        x, y = anchor(c, "idle", d, 0)
        head.append({"anim": "idle", "dir": d, "f": 0, "x": round(x, 1), "y": round(y, 1), "w": 1, "angle": 0})
        for f in range(G.FRAMES):
            x, y = anchor(c, "attack", d, G.POSE_OF_FRAME[f])
            head.append({"anim": "attack", "dir": d, "f": f, "x": round(x, 1), "y": round(y, 1), "w": 1, "angle": 0})
        for f in range(WK.FRAMES):
            x, y = anchor(c, "walk", d, f)
            head.append({"anim": "walk", "dir": d, "f": f, "x": round(x, 1), "y": round(y, 1), "w": 1, "angle": 0})
    body = {"note": "v6 Warrior layered test skin (Tools/build-warrior-v6-layered-skin.py): HEADLESS weaponless body, idle 1 + attack 8 frames, "
                    "8 painted Dir8 rows; head = class.json hair[] on head[] (neck-following anchors); sword + shield = grips.",
            "cellW": W, "cellH": H, "feetY": C.FEET, "bodyPx": 396.73, "sheets": SHEETS,
            "anims": [{"name": "idle", "frames": 1}, {"name": "walk", "frames": WK.FRAMES}, {"name": "attack", "frames": G.FRAMES}], "head": head}
    with open(os.path.join(res, SKIN, "body.json"), "w", encoding="utf-8") as fh:
        json.dump(body, fh, indent=1)
    cls = {"note": "v6 Warrior layered test skin (Tools/build-warrior-v6-layered-skin.py, installed in a build copy only): H = hairstyle, "
                   "Shift+H = hair colour (grey head + mask, HeroRecolor), sword / shield swappable (X / Z, Shift+X / Shift+Z).",
           "body": SKIN + "body", "fixedOutfit": True, "hair": hair, "headgear": [], "face": [], "hairRamp": HAIR_RAMP,
           "weapons": weapons(), "grips": all_grips(c)}
    with open(os.path.join(res, SKIN, "class.json"), "w", encoding="utf-8") as fh:
        json.dump(cls, fh, indent=1)
    print("installed under", res)


def install_walk(root, backup_class=None):
    """WALK ONLY (V6.4, 03/12): walk.png, hand/walk.png, collar/walk.png, the walk head[] neck points (shared male-v62 heads, as
    build-male-v62-skins.py install) and the walk grips of class.json (sword / shield on the tracked fists). Idle / attack, weapons and
    heads stay as installed. backup_class = also replace the walk grips there (the pre-hold copy Tools/unity-branch-hold-pose.py starts
    from); run unity-branch-hold-pose.py warrior afterwards."""
    import importlib.util as ilu
    res = os.path.join(root, "Assets/Resources")
    c = build()
    sp = ilu.spec_from_file_location("male_v62_w", os.path.join(os.path.dirname(os.path.abspath(__file__)), "build-male-v62-skins.py"))
    M2 = ilu.module_from_spec(sp)
    sp.loader.exec_module(M2)
    me = sys.modules[__name__]
    base = os.path.join(res, SHEETS)
    sw, hw = walk_sheets(c)
    Image.fromarray(sw).save(os.path.join(base, "walk.png"))
    Image.fromarray(hw).save(os.path.join(base, "hand/walk.png"))
    with open(os.path.join(res, SKIN, "class.json"), encoding="utf-8") as fh:
        cj = json.load(fh)
    W, H = C.CELL_W, C.CELL_H
    stubs = {d: [] for d in range(8)}
    for hd in cj["hair"]:  # neck stubs of every installed hairstyle (M2.stubs_of on the installed heads)
        h = np.array(Image.open(os.path.join(res, hd["sheet"] + ".png")).convert("RGBA"))
        for d in range(8):
            hc = h[:, d * W:(d + 1) * W]
            st = (hc[..., 3] > 100) & C.skin(hc)
            st[:M2.CHIN] = False
            stubs[d].append(st)
    col = np.zeros((H * 8, W * WK.FRAMES, 4), np.uint8)
    necks = {}
    for d in range(8):
        for f in range(WK.FRAMES):
            body, _, _ = frame(c, "walk", d, f)
            necks[(d, f)] = M2.warrior_necks(me, c, "walk", d, f)
            col[d * H:(d + 1) * H, f * W:(f + 1) * W] = M2.collar_cell(body, stubs[d], necks[(d, f)])
    Image.fromarray(col).save(os.path.join(base, "collar/walk.png"))
    with open(os.path.join(res, SKIN, "body.json"), encoding="utf-8") as fh:
        bj = json.load(fh)
    for h in bj["head"]:
        if h["anim"] == "walk":
            nx, ny = necks[(h["dir"], h["f"])]
            h["x"], h["y"] = round(nx, 1), round(ny, 1)
    with open(os.path.join(res, SKIN, "body.json"), "w", encoding="utf-8") as fh:
        json.dump(bj, fh, indent=1)
    walk = [g for g in all_grips(c) if g["anim"] == "walk"]
    for path in [os.path.join(res, SKIN, "class.json")] + ([backup_class] if backup_class else []):
        with open(path, encoding="utf-8") as fh:
            cc = json.load(fh)
        cc["grips"] = [g for g in cc["grips"] if g["anim"] != "walk"] + walk
        with open(path, "w", encoding="utf-8") as fh:
            json.dump(cc, fh, indent=1)
        print("walk grips ->", path)
    print("installed the walk under", res)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "installwalk":
        install_walk(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
        sys.exit(0)
    if cmd == "check":
        check(sys.argv[2])
    elif cmd == "hair":
        hair_sheet(sys.argv[2])
    elif cmd == "walk":
        walk_check(sys.argv[2])
    elif cmd == "walkproof":
        walk_proof(sys.argv[2])
    elif cmd == "install":
        install(sys.argv[2])
    else:
        print(__doc__)
