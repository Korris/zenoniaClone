"""Grips of the v6 Warrior LAYERED test skin (01/12/2026; Tools/build-warrior-v6-layered-skin.py): fists of the weaponless body cells
(warrior_v6_layered_cells), sword angle / order per attack frame, shield view per dir.

Rules (docs/sprite-rules.md "Quy táº¯c tÆ° tháº¿ cáº§m"): sword ALWAYS on the anatomical RIGHT fist, shield on the LEFT fist, per Dir8 dir, never
mirrored; one sword / shield size everywhere (the art of the Warrior "trickster-baked" skin at scale 1, swappable by item: sword-t0..t9,
shield-0 / shield-1, each shield with its own picture per Dir8 view); the right fist is copied into the hand layer (drawn over the sword) so
the sword never covers the hand; the sword goes BEHIND the body where the blade is behind it (wind-up over the shoulder, far hand).
Angle = clockwise degrees from tip-up on the y-down cell (HeroLayeredView.PlaceWeapon).
Attack: 8 frames on the 5 drawn poses (POSE_OF_FRAME), the frame times of WarriorSlashFeel (400 ms, impact frame f4 at the blow 120 ms):
f0 crouch, f1 wind-up, f2 wind-up peak, f3 smear, f4 IMPACT, f5 overshoot, f6 recover, f7 guard.
FISTS: cell px of the right / left fist centre, read on the fitted cells (`fists` preview, 50 px grid), per dir: idle, then poses 0-4.
"""
POSE_OF_FRAME = [0, 1, 1, 2, 3, 3, 4, 4]
FRAMES = len(POSE_OF_FRAME)

# Read on 2x grids (01/12). Which fist is which follows the swing path (wind-up fist -> impact fist = right) and the approved idle (left =
# where the shield was). Back views 4 / 5 poses 2-3: the headless bodies were fixed by ChatGPT (headless/src/
# wv6hl-atk-upleft-up-2.png) so the RIGHT (screen-right) arm swings; the sword goes forward, away from the camera.
# Dir 7 poses 2-3: the right fist is the one at the right of the chest (blade swung down-left across the body), the low left fist keeps
# the shield on the left (the other reading made the shield jump across the body).
def _f(*rows):
    return [((a, b), (c, d)) for a, b, c, d in rows]


# 02/12 idle d6 (user: "the shield is not on the hand, it sits LEFT of the left fist"): facing left the NEAR arm (the star glove hanging
# over the torso, x 190) is the anatomical LEFT = shield hand; the forward fist (x 135) is the right = sword hand (read swapped before).
# The V6.2 walk d6 follows (its grips ride on these idle fists). NOT changed: attack d6 poses (sword still read on the near arm).
WALK_IDLE_FISTS = {}
FISTS = {
    0: {"idle": ((136, 354), (275, 354)), "atk": _f((105, 350, 275, 320), (107, 210, 267, 320), (232, 347, 272, 315), (220, 380, 270, 312), (147, 347, 272, 320))},
    1: {"idle": ((142, 352), (277, 342)), "atk": _f((105, 352, 260, 330), (120, 235, 260, 327), (235, 370, 255, 327), (240, 380, 252, 330), (145, 357, 260, 330))},
    2: {"idle": ((192, 355), (265, 342)), "atk": _f((145, 355, 267, 322), (145, 235, 265, 320), (265, 355, 260, 315), (275, 370, 250, 315), (175, 355, 265, 320))},
    3: {"idle": ((265, 350), (135, 342)), "atk": _f((260, 340, 130, 320), (247, 217, 135, 318), (285, 320, 142, 317), (295, 355, 125, 310), (270, 340, 130, 315))},
    4: {"idle": ((275, 347), (135, 347)), "atk": _f((270, 342, 130, 312), (282, 217, 137, 312), (282, 268, 135, 230), (275, 290, 120, 235), (275, 345, 130, 315))},  # poses 2-3: headless fix, right arm swings
    5: {"idle": ((250, 335), (135, 350)), "atk": _f((280, 347, 140, 322), (285, 222, 145, 317), (295, 320, 135, 275), (300, 340, 130, 270), (285, 342, 145, 320))},  # poses 2-3: headless fix, right arm swings
    6: {"idle": ((135, 350), (190, 352)), "atk": _f((145, 350, 202, 350), (247, 257, 160, 330), (125, 340, 200, 342), (105, 347, 210, 340), (145, 342, 215, 347))},  # 02/12: poses 0 / 4 swapped like idle (sword = far forward fist, shield = near star glove); poses 1-3 already so
    7: {"idle": ((265, 350), (137, 350)), "atk": _f((245, 342, 130, 352), (270, 257, 152, 330), (260, 340, 142, 370), (265, 332, 125, 365), (255, 342, 135, 352))},
}

