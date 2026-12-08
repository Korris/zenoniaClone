"""Build a low-poly chibi figure in Blender following the V6.2 proportion standard.

Units: B (chin -> sole) = 2.4 Blender units (1 unit = 100 px of the 240 px game B).
Feet on z = 0, character faces -Y (towards the camera = "down" direction).
Every limb hangs off a joint Empty so the walk cycle only keys empty rotations;
eyes and hair are parented to the head joint (the "head bone" of the ChatGPT plan).
Run inside Blender only (imports bpy).
"""
import math

import bpy

from chibi_v62_materials import toon, outline_material

CHIN = 2.4
LEG_X = 0.30  # hip / knee joints: chunky shoes + idle stance width
# Body fitted on the approved in-game idle in one pass (04/12, user: "fix the WHOLE mannequin to the character's body,
# not just legs or arms"); tune with fit-mannequin-on-approved-idle.py (per-band widths idle vs mannequin, d0-d4).
FIT = {
    "chest": (0.44, 0.40, 0.34), "hood": (0.36, 0.26, 0.20), "hood_y": 0.30, "depth": 0.86,
    "belt_r": 0.46, "skirt_r": 0.47,
    "sh_x": 0.44, "sh_z": 2.06, "el_x": 0.56, "el_z": 1.78, "fist_x": 0.63, "fist_z": 1.46,
    "pad": (0.18, 0.19, 0.15), "arm_r": 0.15, "fore_r": 0.14, "fist": (0.19, 0.19, 0.20),
    "thigh_r": 0.29,
}
OUTLINE = 0.022  # shell thickness, ~2.4 px at game scale (rule: 2-3 px outline)

PALETTE = {
    "skin": (0.95, 0.78, 0.65), "tunic": (0.62, 0.23, 0.18), "belt": (0.36, 0.22, 0.14),
    "pants": (0.38, 0.30, 0.24), "boot": (0.45, 0.28, 0.16), "glove": (0.42, 0.27, 0.17), "sock": (0.92, 0.90, 0.86),
    "eye": (0.72, 0.72, 0.72), "hair": (0.72, 0.72, 0.72),
}


def _empty(name, loc, parent=None):
    e = bpy.data.objects.new(name, None)
    e.location = loc
    bpy.context.collection.objects.link(e)
    if parent:
        e.parent = parent
        e.location = (loc[0] - parent.matrix_world.translation.x,
                      loc[1] - parent.matrix_world.translation.y,
                      loc[2] - parent.matrix_world.translation.z)
    bpy.context.view_layer.update()
    return e


def _finish(obj, mat_key, joint, group, outline=True):
    """Assign toon material, inverted-hull outline, parent to joint keeping world pose."""
    obj.data.materials.append(toon(mat_key, PALETTE[mat_key]))
    if outline:
        obj.data.materials.append(outline_material())
        mod = obj.modifiers.new("outline", "SOLIDIFY")
        mod.thickness = OUTLINE
        mod.offset = 1.0
        mod.use_flip_normals = True
        mod.material_offset = 1
    for poly in obj.data.polygons:
        poly.use_smooth = True
    bpy.context.view_layer.update()
    mw = obj.matrix_world.copy()
    obj.parent = joint
    obj.matrix_world = mw
    obj["layer"] = group
    return obj


def _sphere(name, loc, scale, mat, joint, group="body", seg=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, location=loc)
    o = bpy.context.active_object
    o.name, o.scale = name, scale
    bpy.ops.object.transform_apply(scale=True)
    return _finish(o, mat, joint, group)


