"""Idle + walk weapon hold of the CURRENT V6.2 `trickster-baked` skins = branch `unity` (commit 1bc7ffb0, 19/11/2026), 03/12/2026.

User: "giu hình nhân vật hiện tại nhưng cách walk + cách cầm vũ khí và idle + cách cầm vũ khí thì giống branch unity". Branch `unity` drew
every class with the layered step-D bodies (Data/hero-layered/<class>/class.json): one idle pose + 4 walk frames, the weapon on the fist
with a fixed angle per facing. This tool copies that hold onto the installed V6.2 grips (the art stays):

  warrior   sword hangs down-outward (+-120 deg), tip forward-down in side views (was 145-150 / horizontal 'carry 3' in the walk);
            shield on the left fist, front / behind per facing as on `unity`
  wizard,   staff UPRIGHT beside the body in the right hand (+-7 deg, right 49 deg leaning forward in front of the body, left -19), behind
  cleric    the body except facing right; the fist slides along the shaft so the butt sits BUTT_GAP px above the feet (unity: hand at
            74 % of the staff, butt by the ankles). Replaces the 03/12 diagonal carry (Tools/female-staff-carry-pose.py).
  mechanic  hand cannon hangs muzzle down-outward like the `unity` pistols (+-153 deg), front / behind per facing
  assassin  both daggers point down-outward (+-143 deg, was 155), front art (band under the fist) when drawn over the body
  archer    no class on `unity`: unchanged

Angles / layers are read from git (`git show 1bc7ffb0:<class.json>`), walk frame f of n uses unity frame f * 4 // n. Grip points stay on
the fists already in the grips (staff classes: the fist is found again per frame, as female-staff-carry-pose does).

usage: HOLD_RES=D:/temp/zu-copy/Assets/Resources python Tools/unity-branch-hold-pose.py <class|all> [--dry]
       first run copies each class.json to D:/temp/zu-unity-style-backup/<class>/class.json (revert = copy it back)
"""
import importlib.util
import json
import os
import shutil
import subprocess
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
REPO = os.path.dirname(HERE)
RES = os.environ.get("HOLD_RES", os.path.join(REPO, "Assets/Resources"))
BACKUP = os.environ.get("HOLD_BACKUP", "D:/temp/zu-unity-style-backup")
UNITY_COMMIT = "1bc7ffb0"
BUTT_GAP = 28        # staff butt this many cell px above feetY (unity: butt 14 px over the feet of a 200 px body)
FRONT_STAFF_VIEW = 30
BAND = 13            # half band of the shaft cleared under the fist in the front staff art (as female-staff-carry-pose)
CLASSES = ["warrior", "wizard", "cleric", "mechanic", "assassin"]


# Walk arm swing (review 03/12: "góc vũ khí phải thay đổi theo chuyển động cánh tay"): the weapon turns with the forearm around the fist,
# one cosine per walk cycle (frame 0 = first contact), the off hand in opposite phase. Amplitude (deg) like the unity per-frame grips:
# side views +-18 (unity sword 100-126, daggers 124-157), diagonals +-12, front / back +-6. Right-facing dirs: forward swing = angle
# down (sword / dagger tip rises toward horizontal); left-facing mirrored. Staff: forward swing tilts the head FORWARD (review), back
# swing tilts it back (and behind the body in the front-drawn facing).
SWING_AMP = {0: 6, 1: 12, 2: 18, 3: 12, 4: 6, 5: 12, 6: 18, 7: 12}
WARRIOR_ARM, WARRIOR_ARM_MAX = 320.0, 8.0  # Warrior V6.4 walk: shoulder -> fist px in the cell, max sword turn with the arm (deg)
MECH_IDLE_DROP = (6, 18)  # Mechanic: cannon grip moved out / down (cell px) so it hangs by the thigh (review: "hạ ... về cạnh hông hoặc đùi")


def swing(part, d, f, n, staff=False):
    """Signed angle change of a walk frame (0 for idle)."""
    if n <= 1:
        return 0.0
    ph = np.cos(2 * np.pi * f / n) * (1 if part != "offhand" else -1)
    side = -1 if d in (1, 2, 3) else 1 if d in (5, 6, 7) else 1
    if staff:
        side = -side
    return float(SWING_AMP[d] * ph * side)


