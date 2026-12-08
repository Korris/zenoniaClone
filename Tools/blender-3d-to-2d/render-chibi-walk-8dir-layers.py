"""3D-to-2D trial: render a V6.2 chibi walk cycle in 8 directions as separate sprite layers.

Usage (headless):
  blender -b --factory-startup -P Tools/blender-3d-to-2d/render-chibi-walk-8dir-layers.py -- OUT_DIR

Writes OUT_DIR/<layer>/d<dir>_f<frame>.png, cell 406 x 510, sole on row 497, B = 240 px.
Layers: body (no eyes / hair), eyes (body as holdout), hair0, hair1 (body + eyes as holdout),
full0 (everything with hair 0, reference for checking the layered composite).
Dir order = game Dir8: down, down-right, right, up-right, up, up-left, left, down-left.
"""
import math
import os
import sys

import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chibi_v62_figure import build_figure  # noqa: E402

CELL_W, CELL_H, FEET_ROW, B_PX = 406, 510, 497, 240
ELEV_DEG = float(os.environ.get("ELEV_DEG", "10"))  # camera elevation; approved art is near-frontal
FRAMES = 8
LAYERS = {  # layer -> (visible groups, holdout groups)
    "body": ({"body"}, set()),
    "eyes": ({"eyes"}, {"body"}),
    "hair0": ({"hair0"}, {"body", "eyes"}),
    "hair1": ({"hair1"}, {"body", "eyes"}),
    "full0": ({"body", "eyes", "hair0"}, set()),
}


def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = "BLENDER_EEVEE"
    s.render.resolution_x, s.render.resolution_y = CELL_W, CELL_H
    s.render.film_transparent = True
    s.render.filter_size = 0.6  # crisper edges
    s.view_settings.view_transform = "Standard"
    s.render.image_settings.file_format = "PNG"
    s.render.image_settings.color_mode = "RGBA"
    try:
        s.eevee.taa_render_samples = 16
    except AttributeError:
        pass
    # Orthographic camera looking from -Y, scaled so chin->sole projects to 240 px
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    px_per_unit = B_PX / (2.4 * math.cos(math.radians(ELEV_DEG)))
    cam_data.ortho_scale = CELL_H / px_per_unit
    cam_data.shift_y = (FEET_ROW - CELL_H / 2) / CELL_H
    cam = bpy.data.objects.new("cam", cam_data)
    e = math.radians(ELEV_DEG)
    cam.location = (0, -20 * math.cos(e), 20 * math.sin(e))
    cam.rotation_euler = (math.radians(90) - e, 0, 0)
    s.collection.objects.link(cam)
    s.camera = cam
    # Key light fixed to the screen top-left (sprite rule), character rotates under it
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.0
    sun.data.use_shadow = False  # cel ramp only; EEVEE soft shadows give checker acne
    sun.rotation_euler = (math.radians(50), math.radians(-35), math.radians(-25))
    s.collection.objects.link(sun)
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.0
    s.world = world


ARM_SWING = 50  # deg; 24 looked "like a zombie" to the user (04/12): approved V6.4 walks swing the fists far fore / aft
KNEE_LIFT = 65
ELBOW_FWD = 60  # extra elbow bend on the forward-swinging arm (fist comes up in front, like the approved walks)


