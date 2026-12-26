"""Cut ChatGPT's Warrior puppet layers (Hybrid 2D Puppet, plan docs/reference/character-camp/camp-smooth-motion-plan-chatgpt.txt section 5)
into game parts + rig.json for CampPuppetRig.

Input (raw, kept): Assets/ArtLibrary/character-camp/puppet-warrior/
  CCP_WAR_Master-v<N>.png            the locked master pose, 768 x 768 on #00FF00
  zip-v<N>/Key/<file>.png            ChatGPT's CCP_WAR_P1-P3.zip unpacked: one 768 x 768 layer per part, SAME frame as the master, part at its master position, on #00FF00
                                     (eyes / mouth: one layer per state)
Output:
  Assets/Resources/Sprites/character-camp/puppet-warrior/<part>.png   keyed + trimmed (state strips side by side)
  Assets/Resources/Sprites/character-camp/puppet-warrior/rig.json     part boxes, pivots, tips, parents (master px, top-left origin)
  plans/reports/character-camp/puppet-warrior-check.png               master | reassembled parts | difference x4 | parts on dark
Joints / tips come from ChatGPT's part table (docs/reference/character-camp/puppet-warrior-parts-chatgpt.txt), copied into PARTS below.

Usage: python Tools/build-camp-puppet-warrior.py
"""
import importlib.util
import json
import re
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
RAW = ROOT / "Assets/ArtLibrary/character-camp/puppet-warrior"
OUT = ROOT / "Assets/Resources/Sprites/character-camp/puppet-warrior"
CHECK = ROOT / "plans/reports/character-camp"
PAD = 4

# the key removal of the camp cutter (green lean -> alpha, despill near the key only), shared so every camp asset is keyed the same way
_spec = importlib.util.spec_from_file_location("camp_art", ROOT / "Tools/build-character-camp-art.py")
camp_art = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(camp_art)

# Drawing order back -> front. name (C# looks parts up by it), layer files (several = state strip), parent bone, pivot (x, y),
# tip (x, y) or None, bend grid (cols, rows). Master px, origin top-left.
# ChatGPT bones: Root (384, 691.2) and Hips (399, 419) never move -> no parent here; Chest = the Torso part.
W = "CCP_WAR_"
PARTS = [  # P4c (zip-v2): + far cape flap and the left arm resting on the far knee (ChatGPT, user: "sao nó có 1 tay vậy")
    ("Base", [W + "01_Base.png"], None, (384, 691.2), None, (1, 1)),
    ("Tail", [W + "17_Tail.png"], None, (267, 365), (238, 317), (6, 8)),
    ("Legs", [W + "02_Legs.png"], None, (399, 419), None, (1, 1)),
    ("Torso", [W + "03_Torso.png"], None, (405, 403), None, (1, 1)),
    ("CapeBack", [W + "04B_CapeBack.png"], None, (468, 363), None, (1, 1)),     # far flap behind the knee glove: stays still (pinned to the thigh)
    ("ArmBack", [W + "12_ArmBack.png"], "Torso", (438, 316), None, (1, 1)),     # left arm: shoulder -> elbow -> glove on the far knee (IK, fingers locked)
    ("ForearmBack", [W + "18_ForearmBack.png"], "ArmBack", (449, 361), None, (1, 1)),
    ("HandBack", [W + "19_HandBack.png"], "ForearmBack", (485, 378), None, (1, 1)),
    ("UpperArm", [W + "13_UpperArm.png"], "Torso", (349, 337), None, (1, 1)),
    ("Forearm", [W + "14_Forearm.png"], "UpperArm", (402, 346), None, (1, 1)),
    ("Skewer", [W + "16_Skewer.png"], "Hand", (496, 300), None, (1, 1)),          # drawn behind the glove, turns with the hand (grip 496, 300)
    ("Hand", [W + "15_Hand.png"], "Forearm", (463, 326), None, (1, 1)),
    ("Cape", [W + "04_Cape.png"], None, (377, 304), (362, 527), (12, 8)),         # shoulders pulled with the chest, hem stays; pin = sword hilt
    ("Collar", [W + "05_Collar.png"], "Torso", (403, 301), None, (1, 1)),
    ("Head", [W + "06_Head.png"], "Torso", (399, 261), None, (1, 1)),
    ("EarL", [W + "08_EarL.png"], "Head", (320, 157), (304, 105), (4, 4)),
    ("EarR", [W + "09_EarR.png"], "Head", (443, 129), (459, 87), (4, 4)),
    ("Hair", [W + "07_Hair.png"], "Head", (392, 139), (414, 226), (5, 5)),
    ("Eyes", [W + f"10_Eyes_{i}.png" for i in range(4)], "Head", (414, 220), None, (1, 1)),
    ("Mouth", [W + f"11_Mouth_{i}.png" for i in range(3)], "Head", (424, 259), None, (1, 1)),
    ("Blush", [W + "20_Blush.png"], "Head", (414, 242), None, (1, 1)),          # P4d: soft cheeks, alpha driven by WarriorExpression (0 at rest)
]
REST_HIDDEN = {"Blush"}  # shown at alpha 0 at rest: not part of the master check
PINS = {"Cape": (146, 380, 265, 480)}  # ChatGPT: keep the cape still around the sword (x 146-265, y 380-480)


