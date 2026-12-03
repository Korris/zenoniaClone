"""Staff CARRIED ACROSS THE BODY for the female V6.2 `trickster-baked` skins (Wizard, Cleric), 03/12/2026.

User (ref docs/reference/staff-carry-across-body-reference.png): idle + walk hold the staff diagonally, head down-forward by the feet,
butt up behind the shoulder, no longer upright. Post-install step: run AFTER `build-female-baked-skins.py write` and
`female_v62_motion.py install <cls> walk` (both rewrite the grips).

Per grip (idle + walk frames): the holding fist = the bare-skin blob of that body cell nearest the installed staff axis (the installed
grip point was slid along the shaft, so it is not the fist); new grip = that fist, angle = CARRY[d] (signed per facing) + the frame's
sway vs idle. FRONT dirs draw the staff over the body with a band of the shaft cleared under the fist (art `staff-carry-front`, view 20)
so the painted fist closes over it; the other dirs behind (right hand far, or the butt points away from the camera).

usage: FEMALE_RES=D:/temp/zu-copy/Assets/Resources python Tools/female-staff-carry-pose.py <wizard|cleric|all> [--dry]
       (keeps the first original as class.json.pre-carry next to class.json; re-running starts from that file)
"""
import json
import os
import shutil
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_figures as F  # noqa: E402

RES = os.environ.get("FEMALE_RES", os.path.join(F.ROOT, "Assets/Resources"))
# SIGNED angle clockwise from upright (art head up), per facing. The ref (user 03/12) faces DOWN-RIGHT: staff head down-right in front
# of the body. Other dirs = the same carry turned with the facing: head low and FORWARD (down: down by the legs, butt back behind the
# body; back views: head toward the facing side, behind the body).
# ChatGPT review 03/12 (chat "Review tư thế cầm gậy"): down 235, down-right 120, right 110, up-right 105, up 125, up-left 255,
# left 250, down-left 240 (deg clockwise, >180 written negative); down = front (shaft across the belly)
# review V2 -> V3: down 225 BACK (235 front: the butt crossed the face), up 115 (butt by the head), Wizard down-left 250 (butt gem by the ear)
CARRY = {0: -135, 1: 120, 2: 110, 3: 105, 4: 115, 5: -105, 6: -110, 7: -120}
CARRY_CLASS = {"wizard": {7: -110}}  # per-class overrides
# idle-only override: idle d0 arm repainted to hang down (user 03/12 "idle down tay phải bẻ xuống"); at 225 the staff head dragged by
# the feet -> ChatGPT review: 240 (head lifted, still behind). Walk d0 (fist still raised) keeps CARRY.
CARRY_IDLE = {0: 105}
# user 03/12 (3rd d0 reject): "cai idle down van loi ma sao mày ko cho cay gạy quay vào người ấy đừng quay ra ngoài" -> ChatGPT: 105,
# head down-right ACROSS the hips (inward), butt up-left, front. (was 240 / Cleric 230: head out to the lower left)
CARRY_IDLE_CLASS = {}
# the fist holds the shaft this many art px BELOW the installed grip row (V6.2 art: grip row ~216 sits right under the big staff head,
# which then covered the whole body when carried across it; ~row 320 = near the butt, head clear of the body by the feet as in the ref)
HOLD_SHIFT = {}  # per-dir override
# 0 = held MID-SHAFT at the art grip row (~216 of 394 px). User 03/12: "sao ko cam giua gay" (104 = by the butt looked like a long reach)
HOLD_SHIFT_DEFAULT = 0
FRONT = {1, 2}         # down-right (the ref), right: staff over the body (ChatGPT review V3)
# idle-only extra front dirs: idle d0 behind hid the shaft, the fist looked empty (user 03/12 "cai tay ko giống đang cầm vũ khí mà giống
# nắm lại nhưng vũ khi lại nằm theo kiểu khác") -> ChatGPT: front, hand repainted around the shaft line; walk d0 stays behind
FRONT_IDLE = {0}
BAND = 13              # half band (px) of the shaft cleared around the grip in the front art
FRONT_VIEW = 20
# idle-only hold shift (art px toward the butt) with its own front art (band cut at the shifted hold row). User 03/12 (idle d0):
# "cho cai tay nắm giữa gậy" -> fist at the middle of the PLAIN shaft (between the head ornament and the butt cap):
# wizard shaft ~185-335 -> row 260 (gy 216.7 + 43), cleric ~165-335 -> row 250 (gy 217.8 + 32)
HOLD_SHIFT_IDLE = {"wizard": {0: 43}, "cleric": {0: 32}}
FRONT_VIEW_MID = 21
# idle fist the WALK frames were drawn against (idle d2 arm repainted 03/12 to hang straight down: user "tay phải thẳng xuống và đang
# nắm"; walk d2 still has the raised fist, so its expected fist = this old idle fist + the frame's hand move, not the new idle fist)
# idle d0 arm repainted 03/12 too (user "idle down tay phải bẻ xuống"): walk d0 keeps its raised fist -> old idle d0 fist
WALK_IDLE_FIST = {"wizard": {0: (117.1, 318.7), 2: (160.8, 318.8)}, "cleric": {0: (122.8, 305.4), 2: (154.0, 301.0)}}


