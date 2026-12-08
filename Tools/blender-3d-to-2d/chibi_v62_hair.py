"""Two grey hair styles parented to the head joint (style 0 spiky, style 1 long + heavy bangs).

Hair is grey (#B8B8B8 base) so the game can dye it with the HeroRecolor ramp.
Top of the main hair mass = chin + 60 % B = z 3.84 (V6.2 table).
"""
import math

import bmesh
import bpy
from mathutils import Vector


def _cap(name, cut_face_z):
    """Hair shell around the skull with the face opening removed (front, below cut_face_z)."""
    loc = (0, 0.03, 3.10)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, location=loc)
    o = bpy.context.active_object
    o.name, o.scale = name, (0.79, 0.72, 0.75)
    bpy.ops.object.transform_apply(scale=True)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    kill = []
    mw = o.matrix_world  # Blender 5.x: transform_apply may bake location too, so go via world
    for v in bm.verts:
        w = mw @ v.co
        z, y, x = w.z, w.y, w.x
        face = y < 0.05 and z < cut_face_z and abs(x) < 0.54
        if face or z < 2.78:
            kill.append(v)
    bmesh.ops.delete(bm, geom=kill, context="VERTS")
    bm.to_mesh(o.data)
    bm.free()
    return o


def _lock(name, loc, scale, rot):
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=1, radius2=0, depth=1, location=loc,
                                    rotation=rot)
    o = bpy.context.active_object
    o.name, o.scale = name, scale
    bpy.ops.object.transform_apply(scale=True)
    return o


def _blob(name, loc, scale):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, location=loc)
    o = bpy.context.active_object
    o.name, o.scale = name, scale
    bpy.ops.object.transform_apply(scale=True)
    return o


def build_hair_styles(head, finish):
    # Style 0: spiky - cap + spikes fanning up/back, short bangs above the brows
    parts = [_cap("hair0_cap", 3.22)]
    for i, (ang, tilt) in enumerate([(0, 20), (50, 35), (-50, 35), (110, 55), (-110, 55),
                                     (160, 60), (-160, 60), (180, 30)]):
        # ang 0 = towards the back (+Y), tilt = degrees away from straight up
        a, t = math.radians(ang), math.radians(tilt)
        d = Vector((math.sin(a) * math.sin(t), math.cos(a) * math.sin(t), math.cos(t)))
        loc = (0.62 * d.x, 0.03 + 0.62 * d.y, 3.10 + 0.62 * d.z)
        rot = Vector((0, 0, 1)).rotation_difference(d).to_euler()
        parts.append(_lock(f"hair0_spike{i}", loc, (0.22, 0.22, 0.55), rot))
    for i, x in enumerate((-0.38, -0.13, 0.13, 0.38)):
        parts.append(_lock(f"hair0_bang{i}", (x, -0.62, 3.22), (0.13, 0.07, 0.22),
                           (math.radians(185), 0, math.radians(8 * (1 if x < 0 else -1)))))
    for p in parts:
        finish(p, "hair", head, "hair0")

    # Style 1: long - cap + back curtain to shoulders, side locks, heavy bangs to the brows
    parts = [_cap("hair1_cap", 3.30),
             _blob("hair1_back", (0, 0.40, 2.62), (0.70, 0.30, 0.62))]
    for sx in (1, -1):
        parts.append(_lock(f"hair1_side{sx}", (0.66 * sx, -0.18, 2.72), (0.14, 0.12, 0.50),
                           (math.radians(180), 0, 0)))
    for i, x in enumerate((-0.40, -0.20, 0.0, 0.20, 0.40)):
        parts.append(_lock(f"hair1_bang{i}", (x, -0.60, 3.10), (0.15, 0.08, 0.30),
                           (math.radians(188), 0, math.radians(-6 * x / 0.2))))
    for p in parts:
        finish(p, "hair", head, "hair1")