def _cyl(name, loc, r, depth, mat, joint, group="body", r2=None, rot=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=r, radius2=r if r2 is None else r2,
                                    depth=depth, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name, o.scale = name, scale
    bpy.ops.object.transform_apply(scale=True)
    return _finish(o, mat, joint, group)


def build_figure():
    """Return dict of joints (for animation) after building body, eyes and two hair styles."""
    from chibi_v62_hair import build_hair_styles

    root = _empty("root", (0, 0, 0))
    hips = _empty("hips", (0, 0, 1.15), root)
    chest = _empty("chest", (0, 0, 1.68), hips)
    head = _empty("head", (0, 0, CHIN - 0.05), chest)
    j = {"root": root, "hips": hips, "chest": chest, "head": head}
    F = FIT
    for side, sx in (("L", 1), ("R", -1)):  # L = anatomical left = screen right in "down"
        j["sh" + side] = _empty("shoulder" + side, (F["sh_x"] * sx, 0, F["sh_z"]), chest)
        j["el" + side] = _empty("elbow" + side, (F["el_x"] * sx, 0, F["el_z"]), j["sh" + side])
        j["hip" + side] = _empty("hip" + side, (LEG_X * sx, 0, 1.15), hips)
        j["kn" + side] = _empty("knee" + side, (LEG_X * sx, 0, 0.67), j["hip" + side])

    # Head: skull ellipsoid chin 2.36 -> top 3.76 (skull-to-chin 55 % B), width 1.44 (60 % B)
    _sphere("skull", (0, 0, 3.06), (0.72, 0.64, 0.70), "skin", head)
    for side, sx in (("L", 1), ("R", -1)):
        _sphere("ear" + side, (0.70 * sx, 0.02, 2.92), (0.07, 0.10, 0.13), "skin", head, seg=12)
        _sphere("eye" + side, (0.25 * sx, -0.525, 2.69), (0.105, 0.04, 0.125), "eye", head,
                group="eyes", seg=16)
    _cyl("neck", (0, 0, 2.36), 0.13, 0.22, "skin", chest)

    # Torso fitted on the approved idle (fit-mannequin-on-approved-idle.py): deep chest (side view ~1 B),
    # hood mass behind the neck, belt, flared jacket skirt, wide hips for the baggy shorts
    _sphere("chest", (0, 0.02, 1.94), F["chest"], "tunic", chest)
    _sphere("hood", (0, F["hood_y"], 2.22), F["hood"], "tunic", chest, seg=16)
    _cyl("belt", (0, 0, 1.66), F["belt_r"], 0.10, "belt", hips, scale=(1, F["depth"], 1))
    _cyl("skirt", (0, 0, 1.42), F["skirt_r"], 0.42, "tunic", hips, r2=F["skirt_r"] + 0.04, scale=(1, F["depth"], 1))
    _sphere("pelvis", (0, 0, 1.20), (F["skirt_r"], F["skirt_r"] * F["depth"], 0.17), "pants", hips)

    for side, sx in (("L", 1), ("R", -1)):
        sh, el = j["sh" + side], j["el" + side]
        # arms hang slightly out from the body, fists at hip height like the idle (not mid-thigh)
        sx0, sz0, ex, ez, wx, wz = F["sh_x"], F["sh_z"], F["el_x"], F["el_z"], F["fist_x"], F["fist_z"]
        _sphere("shoulderpad" + side, (sx0 * sx, 0, sz0), F["pad"], "tunic", sh, seg=16)
        up_tilt = -sx * math.atan2(ex - sx0, sz0 - ez)
        _cyl("upperarm" + side, ((sx0 + ex) / 2 * sx, 0, (sz0 + ez) / 2), F["arm_r"], math.hypot(ex - sx0, sz0 - ez) + 0.06,
             "tunic", sh, r2=F["arm_r"] - 0.01, rot=(0, up_tilt, 0))
        lo_tilt = -sx * math.atan2(wx - ex, ez - wz)
        _cyl("forearm" + side, ((ex + wx) / 2 * sx, 0, (ez + wz) / 2), F["fore_r"], math.hypot(wx - ex, ez - wz) + 0.04,
             "skin", el, r2=F["fore_r"] - 0.01, rot=(0, lo_tilt, 0))
        _sphere("fist" + side, (wx * sx, 0, wz), F["fist"], "glove", el, seg=16)
        hip, kn = j["hip" + side], j["kn" + side]
        # baggy Warrior shorts to the knee, sock, chunky shoe (one shoe 24 % B = 0.58 u wide, 25 % B tall)
        _cyl("thigh" + side, (LEG_X * sx, 0, 0.90), F["thigh_r"], 0.56, "pants", hip, r2=F["thigh_r"] - 0.03)
        _cyl("sock" + side, (LEG_X * sx, 0, 0.58), 0.15, 0.20, "sock", kn, r2=0.14)
        _cyl("boot" + side, (LEG_X * sx, 0, 0.27), 0.25, 0.50, "boot", kn, r2=0.21)
        _sphere("toe" + side, (LEG_X * sx, -0.13, 0.12), (0.29, 0.36, 0.16), "boot", kn, seg=16)

    build_hair_styles(head, _finish)
    return j