def holding_fist(cell, x, y, ang, max_dist=34):
    """Centroid of the skin blob nearest the staff axis through (x, y) at ang (deg clockwise from upright); None if none close."""
    sk = F.skin(cell)
    lab, n = ndimage.label(sk)
    r = np.deg2rad(ang)
    ax, ay = np.sin(r), -np.cos(r)  # axis direction (toward the art's head)
    best = None
    for i in range(1, n + 1):
        m = lab == i
        z = int(m.sum())
        if not 40 <= z <= 1600:
            continue
        cy, cx = ndimage.center_of_mass(m)
        along = (cx - x) * ax + (cy - y) * ay
        dist = abs((cx - x) * ay - (cy - y) * ax)
        if abs(along) > 200 or not 230 <= cy <= 370:  # hand height only: not a face / ear, not knees / legs
            continue
        if best is None or dist < best[0]:
            best = (dist, float(cx), float(cy))
    return (best[1], best[2]) if best and best[0] <= max_dist else None


def blob_near(cell, xy, r=25):
    """Centroid of the bare-skin blob (40-1600 px) nearest xy, if its centroid is within r px."""
    lab, n = ndimage.label(F.skin(cell))
    best = None
    for i in range(1, n + 1):
        m = lab == i
        if not 40 <= int(m.sum()) <= 1600:
            continue
        cy, cx = ndimage.center_of_mass(m)
        dist = np.hypot(cx - xy[0], cy - xy[1])
        if dist <= r and (best is None or dist < best[0]):
            best = (dist, float(cx), float(cy))
    return (best[1], best[2]) if best else None