# --walk-track (V6.3 Unity-style Walk, 03/12): walk fists found per frame in the installed walk sheet (skin blob near the previous frame's
# fist and the idle fist) instead of the pre-carry walk grips of the old art. WALK_FIST_X = manual fist (x, y) per (dir, frame) where the
# blob search picks the wrong hand (read on the fist-marker proof).
WALK_TRACK = "--walk-track" in sys.argv
# V6.5 Wizard right: the near (staff) fist read by eye on the blob proof (the skin search took the back hand / knees)
WALK_FIST_X = {"wizard": {(2, 0): (254, 346), (2, 1): (223, 358), (2, 2): (224, 369), (2, 3): (246, 345), (2, 4): (260, 341), (2, 5): (226, 355), (2, 6): (230, 352), (2, 7): (234, 350)}}
# V6.4 Cleric walk (03/12): the right (staff) fist per (dir, frame) read from the skin blobs of the installed sheet (the walk arms hang
# ~60 px lower than the idle staff fist, so the tracker rejects them)
WALK_FIST_X["cleric"] = {(0, 0): (168, 345), (0, 1): (161, 355), (0, 2): (173, 346), (0, 3): (140, 359), (0, 4): (149, 365), (0, 5): (155, 365), (0, 6): (166, 350), (0, 7): (166, 344), (1, 0): (129, 359), (1, 1): (163, 373), (1, 2): (181, 366), (1, 3): (126, 360), (1, 4): (133, 367), (1, 5): (161, 372), (1, 6): (137, 355), (1, 7): (139, 353), (2, 0): (110, 340), (2, 1): (159, 362), (2, 2): (113, 356), (2, 3): (113, 356), (2, 4): (112, 357), (2, 5): (128, 360), (2, 6): (115, 356), (2, 7): (140, 358), (3, 0): (303, 357), (3, 1): (304, 359), (3, 2): (306, 348), (3, 3): (305, 340), (3, 4): (304, 356), (3, 5): (303, 355), (3, 6): (304, 359), (3, 7): (304, 345), (4, 0): (304, 362), (4, 1): (299, 363), (4, 2): (309, 358), (4, 3): (309, 357), (4, 4): (301, 361), (4, 5): (300, 363), (4, 6): (304, 359), (4, 7): (304, 360)}
WALK_SEED_SIDE = {"wizard": {4: "R"}}       # back view: the right hand is on the screen right
WALK_EXTREME = {"wizard": {3: "R"}}         # up-right: pale fist at the arm tip on the screen right (skin test misses it)
WALK_FIXED_DIRS = {"wizard": {1, 5, 6}, "cleric": {5}}        # up-left / left: the right (far) hand is hidden behind the body
# V6.3 review (ChatGPT 03/12): the staff turned too much with the arm (right F3-F6 tilted, F7-F8 head hidden behind the body; left head
# too low). The grip still follows the fist, but the staff angle swings only this share of SWING_AMP and the right-facing staff stays
# in front of the body for the whole cycle.
STAFF_SWING_SCALE = {"wizard": 0.35, "cleric": 0.3}  # per class (1.0 = full arm swing)
# per class: walk fists fitted with one sine per cycle (jerk fix 03/12: blob centroids jumped 10-30 px between frames, the staff with them)
WALK_FIST_SMOOTH = {"wizard", "cleric"}
# V6.4 male walk (Mechanic, 03/12): walk grips are written by Tools/male-v64-walk-grips.py (weapon on the tracked fist, no synthetic
# swing); this tool keeps the CURRENT walk grips of these classes instead of the backup's old-art walk grips.
KEEP_CURRENT_WALK = {"mechanic"}
# V6.4 Assassin walk (03/12, unity female walk redraw, arms swing in the art): with --walk-track each dagger grip follows its own painted
# fist per walk frame (skin blob tracked from the idle fist, one sine per cycle) and keeps the idle angle: no synthetic SWING_AMP turn
# (Warrior / Wizard: a cosine swing on a still fist read as the weapon bobbing).
WALK_TRACK_DAGGER = {"assassin"}
WALK_FRONT_AS_IDLE = {"wizard"}
# per class: dirs whose walk staff angle = the unity per-frame walk angles (4 keys at F1/F3/F5/F7, mean in between). ChatGPT V6.5 review:
# right / left staff angle "khá cố định", unity "thay đổi theo tay" (right 27.6 / 51.7 / 34 / 49.1, left -34 / -19.6 / -28 / -18.9)
WALK_UNITY_ANGLES = {"wizard": {2, 6}}
WALK_UNITY_LAYER = {"wizard": {2, 6}}  # per class: dirs whose walk staff front / behind follows the unity walk frame