def pose_walk(j, f, amp=1.0):
    """Pose for walk frame f (0..7) following the 8-frame leg table of sprite rule 12:
    F1 (f0) left leg = "A" forward heel strike, F3 right leg "B" lifts passing,
    F5 B forward, F7 A lifts passing. Arms counter-swing, knee bends on the swinging leg.
    amp 0 = the idle stance (used to fit the mannequin on the approved idle)."""
    t = 2 * math.pi * (f + 2) / FRAMES
    sw, cs = math.sin(t) * amp, math.cos(t) * amp
    j["hipL"].rotation_euler.x = math.radians(-28 * sw)  # negative = foot forward (-Y)
    j["hipR"].rotation_euler.x = math.radians(28 * sw)
    # knee lift on the swinging leg: 65 deg so the passing foot reads even in the front / back views (04/12)
    j["knL"].rotation_euler.x = math.radians(KNEE_LIFT * max(0.0, cs))  # L swings forward when cs > 0
    j["knR"].rotation_euler.x = math.radians(KNEE_LIFT * max(0.0, -cs))
    j["shL"].rotation_euler.x = math.radians(ARM_SWING * sw)  # L arm back when L leg forward (sw > 0)
    j["shR"].rotation_euler.x = math.radians(-ARM_SWING * sw)
    j["elL"].rotation_euler.x = math.radians(-12 * amp - ELBOW_FWD * max(0.0, -sw))
    j["elR"].rotation_euler.x = math.radians(-12 * amp - ELBOW_FWD * max(0.0, sw))
    j["chest"].rotation_euler.z = math.radians(5 * sw)
    j["hips"].rotation_euler.z = math.radians(-4 * sw)
    j["hips"].location.z = 1.15
    j["root"].location.z = 0.0
    bpy.context.view_layer.update()
    # Ground snap: lowest boot / toe vertex rests on z = 0 (stance foot planted)
    low = min((o.matrix_world @ v.co).z for o in bpy.data.objects
              if o.name.startswith(("toe", "boot")) and o.type == "MESH" for v in o.data.vertices)
    j["root"].location.z = -low
    bpy.context.view_layer.update()


MARKER_PARTS = ("thighL", "sockL", "bootL", "toeL")  # leg "A" painted blue in template mode (rule 12)


# Hand markers (ChatGPT tip 04/12): sword hand = anatomical RIGHT arm yellow, shield hand = LEFT arm cyan,
# so the prompt can say "yellow arm holds the sword, cyan arm the shield" and ChatGPT never swaps hands.
ARM_PARTS = ("shoulderpad", "upperarm", "forearm", "fist")


def paint_marker():
    from chibi_v62_materials import toon
    blue = toon("marker", (0.0, 0.25, 1.0))
    for name in MARKER_PARTS:
        bpy.data.objects[name].material_slots[0].material = blue
    for side, rgb in (("R", (1.0, 0.85, 0.0)), ("L", (0.0, 0.85, 0.85))):
        mat = toon("arm" + side, rgb)
        for part in ARM_PARTS:
            bpy.data.objects[part + side].material_slots[0].material = mat


def set_layer(objs, visible, holdout):
    for o in objs:
        g = o.get("layer")
        if g is None:
            continue
        o.hide_render = g not in visible and g not in holdout
        o.is_holdout = g in holdout


def main():
    """Args after --: OUT [quick] [idle] [template] [dirs=0,3]. template = bald body + eyes, leg A blue, arm markers."""
    args = sys.argv[sys.argv.index("--") + 1:]
    out = args[0]
    quick = "quick" in args  # frame 0 only
    idle = "idle" in args  # stance without swing, frame 0 only (fit check against the approved idle)
    template = "template" in args
    dirs = range(8)
    for a in args:
        if a.startswith("dirs="):
            dirs = [int(x) for x in a[5:].split(",")]
    attack = "anim=attack" in args  # Warrior heavy slash (chibi_v62_attack_pose) + joints.json read-out
    layers = {"tmpl": ({"body", "eyes"}, set())} if template else LAYERS
    setup_scene()
    j = build_figure()
    if template:
        paint_marker()
    objs = [o for o in bpy.data.objects if o.get("layer")]
    s = bpy.context.scene
    joints = {}
    if attack:
        from chibi_v62_attack_pose import pose_attack, readout
    for d in dirs:
        j["root"].rotation_euler.z = math.radians(45 * d)
        for f in range(1 if quick or idle else FRAMES):
            if attack:
                pose_attack(j, f)
                joints[f"d{d}_f{f}"] = readout(j, f)
            else:
                pose_walk(j, f, 0.0 if idle else 1.0)
            for name, (vis, hold) in layers.items():
                set_layer(objs, vis, hold)
                os.makedirs(os.path.join(out, name), exist_ok=True)
                s.render.filepath = os.path.join(out, name, f"d{d}_f{f}.png")
                bpy.ops.render.render(write_still=True)
    if attack:
        import json
        with open(os.path.join(out, "joints.json"), "w") as fh:
            json.dump(joints, fh, indent=1)
    print("DONE", out)


main()