def run(cls, dry=False):
    data = os.path.join(RES, "Data/classes/%s/test-skins/trickster-baked/" % cls)
    cj, orig = data + "class.json", data + "class.json.pre-carry"
    if not os.path.exists(orig):
        shutil.copyfile(cj, orig)
    c = json.load(open(orig, encoding="utf-8"))
    b = json.load(open(data + "body.json", encoding="utf-8"))
    cw, ch = b["cellW"], b["cellH"]
    sheets = {a["name"]: np.array(Image.open(os.path.join(RES, b["sheets"] + a["name"] + ".png")).convert("RGBA")) for a in b["anims"]}
    base = next(w for w in c["weapons"] if w["part"] == "weapon" and w["view"] == 0)
    art = np.array(Image.open(os.path.join(RES, base["sheet"] + ".png")).convert("RGBA"))
    fr = art.copy()
    hold = base["gy"] + HOLD_SHIFT_DEFAULT  # art row under the fist (front dirs use the default shift)
    fr[max(0, int(hold - BAND)):int(hold + BAND)] = 0
    front_rel = os.path.dirname(base["sheet"]) + "/staff-carry-front"
    mid_shift = set(HOLD_SHIFT_IDLE.get(cls, {}).values())
    assert len(mid_shift) <= 1, "one mid front art per class"
    mid_shift = mid_shift.pop() if mid_shift else None
    mid_rel = os.path.dirname(base["sheet"]) + "/staff-carry-front-mid"
    frm = None
    if mid_shift is not None:
        frm = art.copy()
        hm = base["gy"] + mid_shift
        frm[max(0, int(hm - BAND)):int(hm + BAND)] = 0
    idle_ang = {g["dir"]: g["angle"] for g in c["grips"] if g["part"] == "weapon" and g["anim"] == "idle"}
    idle_grip = {g["dir"]: (g["x"], g["y"]) for g in c["grips"] if g["part"] == "weapon" and g["anim"] == "idle"}
    idle_fist = {}
    out = []
    for g in sorted(c["grips"], key=lambda g: g["anim"] != "idle"):  # idle first: its fist is the fallback for walk frames
        if g["part"] != "weapon" or g["anim"] not in sheets:
            out.append(g)
            continue
        d, f = g["dir"], g["f"]
        cell = sheets[g["anim"]][d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
        if g["anim"] == "idle":
            fist = holding_fist(cell, g["x"], g["y"], g["angle"])
        else:
            # walk: the installed grip = idle grip + this frame's hand move (female_v62_motion), so the expected fist = idle fist + that
            # move; take the skin blob near it (the axis search picked the swinging other hand, e.g. left f7)
            ig = idle_grip[d]
            ref = WALK_IDLE_FIST.get(cls, {}).get(d, idle_fist.get(d))
            exp = (ref[0] + g["x"] - ig[0], ref[1] + g["y"] - ig[1]) if ref else (g["x"], g["y"])
            fist = blob_near(cell, exp) or exp
        if fist is None:
            fist = idle_fist.get(d, (g["x"], g["y"]))
            print("  %s %s d%d f%d: no fist near the staff, using %s" % (cls, g["anim"], d, f, tuple(round(v) for v in fist)))
        if g["anim"] == "idle":
            idle_fist[d] = fist
        sway = g["angle"] - idle_ang.get(d, g["angle"])
        ang = CARRY_CLASS.get(cls, {}).get(d, CARRY[d]) + sway
        if g["anim"] == "idle" and d in CARRY_IDLE:
            ang = CARRY_IDLE_CLASS.get(cls, {}).get(d, CARRY_IDLE[d]) + sway
        front = d in FRONT or (g["anim"] == "idle" and d in FRONT_IDLE)
        r = np.deg2rad(ang)  # the art's grip point (row gy) lies HOLD_SHIFT px from the fist toward the staff head
        sh = HOLD_SHIFT.get(d, HOLD_SHIFT_DEFAULT)
        view = FRONT_VIEW if front else 0
        if g["anim"] == "idle" and d in HOLD_SHIFT_IDLE.get(cls, {}):
            sh = HOLD_SHIFT_IDLE[cls][d]
            view = FRONT_VIEW_MID if front else 0
        assert not (view == FRONT_VIEW and sh != HOLD_SHIFT_DEFAULT), "front art band is cut at the default hold row"
        gx_, gy_ = fist[0] + sh * np.sin(r), fist[1] - sh * np.cos(r)
        out.append(dict(g, x=round(float(gx_), 1), y=round(float(gy_), 1), angle=float(ang), behind=not front, view=view))
    c["grips"] = out
    c["weapons"] = [w for w in c["weapons"] if w["view"] not in (FRONT_VIEW, FRONT_VIEW_MID)] + [
        dict(base, sheet=front_rel, view=FRONT_VIEW)] + ([dict(base, sheet=mid_rel, view=FRONT_VIEW_MID)] if frm is not None else [])
    for g in out:
        if g["part"] == "weapon" and g["f"] == 0:
            print("  %s %s d%d grip (%.0f, %.0f) angle %.0f %s" % (cls, g["anim"], g["dir"], g["x"], g["y"], g["angle"],
                                                              "behind" if g["behind"] else "front"))
    if dry:
        return
    Image.fromarray(fr).save(os.path.join(RES, front_rel + ".png"))
    if frm is not None:
        Image.fromarray(frm).save(os.path.join(RES, mid_rel + ".png"))
    with open(cj, "w", encoding="utf-8") as fh:
        json.dump(c, fh, indent=1)
    print("wrote", cj)


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    for k in (["wizard", "cleric"] if which == "all" else [which]):
        run(k, "--dry" in sys.argv)