def newest(pattern):
    best, best_v = None, -1
    for p in RAW.glob(pattern):
        m = re.search(r"-v(\d+)(\.png)?$", p.name)
        if m and int(m.group(1)) > best_v:
            best, best_v = p, int(m.group(1))
    return best


def keyed(path):
    rgb = np.asarray(Image.open(path).convert("RGB"))
    assert rgb.shape[:2] == (768, 768), f"{path.name}: {rgb.shape[1]}x{rgb.shape[0]}, the layers must share the master's 768 x 768 frame"
    return camp_art.key(rgb, camp_art.GREEN)


def box_of(layers):
    a = np.max(np.stack([l[..., 3] for l in layers]), axis=0)
    x0, y0, x1, y1 = (int(v) for v in camp_art.bbox(a, thr=4))
    return max(0, x0 - PAD), max(0, y0 - PAD), min(768, x1 + PAD), min(768, y1 + PAD)


def over(dst, src):
    """Straight-alpha 'over' of two float RGBA arrays (0..1)."""
    sa = src[..., 3:4]
    out_a = sa + dst[..., 3:4] * (1 - sa)
    out_c = (src[..., :3] * sa + dst[..., :3] * dst[..., 3:4] * (1 - sa)) / np.maximum(out_a, 1e-6)
    return np.concatenate([out_c, out_a], -1)


def main():
    master_path = newest("CCP_WAR_Master-v*.png")
    layers_dir = newest("zip-v*") / "Key"
    print("master", master_path.name, "layers", layers_dir.name)
    master = camp_art.key(np.asarray(Image.open(master_path).convert("RGB")), camp_art.GREEN)
    OUT.mkdir(parents=True, exist_ok=True)
    gx, gy = camp_art.ground_point(master[..., 3])
    top = camp_art.bbox(master[..., 3])[1]
    rig = {"groundX": round(float(gx), 1), "groundY": round(float(gy), 1), "figure": round(float(gy - top), 1), "parts": []}
    comp = np.zeros((768, 768, 4), np.float32)
    for name, files, parent, pivot, tip, grid in PARTS:
        layers = [keyed(layers_dir / f) for f in files]
        x0, y0, x1, y1 = box_of(layers)
        strip = np.concatenate([l[y0:y1, x0:x1] for l in layers], axis=1)
        Image.fromarray(strip, "RGBA").save(OUT / f"{name.lower()}.png")
        if name not in REST_HIDDEN:
            comp = over(comp, layers[0].astype(np.float32) / 255.0)
        part = {"name": name, "file": name.lower(), "parent": parent or "", "x": x0, "y": y0, "w": x1 - x0, "h": y1 - y0,
                "pivotX": pivot[0], "pivotY": pivot[1], "frames": len(files), "cols": grid[0], "rows": grid[1]}
        if tip:  # ChatGPT's tip gives the direction; the length reaches the furthest painted pixel along it
            d = np.array(tip, float) - np.array(pivot, float)
            d /= np.linalg.norm(d)
            ys, xs = np.nonzero(layers[0][..., 3] > 24)
            reach = float(((xs - pivot[0]) * d[0] + (ys - pivot[1]) * d[1]).max())
            part["tipX"], part["tipY"] = round(pivot[0] + d[0] * reach, 1), round(pivot[1] + d[1] * reach, 1)
        if name in PINS:
            part["pinX0"], part["pinY0"], part["pinX1"], part["pinY1"] = PINS[name]
        rig["parts"].append(part)
        print(f"  {name:9s} box ({x0},{y0})-({x1},{y1}) pivot {pivot} frames {len(files)}")
    (OUT / "rig.json").write_text(json.dumps(rig, indent=1), encoding="utf-8")
    report(master, comp)


def report(master, comp):
    """Master vs the parts put back together at rest (state 0): the difference must be ~0 except soft key edges."""
    CHECK.mkdir(parents=True, exist_ok=True)
    m = master.astype(np.float32) / 255.0
    bg = np.ones((768, 768, 4), np.float32) * np.array([0.92, 0.88, 0.78, 1.0], np.float32)
    a, b = over(bg, m)[..., :3], over(bg, comp)[..., :3]
    diff = np.abs(a - b).max(-1)
    holes = (m[..., 3] > 0.9) & (comp[..., 3] < 0.5)
    extra = (m[..., 3] < 0.1) & (comp[..., 3] > 0.5)
    print(f"reassembly: mean diff {diff.mean() * 255:.2f}, px diff > 40: {(diff > 40 / 255).sum()}, holes {holes.sum()}, outside master {extra.sum()}")
    d = np.clip(diff * 4, 0, 1)
    dimg = np.dstack([d, d * 0.3, d * 0.3])
    dimg[holes] = [0, 0.6, 1]
    dark = over(np.ones((768, 768, 4), np.float32) * np.array([0.15, 0.12, 0.17, 1], np.float32), comp)[..., :3]
    row = np.concatenate([a, b, dimg, dark], 1)
    Image.fromarray((row * 255).astype(np.uint8)).save(CHECK / "puppet-warrior-check.png")


if __name__ == "__main__":
    main()
