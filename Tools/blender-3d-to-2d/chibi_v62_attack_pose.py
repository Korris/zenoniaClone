"""Warrior one-hit heavy slash (8 frames) for the 3D pose template + per-frame joint read-out (04/12/2026).

Motion = the ChatGPT-designed Warrior heavy slash beat table (Assets/ArtLibrary/ro-fantasy-heroes/prompts/warrior-attack-8dir.md,
22/11: whole-body slash, NOT "standing still waving the sword") mapped on the frame roles of the current lock slash
(WarriorSlashFeel.FrameStartMs 0 / 30 / 70 / 95 / 120 impact / 175 / 245 / 320 of 400 ms):
  F1 (f0) anticipation: weight back, knees bend, shoulders + hips coil away, right fist pulled back by the right hip
  F2 (f1) wind-up: right fist rising past the right shoulder, front (left) foot lifts
  F3 (f2) wind-up peak (KEY): right fist highest above / behind the right shoulder, body coiled like a spring
  F4 (f3) swing: long step of the left foot toward the facing, shoulders + hips turn hard, arm whips down
  F5 (f4) IMPACT (the blow, 120 ms): deepest lunge, torso leans ~15 deg, right arm fully extended toward the target at chest-belly height
  F6 (f5) follow-through (KEY): right fist sweeps low across to the opposite hip, shoulders over-rotate, back heel lifts
  F7 (f6) recover: rising, back foot steps up, right fist back beside the hip
  F8 (f7) guard = the idle stance (loops into idle)
Sword (game layer, not modelled): RIGHT fist (anatomical, -X); shield: LEFT fist, held in front of the body as a guard.
Blade direction = the right forearm direction turned by a per-frame wrist angle about the forearm's local X axis.
Euler degrees on the joint Empties of chibi_v62_figure (character faces -Y): x+ = limb swings back / chest leans forward,
shoulder R y+ = arm out to the side (abduction), L y- = out; chest / hips z+ = turn toward the anatomical left (+X).
"""
import math

import bpy
from mathutils import Matrix, Vector

FRAMES = 8
SWORD_LEN = 2.05  # units (100 px each): grip -> tip of the trickster-baked sword art at scale 1 (207 px)

# per frame: hipsZ (height), hips (x, y, z), chest (x, y, z), shR (x, y, z), elR x, wrist, shL (x, y, z), elL x,
# hipL x, knL x, hipR x, knR x, hip spread (y deg: + = legs apart)
_K = [
    # F1 anticipation
    dict(hz=1.09, hips=(0, 0, -12), chest=(-6, 0, -22), shR=(28, 14, 0), elR=-48, wr=-40, shL=(-14, -6, 0), elL=-30,
         hipL=-8, knL=22, hipR=12, knR=24, spread=4),
    # F2 wind-up
    dict(hz=1.11, hips=(0, 0, -18), chest=(-8, 0, -30), shR=(-105, 30, 0), elR=-95, wr=0, shL=(-18, -8, 0), elL=-34,
         hipL=-30, knL=55, hipR=10, knR=18, spread=4),
    # F3 wind-up peak
    dict(hz=1.10, hips=(0, 0, -20), chest=(-10, 0, -34), shR=(-165, 22, 0), elR=-105, wr=-90, shL=(-20, -8, 0), elL=-34,
         hipL=-42, knL=38, hipR=14, knR=16, spread=5),
    # F4 swing (left foot lands)
    dict(hz=1.05, hips=(0, 0, 4), chest=(6, 0, 8), shR=(-128, 8, 0), elR=-35, wr=-20, shL=(-16, -6, 0), elL=-36,
         hipL=-40, knL=18, hipR=26, knR=10, spread=6),
    # F5 IMPACT
    dict(hz=0.99, hips=(0, 0, 14), chest=(16, 0, 24), shR=(-84, -18, 0), elR=-12, wr=-22, shL=(-14, -6, 0), elL=-40,
         hipL=-44, knL=38, hipR=32, knR=6, spread=7),
    # F6 follow-through
    dict(hz=1.00, hips=(0, 0, 18), chest=(18, 0, 38), shR=(-32, -34, 0), elR=-22, wr=-38, shL=(-12, -6, 0), elL=-40,
         hipL=-42, knL=36, hipR=34, knR=24, spread=7),
    # F7 recover
    dict(hz=1.10, hips=(0, 0, 6), chest=(6, 0, 12), shR=(8, -8, 0), elR=-32, wr=30, shL=(-8, -4, 0), elL=-26,
         hipL=-16, knL=14, hipR=12, knR=26, spread=4),
    # F8 guard = idle stance (sword angle taken from the idle grip by the installer)
    dict(hz=1.15, hips=(0, 0, 0), chest=(0, 0, 0), shR=(0, 0, 0), elR=-12, wr=60, shL=(0, 0, 0), elL=-12,
         hipL=0, knL=0, hipR=0, knR=0, spread=0),
]