def unity_walk_angle(ug, d, f, n):
    keys = [float(ug[("weapon", "walk", d, k)]["angle"]) for k in range(4)]
    k = f * 4.0 / n
    a, b = int(k) % 4, (int(k) + 1) % 4
    t = k - int(k)
    return keys[a] * (1 - t) + keys[b] * t  # per class: front-facing walk staff held like idle (row + angle), swing on top


def side_fist(cell, side, y_hint):
    """Hand-height skin blob (40-1600 px, 230-390 rows) furthest to the given screen side."""
    from scipy import ndimage
    import female_baked_figures as F
    lab, n = ndimage.label(F.skin(cell))
    best = None
    for i in range(1, n + 1):
        m = lab == i
        if not 40 <= int(m.sum()) <= 1600:
            continue
        cy, cx = ndimage.center_of_mass(m)
        if not 270 <= cy <= 390:
            continue
        key = cx if side == "R" else -cx
        if best is None or key > best[0]:
            best = (key, float(cx), float(cy))
    return (best[1], best[2]) if best else None


# per class: hand-height band (cell rows) for the walk fist search. V6.4 Wizard: the fists hang at the hip (rows ~300-380) while the idle
# fist of some facings is raised (down-right) or lower; bare knees (rows ~400+) were picked as "fist" facing right (03/12)
WALK_BAND = {"wizard": (295, 385)}
# per class {dir: (x, y)}: fixed walk fist (+ body bob) where the skin blobs are ambiguous (V6.4 Wizard down-right: idle fist raised,
# walk fist at the hip, several skin blobs flicker)
WALK_FIXED_POINT = {"wizard": {1: (148.0, 345.0), 6: (262.0, 346.0)}}  # 6: V6.5 far (right) hand, behind the bag


def walk_fist_band(cell, prev, idle, band):
    from scipy import ndimage
    import female_baked_figures as F
    lab, n = ndimage.label(F.skin(cell))
    best = None
    for i in range(1, n + 1):
        m = lab == i
        if not 40 <= int(m.sum()) <= 1600:
            continue
        cy, cx = ndimage.center_of_mass(m)
        if not band[0] <= cy <= band[1] or abs(cx - idle[0]) > 70:
            continue
        sc = abs(cx - prev[0]) + 0.3 * abs(cy - prev[1])
        if best is None or sc < best[0]:
            best = (sc, float(cx), float(cy))
    return (best[1], best[2]) if best else None


def walk_fist(cell, prev, idle, manual=None, band=None):
    """Centroid of the bare-skin blob (40-1600 px) at hand height nearest the previous fist (and not far from the idle fist)."""
    if manual:
        return manual
    if band:
        return walk_fist_band(cell, prev, idle, band)
    from scipy import ndimage
    import female_baked_figures as F
    lab, n = ndimage.label(F.skin(cell))
    best = None
    for i in range(1, n + 1):
        m = lab == i
        if not 40 <= int(m.sum()) <= 1600:
            continue
        cy, cx = ndimage.center_of_mass(m)
        dp, di = np.hypot(cx - prev[0], cy - prev[1]), np.hypot(cx - idle[0], cy - idle[1])
        if abs(cy - idle[1]) > 60 or dp > 60 or di > 75:
            continue
        sc = dp + 0.5 * di
        if best is None or sc < best[0]:
            best = (sc, float(cx), float(cy))
    return (best[1], best[2]) if best else None