# sword angle (idle, then attack f0..f7) and behind flag per dir. Wind-up: blade over the shoulder, behind the head; swing: down toward the
# facing; back views: the blade in front of him (away from camera) is behind the body; far hand (dirs 5-7) mostly behind.
_T, _F = True, False
SWORD = {
    0: {"idle": -145, "atk": [-150, -20, -50, 150, 175, -170, -120, -145]},  # strike tip down toward the viewer (01/12: at 100-160 the blade went under the shield)
    1: {"idle": -145, "atk": [-150, -15, -45, 110, 140, 165, -120, -145]},
    2: {"idle": 75, "atk": [-150, -30, -60, 80, 120, 150, 60, 80]},  # 02/12 user: idle tip forward + slightly up (was 140 = toward the back); f7 guard ends near it
    3: {"idle": 150, "atk": [150, -10, -40, 30, 60, 90, 130, 150]},
    4: {"idle": 150, "atk": [160, 10, -20, 40, 30, 20, 140, 150]},
    5: {"idle": 150, "atk": [160, 10, -20, -20, -30, -40, 150, 150]},
    6: {"idle": -78, "atk": [-120, 20, 50, -80, -120, -150, -100, -80]},  # 02/12 user: idle tip forward (left) + slightly up (was 140 = behind); f6 / f7 recover to it
    7: {"idle": 150, "atk": [155, 15, 40, -120, -140, -160, 150, 150]},
}
SWORD_BEHIND = {
    0: {"idle": _F, "atk": [_F, _T, _T, _F, _F, _F, _F, _F]},
    1: {"idle": _F, "atk": [_F, _T, _T, _F, _F, _F, _F, _F]},
    2: {"idle": _F, "atk": [_F, _T, _T, _F, _F, _F, _F, _F]},
    3: {"idle": _F, "atk": [_F, _T, _T, _T, _T, _T, _F, _F]},
    4: {"idle": _F, "atk": [_F, _T, _T, _T, _T, _T, _F, _F]},
    5: {"idle": _T, "atk": [_T] * 8},
    6: {"idle": _T, "atk": [_T] * 8},
    7: {"idle": _T, "atk": [_T, _T, _T, _F, _F, _F, _T, _T]},
}

# shield: art view per dir (trickster-baked shield-<n>-d<dir> = view dir + 1), drawn behind the body where the left hand is the far one
SHIELD_BEHIND = {0: False, 1: True, 2: True, 3: True, 4: True, 5: False, 6: False, 7: False}
SWORD_ITEMS = 10
SHIELD_ITEMS = 2
WEAPON_DIR = "Sprites/classes/warrior/weapons/trickster-baked/"
# sword art grip (px in the 76 x 246 art) and shield grips per view, as the trickster-baked class.json
SWORD_GRIP = {0: (37.6, 207.7), 1: (44.8, 201.9)}


def grips():
    """class.json grips[] for idle (1 frame) and attack (8 frames), 8 dirs, sword + shield."""
    out = []
    for d in range(8):
        r, l = FISTS[d]["idle"]
        out.append(_g("weapon", "idle", d, 0, r, SWORD[d]["idle"], SWORD_BEHIND[d]["idle"]))
        out.append(_g("offhand", "idle", d, 0, l, 0, SHIELD_BEHIND[d], view=d + 1))
        for f in range(FRAMES):
            r, l = FISTS[d]["atk"][POSE_OF_FRAME[f]]
            out.append(_g("weapon", "attack", d, f, r, SWORD[d]["atk"][f], SWORD_BEHIND[d]["atk"][f]))
            out.append(_g("offhand", "attack", d, f, l, 0, SHIELD_BEHIND[d], view=d + 1))
    return out


def _g(part, anim, d, f, xy, angle, behind, view=0):
    return {"part": part, "anim": anim, "dir": d, "f": f, "x": round(float(xy[0]), 1), "y": round(float(xy[1]), 1), "angle": angle,
            "behind": bool(behind), "flip": False, "view": view}