def _rot(obj, xyz):
    obj.rotation_euler = tuple(math.radians(v) for v in xyz)


def pose_attack(j, f):
    """Key the mannequin joints for attack frame f (0..7) and snap the lowest shoe to the ground."""
    k = _K[f]
    j["hips"].location.z = k["hz"]
    _rot(j["hips"], k["hips"])
    _rot(j["chest"], k["chest"])
    _rot(j["head"], (-k["chest"][0] * 0.5, 0, -(k["chest"][2] + k["hips"][2]) * 0.8))  # head keeps looking at the target
    _rot(j["shR"], k["shR"])
    _rot(j["elR"], (k["elR"], 0, 0))
    _rot(j["shL"], k["shL"])
    _rot(j["elL"], (k["elL"], 0, 0))
    # legs counter the hip turn so the feet stay planted toward the facing
    hz = -k["hips"][2]
    _rot(j["hipL"], (k["hipL"], -k["spread"], hz))
    _rot(j["hipR"], (k["hipR"], k["spread"], hz))
    _rot(j["knL"], (k["knL"], 0, 0))
    _rot(j["knR"], (k["knR"], 0, 0))
    j["root"].location.z = 0.0
    bpy.context.view_layer.update()
    low = min((o.matrix_world @ v.co).z for o in bpy.data.objects
              if o.name.startswith(("toe", "boot")) and o.type == "MESH" for v in o.data.vertices)
    j["root"].location.z = -low
    bpy.context.view_layer.update()


def _px(scene, cam, co):
    from bpy_extras.object_utils import world_to_camera_view
    v = world_to_camera_view(scene, cam, co)
    W, H = scene.render.resolution_x, scene.render.resolution_y
    return [round(v.x * W, 2), round((1 - v.y) * H, 2), round(v.z, 4)]


def _centre(o):
    """World centre of a mesh's bounding box (Blender 5.3: the origin of an applied primitive is not its centre)."""
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return sum(pts, Vector()) / 8.0


def readout(j, f):
    """Cell px [x, y, depth] of the neck point, chest, both fists, sword tip / blade middle (depth = distance from the camera)."""
    s = bpy.context.scene
    cam = s.camera
    ob = bpy.data.objects
    fr, fl = _centre(ob["fistR"]), _centre(ob["fistL"])
    wr = math.radians(_K[f]["wr"])
    local = Matrix.Rotation(-wr, 3, "X") @ Vector((0, 0, -1))
    blade = (j["elR"].matrix_world.to_3x3().normalized() @ local).normalized()
    tip, mid = fr + blade * SWORD_LEN, fr + blade * (SWORD_LEN * 0.5)
    neck = j["head"].matrix_world.translation.copy()
    chest = _centre(ob["chest"])
    return {"neck": _px(s, cam, neck), "chest": _px(s, cam, chest), "fistR": _px(s, cam, fr), "fistL": _px(s, cam, fl),
            "tip": _px(s, cam, tip), "mid": _px(s, cam, mid)}