def carry_module():
    spec = importlib.util.spec_from_file_location("staff_carry", os.path.join(HERE, "female-staff-carry-pose.py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def unity_grips(cls):
    """{(part, anim, dir, f): grip} of branch unity for this class (idle + walk)."""
    txt = subprocess.run(["git", "-C", REPO, "show", "%s:Assets/Resources/Data/hero-layered/%s/class.json" % (UNITY_COMMIT, cls)],
                         capture_output=True, check=True).stdout.decode("utf-8")
    return {(g["part"], g["anim"], g["dir"], g["f"]): g for g in json.loads(txt)["grips"] if g["anim"] in ("idle", "walk")}


def unity_for(ug, part, anim, d, f, n):
    """The unity grip matching a current frame: walk frame f of n -> unity frame f * 4 // n (unity walk = 4 frames)."""
    return ug.get((part, anim, d, 0 if anim == "idle" else f * 4 // max(1, n)))


def paths(cls):
    data = os.path.join(RES, "Data/classes/%s/test-skins/trickster-baked/" % cls)
    return data, data + "class.json"


def backup(cls, cj):
    dst = os.path.join(BACKUP, cls, "class.json")
    if not os.path.exists(dst):
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copyfile(cj, dst)


def frames_of(body):
    return {a["name"]: a["frames"] for a in body["anims"]}


def simple_hold(cls, c, body, ug):
    """Warrior / Mechanic / Assassin: keep each grip point (already on the fist), take angle + layer from unity."""
    n_of = frames_of(body)
    views = {(w["part"], w.get("view", 0)) for w in c["weapons"]}
    out = []
    for g in c["grips"]:
        if g["anim"] not in ("idle", "walk"):
            out.append(g)
            continue
        u = unity_for(ug, g["part"], g["anim"], g["dir"], g["f"], n_of.get(g["anim"], 1))
        if u is None:
            out.append(g)
            continue
        g = dict(g, behind=bool(u["behind"]))
        if cls == "warrior" and g["part"] == "offhand":
            pass  # shield: per-facing art (views 1-8), angle 0 on both branches: only the layer changes
        elif cls == "mechanic":
            # left dirs: unity flips the art; the cannon has a mirrored art (view 1, its grip mirrored too) instead of flipX
            iu = unity_for(ug, g["part"], "idle", g["dir"], 0, 1)
            dx, dy = MECH_IDLE_DROP
            sx = -1 if g["x"] < body["cellW"] / 2 else 1
            g.update(angle=float(iu["angle"]) + swing(g["part"], g["dir"], g["f"], n_of.get(g["anim"], 1)), view=1 if u["flip"] else 0,
                     flip=False, x=round(g["x"] + sx * dx, 1), y=round(g["y"] + dy, 1))
        elif cls == "assassin":
            # front = the art with the band under the fist cleared (view 1) so the painted fist closes over the hilt
            iu = unity_for(ug, g["part"], "idle", g["dir"], 0, 1)
            g.update(angle=float(iu["angle"]) + swing(g["part"], g["dir"], g["f"], n_of.get(g["anim"], 1)), view=0 if u["behind"] else 1, flip=False)
            if (g["part"], g["view"]) not in views:
                g["view"] = 0
        else:  # warrior sword
            iu = unity_for(ug, g["part"], "idle", g["dir"], 0, 1)
            # V6.4 walk (03/12, user: "khi đi cây kiếm lắc lên lắc xuống kì vậy"): the walk art swings the arm now, so the sword follows the
            # painted fist (grip = tracked fist) and turns only as the arm does (rigid wrist): the arm angle from a shoulder WARRIOR_ARM px
            # above the cycle's mean fist; the synthetic cosine swing (SWING_AMP) on a still fist read as bobbing.
            rot = 0.0
            if g["anim"] == "walk":
                mx = float(np.mean([x["x"] for x in c["grips"] if x["part"] == "weapon" and x["anim"] == "walk" and x["dir"] == g["dir"]]))
                rot = -float(np.degrees(np.arctan2(g["x"] - mx, WARRIOR_ARM)))  # vs the cycle's mean fist (the hanging arm)
                rot = float(np.clip(rot, -WARRIOR_ARM_MAX, WARRIOR_ARM_MAX))
            g.update(angle=round(float(iu["angle"]) + rot, 1), flip=bool(u["flip"]))
            if g["anim"] == "walk":  # review 03/12: the per-frame unity layer made the sword pop in / out (left F8): one layer per facing
                g["behind"] = bool(iu["behind"])
            g.pop("overShield", None)  # the walk 'carry 3' sword lay over the shield; hanging down-out it no longer crosses it
        out.append(g)
    c["grips"] = out



def dagger_walk_track(cls, c, body):
    """--walk-track for the two-dagger class: walk grip = tracked fist + the idle grip's offset from its fist, idle angle, layer as idle."""
    cw, ch = body["cellW"], body["cellH"]
    n = frames_of(body)["walk"]
    sheets = {a: np.array(Image.open(os.path.join(RES, body["sheets"] + a + ".png")).convert("RGBA")) for a in ("idle", "walk")}
    idle = {(g["part"], g["dir"]): g for g in c["grips"] if g["anim"] == "idle"}
    fists = {}
    for (part, d), ig in sorted(idle.items()):
        g0 = (ig["x"], ig["y"])
        f0 = walk_fist(sheets["idle"][d * ch:(d + 1) * ch, 0:cw], g0, g0) or g0
        prev, seq = f0, []
        for f in range(n):
            cell = sheets["walk"][d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
            fist = walk_fist(cell, prev, f0, WALK_FIST_X.get(cls, {}).get((d, f, part))) or prev
            seq.append(fist)
            prev = fist
        t = 2 * np.pi * np.arange(n) / n
        A = np.stack([np.ones(n), np.cos(t), np.sin(t)], 1)
        P = np.array(seq, float)
        fit = A @ np.linalg.lstsq(A, P, rcond=None)[0]
        fists[(part, d)] = (f0, fit)
    if os.environ.get("HOLD_FIST_DUMP"):
        json.dump({"walk,%d,%d,%s" % (d, f, p): [float(v) for v in fit[f]] for (p, d), (f0, fit) in fists.items() for f in range(n)},
                  open(os.environ["HOLD_FIST_DUMP"], "w"))
    out = []
    for g in c["grips"]:
        k = (g["part"], g["dir"])
        if g["anim"] == "walk" and k in fists:
            f0, fit = fists[k]
            ig = idle[k]
            g = dict(g, x=round(float(fit[g["f"], 0] + ig["x"] - f0[0]), 1), y=round(float(fit[g["f"], 1] + ig["y"] - f0[1]), 1),
                     angle=ig["angle"], behind=ig["behind"], view=ig.get("view", 0), flip=False)
        out.append(g)
    c["grips"] = out

def staff_hold(cls, c, body, ug, data):
    """Wizard / Cleric: staff upright at the holding fist (found per frame from the V6.2 grips in class.json.pre-carry)."""
    K = carry_module()
    orig = data + "class.json.pre-carry"
    src = json.load(open(orig if os.path.exists(orig) else data + "class.json", encoding="utf-8"))
    n_of = frames_of(body)
    cw, ch, feet = body["cellW"], body["cellH"], body["feetY"]
    sheets = {a: np.array(Image.open(os.path.join(RES, body["sheets"] + a + ".png")).convert("RGBA")) for a in n_of}
    base = next(w for w in c["weapons"] if w["part"] == "weapon" and w.get("view", 0) == 0)
    art = np.array(Image.open(os.path.join(RES, base["sheet"] + ".png")).convert("RGBA"))
    below = art.shape[0] - base["gy"]  # art px from the grip row to the butt
    idle_grip = {g["dir"]: (g["x"], g["y"]) for g in src["grips"] if g["part"] == "weapon" and g["anim"] == "idle"}
    # idle: the installed (03/12 carry) grips lie on the shaft through the fist of the repainted idle arms (d0 / d2 hang down now, the
    # pre-carry axis misses them); walk: as female-staff-carry-pose (pre-carry grip + the frame's hand move)
    cur_idle = [g for g in c["grips"] if g["part"] == "weapon" and g["anim"] == "idle"]
    fists, idle_fist = {}, {}
    walk_src = [g for g in src["grips"] if g["part"] == "weapon" and g["anim"] == "walk"]
    if WALK_TRACK:
        # V6.3 walk redrawn (arms hang like idle): find the holding fist in every walk frame of the CURRENT sheet, tracked from the idle
        # fist (the pre-carry walk grips belong to the old art)
        walk_src = []
    for g in cur_idle + walk_src:
        d, f = g["dir"], g["f"]
        cell = sheets[g["anim"]][d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
        if g["anim"] == "idle":
            fist = K.holding_fist(cell, g["x"], g["y"], g["angle"], max_dist=20)
        else:
            ig = idle_grip[d]
            ref = K.WALK_IDLE_FIST.get(cls, {}).get(d, idle_fist.get(d))
            exp = (ref[0] + g["x"] - ig[0], ref[1] + g["y"] - ig[1]) if ref else (g["x"], g["y"])
            fist = K.blob_near(cell, exp) or exp
        if fist is None:
            fist = idle_fist.get(d, (g["x"], g["y"]))
            print("  %s %s d%d f%d: no fist near the staff, using %s" % (cls, g["anim"], d, f, tuple(round(v) for v in fist)))
        if g["anim"] == "idle":
            idle_fist[d] = fist
        fists[(g["anim"], d, f)] = fist
    if WALK_TRACK:
        for d in range(8):
            ref = idle_fist[d]
            cell0 = sheets["walk"][d * ch:(d + 1) * ch, 0:cw]
            seed, extreme, fixed = WALK_SEED_SIDE.get(cls, {}), WALK_EXTREME.get(cls, {}), WALK_FIXED_DIRS.get(cls, set())
            if d in seed:
                # the idle grip of this facing is not on a visible fist (back views: staff behind, fist hidden): seed with the walk
                # frame's hand-height skin blob on the right hand's screen side
                ref = side_fist(cell0, seed[d], ref[1]) or ref
            prev = ref
            if WALK_BAND.get(cls) and d not in seed:
                prev = (ref[0], sum(WALK_BAND[cls]) / 2.0)  # walk fist hangs in the band, not at the (raised) idle fist height
            for f in range(n_of["walk"]):
                cell = sheets["walk"][d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
                if d in extreme:
                    # pale fist the skin test misses (Wizard up-right): the arm's tip = the outermost opaque px at hand height
                    a = cell[250:370, :, 3] > 128
                    cols = np.nonzero(a.any(0))[0]
                    edge = cols.max() if extreme[d] == "R" else cols.min()
                    ys, xs = np.nonzero(a & (np.abs(np.arange(cw)[None, :] - edge) <= 14))
                    fists[("walk", d, f)] = (float(xs.mean()), 250.0 + float(ys.mean()))
                    continue
                if d in fixed:
                    # right hand hidden behind the body (left facing): staff stays on the idle fist, moved by the body bob only
                    top0 = int(np.nonzero((sheets["idle"][d * ch:(d + 1) * ch, :cw, 3] > 128).any(1))[0][0])
                    top = int(np.nonzero((cell[..., 3] > 128).any(1))[0][0])
                    fp = WALK_FIXED_POINT.get(cls, {}).get(d, idle_fist[d])
                    fists[("walk", d, f)] = (fp[0], fp[1] + (top - top0))
                    continue
                fist = walk_fist(cell, prev, ref, WALK_FIST_X.get(cls, {}).get((d, f)), WALK_BAND.get(cls))
                if fist is None:
                    fist = prev
                    print("  %s walk d%d f%d: no fist found, using the previous %s" % (cls, d, f, tuple(round(v) for v in fist)))
                fists[("walk", d, f)] = fist
                prev = fist
            if cls in WALK_FIST_SMOOTH:
                n = n_of["walk"]
                t = 2 * np.pi * np.arange(n) / n
                A = np.stack([np.ones(n), np.cos(t), np.sin(t)], 1)
                P = np.array([fists[("walk", d, f)] for f in range(n)], float)
                fit = A @ np.linalg.lstsq(A, P, rcond=None)[0]
                for f in range(n):
                    fists[("walk", d, f)] = (float(fit[f, 0]), float(fit[f, 1]))

    if os.environ.get("HOLD_FIST_DUMP"):  # fists per (anim, dir, frame) for the fist-marker proof
        json.dump({"%s,%d,%d" % k: v for k, v in fists.items()}, open(os.environ["HOLD_FIST_DUMP"], "w"))

    def slide(fist_y, ang):
        """Art px from the grip row down the shaft to the fist so the butt lands BUTT_GAP above the feet."""
        cos = max(0.3, np.cos(np.deg2rad(ang)))
        return float(np.clip(below - (feet - BUTT_GAP - fist_y) / cos, 0, below - 60))

    # front dirs share one hold row (the band of the front art is cut there): the idle frame's slide
    front_slide = {}
    for (anim, d, f), fist in fists.items():
        u = unity_for(ug, "weapon", anim, d, f, n_of[anim])
        if anim == "idle" and u is not None and not u["behind"]:
            front_slide[d] = slide(fist[1], u["angle"])
    assert len(set(round(v) for v in front_slide.values())) <= 1, "one front art per class: %s" % front_slide
    fs = next(iter(front_slide.values()), 0.0)
    # walk frames of a front facing: the V6.2 walk holds the fist at the chest (idle: hip, repainted 03/12), so the staff at the idle hold
    # put its head over the face (build 1). The walk holds the shaft lower by the fist height difference -> the staff lies where the idle
    # one does (head forward of the face); angle = idle angle + half the unity walk sway (unity f0 27.6 .. f1 51.7 swings too far)
    walk_slide, walk_ang = {}, {}
    for d in front_slide:
        fi = fists[("idle", d, 0)]
        ui = unity_for(ug, "weapon", "idle", d, 0, 1)["angle"]
        ws = [fists[k][1] for k in fists if k[0] == "walk" and k[1] == d]
        uw = [unity_for(ug, "weapon", "walk", d, k, 4)["angle"] for k in range(4)]
        walk_slide[d] = fs + (fi[1] - float(np.mean(ws))) / np.cos(np.deg2rad(ui))
        walk_ang[d] = (ui, float(np.mean(uw)))
    wfs = next(iter(walk_slide.values()), fs)
    out = [g for g in c["grips"] if not (g["part"] == "weapon" and g["anim"] in ("idle", "walk"))]
    for (anim, d, f), fist in sorted(fists.items()):
        u = unity_for(ug, "weapon", anim, d, f, n_of[anim])
        front = d in front_slide  # unity walk d2 f0 is behind for one frame; keep the whole facing on one layer
        ang = float(u["angle"])
        view = FRONT_STAFF_VIEW if front else 0
        if anim == "walk":
            ang = float(unity_for(ug, "weapon", "idle", d, 0, 1)["angle"])
            sw = swing("weapon", d, f, n_of[anim], staff=True) * (STAFF_SWING_SCALE.get(cls, 1.0) if WALK_TRACK else 1.0)
            if front:
                # review: walk right "looks like casting" (head high in front) -> base 9 deg more upright, back swing behind the body
                ang, s = ang - 9 + sw, wfs
                if WALK_TRACK and cls in WALK_FRONT_AS_IDLE:
                    # V6.4 walk: the fist hangs at the hip like idle, so hold the shaft at the idle row + idle angle (the wfs slide was made
                    # for the V6.2 chest-high walk fist and dropped the staff head to the chest, butt dragging behind: "đi trái phải nhìn sai")
                    ang, s = float(unity_for(ug, "weapon", "idle", d, 0, 1)["angle"]) + sw, fs
                    if d in WALK_UNITY_ANGLES.get(cls, ()):
                        ang = unity_walk_angle(ug, d, f, n_of[anim])
                front = True if WALK_TRACK else sw > -0.3 * SWING_AMP[d]
                view = FRONT_STAFF_VIEW + 1 if front else 0
                if WALK_TRACK and cls in WALK_FRONT_AS_IDLE:
                    view = FRONT_STAFF_VIEW if front else 0  # shaft held at the idle row fs -> the art with the band cut at fs
            else:
                ang += sw
                if WALK_TRACK and d in WALK_UNITY_ANGLES.get(cls, ()):
                    ang = unity_walk_angle(ug, d, f, n_of[anim])
                s = slide(fist[1], ang)
            if WALK_TRACK and d in WALK_UNITY_LAYER.get(cls, ()):
                # layer per frame as branch unity (ChatGPT round 3: right -> one phase behind the body, left -> one phase swung out in
                # front of the face): unity walk frame f*4//n behind flag (right f0 behind, left f0 front)
                front = not bool(unity_for(ug, "weapon", "walk", d, f, n_of[anim])["behind"])
                view = (FRONT_STAFF_VIEW if s == fs else 0) if front else 0
        else:
            s = fs if front else slide(fist[1], ang)
        r = np.deg2rad(ang)  # the art grip row lies s px from the fist toward the staff head
        out.append({"part": "weapon", "anim": anim, "dir": d, "f": f, "x": round(float(fist[0] + s * np.sin(r)), 1),
                    "y": round(float(fist[1] - s * np.cos(r)), 1), "angle": round(ang, 1), "behind": not front, "flip": False,
                    "view": view})
    c["grips"] = out
    arts = []
    for v, name, sl in ((FRONT_STAFF_VIEW, "staff-unity-front", fs), (FRONT_STAFF_VIEW + 1, "staff-unity-front-walk", wfs)):
        rel = os.path.dirname(base["sheet"]) + "/" + name
        fr = art.copy()
        hold = base["gy"] + sl
        fr[max(0, int(hold - BAND)):int(hold + BAND)] = 0
        arts.append((rel, fr))
        c["weapons"] = [w for w in c["weapons"] if w.get("view", 0) != v] + [dict(base, sheet=rel, view=v)]
    print("  %s front hold: idle +%.0f, walk +%.0f art px below the grip row" % (cls, fs, wfs))
    return arts


def run(cls, dry):
    data, cj = paths(cls)
    if not dry:
        backup(cls, cj)
    c = json.load(open(os.path.join(BACKUP, cls, "class.json") if os.path.exists(os.path.join(BACKUP, cls, "class.json")) else cj,
                       encoding="utf-8"))
    body = json.load(open(data + "body.json", encoding="utf-8"))
    ug = unity_grips(cls)
    extra = None
    if cls in ("wizard", "cleric"):
        extra = staff_hold(cls, c, body, ug, data)
    else:
        simple_hold(cls, c, body, ug)
    if WALK_TRACK and cls in WALK_TRACK_DAGGER:
        dagger_walk_track(cls, c, body)
    if cls in KEEP_CURRENT_WALK:
        cur = json.load(open(cj, encoding="utf-8"))
        c["grips"] = [g for g in c["grips"] if g["anim"] != "walk"] + [g for g in cur["grips"] if g["anim"] == "walk"]
    for g in c["grips"]:
        if g["anim"] in ("idle", "walk") and g["f"] == 0:
            print("  %s %-7s %s d%d (%.0f, %.0f) %6.1f %s%s view %s" % (cls, g["part"], g["anim"], g["dir"], g["x"], g["y"], g["angle"],
                                                               "behind" if g["behind"] else "front ", " flip" if g.get("flip") else "",
                                                               g.get("view", 0)))
    if dry:
        return
    for rel, img in (extra or []):
        p = os.path.join(RES, rel + ".png")
        Image.fromarray(img).save(p)
        meta = os.path.join(RES, os.path.dirname(rel), "staff.png.meta")
        if not os.path.exists(p + ".meta") and os.path.exists(meta):
            import uuid
            txt = open(meta, encoding="utf-8").read()
            old = [l for l in txt.splitlines() if l.startswith("guid:")][0]
            open(p + ".meta", "w", encoding="utf-8").write(txt.replace(old, "guid: " + uuid.uuid4().hex))
    with open(cj, "w", encoding="utf-8") as fh:
        json.dump(c, fh, indent=1)
    print("wrote", cj)


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    for k in (CLASSES if which == "all" else which.split(",")):
        run(k, "--dry" in sys.argv)
