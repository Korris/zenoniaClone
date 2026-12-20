"""Astral Kin Warrior sword layer (14/12/2026, user: "draw a sword for the Warrior to hold"; ChatGPT 이은창 designed the sword AND the
holding pose, chat https://chatgpt.com/c/6b1ff256-51f0-83e8-bb24-6290d9727857, spec plans/261214-astral-kin-sword/raw/akw-sword-spec-v1.1.txt).

Spec V1.1 (ChatGPT, locked): right hand always; held low at the side, tip diagonally down; screen angle of grip -> tip (0 up, 90 right,
180 down, 270 left): idle down 235 FRONT, up 125 BEHIND, left 110 FRONT (idle override), right 250 FRONT; walk F1-F8 swing +-10 deg (table WALK);
length 50 % H = 192 cell px; grip point 40 % down the grip from the guard. Front: fingers drawn over the grip (hand overlay cut from the
body's own fist pixels); behind: the body covers the grip. No flip: left is its own direction.

Outputs: Resources/Sprites/astral-kin/weapons/warrior-sword.png (192 px long, tip up), hand overlays
Resources/Sprites/astral-kin/walk/hand/warrior-hand-<dir>.png (body grid 4 x 2) and .../warrior-hand-idle-<race>.png (idle sprite size),
"sword" block in Resources/Data/astral-kin/warrior-walk.json.
usage: python Tools/build-astral-kin-sword.py write | check OUT_DIR
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "Assets", "Resources")
SRC = os.path.join(ROOT, "plans", "261214-astral-kin-sword", "raw", "sword-front-cut.png")  # cut from ChatGPT's design sheet (sword 1)
DATA = os.path.join(RES, "Data", "astral-kin", "warrior-walk.json")
CW, CH, SOLE = 420, 470, 460
LENGTH = 192.0                      # spec: 50 % H (H 384)
GRIP_SRC_Y = 308.0                  # source rows: guard ends ~280, grip leather 280-350 -> 40 % from the guard
IDLE_ANGLE = {"down": 235, "up": 125, "right": 250}
IDLE_ANGLE["left"] = 360 - IDLE_ANGLE["right"]  # Mirror the idle tilt.
FRONT = {"down": True, "up": False, "left": False, "right": True}
WALK = {"down": [245, 242, 235, 228, 225, 228, 235, 242], "right": [245, 242, 235, 228, 225, 228, 235, 242],
        "up": [115, 118, 125, 132, 135, 132, 125, 118], "left": [160, 157, 153, 147, 143, 147, 153, 157]}  # left: Spec V1.3
# right-hand fist read by eye on 2x grid sheets (plans/261214-astral-kin-sword/check/fists-<dir>.png), snapped to the glove blob below
FIST = {"down": [(172, 330), (177, 330), (160, 327), (160, 332), (162, 330), (175, 330), (172, 327), (165, 330)],
        "up": [(300, 325), (300, 327), (305, 325), (317, 325), (305, 327), (302, 327), (307, 325), (310, 325)],
        "right": [(195, 342), (217, 342), (177, 340), (235, 330), (260, 315), (245, 322), (265, 307), (262, 315)],   # near (right) arm
        "left": [(127, 312), (145, 315), (142, 297), (142, 297), (147, 322), (157, 320), (142, 302), (147, 312)]}    # far (right) arm
LEFT_HIP = (22.0, 100.0)
IDLE_FIST_SHEET = {"lion": (258, 605), "rabbit": (683, 605), "fox": (1135, 603)}  # sheets/warrior.png, screen-left fist = right hand
RACE_FEET_X = {"lion": 334.5, "rabbit": 761.5, "fox": 1220.0}
RACE_TOP = {"lion": 226, "rabbit": 147, "fox": 199}  # figures() tops (sprite crop starts 2 rows above)
G = 400.0 / 552.0


def glove(c):
    r, g, b, a = [c[..., i].astype(int) for i in range(4)]
    return (a > 150) & (r > 55) & (r < 170) & (g > 28) & (g < 110) & (b > 18) & (b < 90) & (r - b > 25) & (r - g > 12)


def fist_mask(cell, p, radius=24):
    """The glove blob nearest p (+ its dark outline, 2 px): fingers drawn over the grip."""
    m = glove(cell)
    yy, xx = np.mgrid[:cell.shape[0], :cell.shape[1]]
    m &= (xx - p[0]) ** 2 + (yy - p[1]) ** 2 < radius ** 2
    lab, n = ndimage.label(m)
    if n == 0:
        return None, p
    best = min(range(1, n + 1), key=lambda i: np.hypot(*(np.array(ndimage.center_of_mass(m, lab, i))[::-1] - p)) - 0.02 * (lab == i).sum())
    blob = lab == best
    cy, cx = ndimage.center_of_mass(blob)
    lum = cell[..., :3].astype(int).mean(2)
    ring = ndimage.binary_dilation(blob, iterations=2) & ~blob & (lum < 115) & (cell[..., 3] > 100)
    return blob | ring, (float(cx), float(cy))


def body_cell(im, f):
    return im[(f // 4) * CH:(f // 4 + 1) * CH, (f % 4) * CW:(f % 4 + 1) * CW]


def write():
    os.makedirs(os.path.join(RES, "Sprites", "astral-kin", "weapons"), exist_ok=True)
    os.makedirs(os.path.join(RES, "Sprites", "astral-kin", "walk", "hand"), exist_ok=True)
    src = Image.open(SRC).convert("RGBA")
    s = LENGTH / src.height
    sw = src.resize((max(1, round(src.width * s)), round(LENGTH)), Image.LANCZOS)
    sw.save(os.path.join(RES, "Sprites", "astral-kin", "weapons", "warrior-sword.png"))
    data = json.load(open(DATA, encoding="utf-8"))
    sword = {"sprite": "Sprites/astral-kin/weapons/warrior-sword", "pivot": [sw.width / 2.0, GRIP_SRC_Y * s], "w": sw.width, "h": sw.height,
             "note": "pivot = grip point (px, top-left origin); sprite tip UP; place pivot on the hand, rotate by -angle (screen deg, 0 up, clockwise)",
             "dirs": [], "idle": []}
    for d in ("down", "up", "left", "right"):
        body = np.asarray(Image.open(os.path.join(RES, data["dirs"][d]["body"] + ".png")).convert("RGBA"))
        hand_sheet = np.zeros_like(body)
        hands = []
        for f in range(8):
            cell = body_cell(body, f)
            if d == "left":
                # Spec V1.2: the right (far) hand is held back at the hip, hidden by the body (left body redrawn with the arm back):
                # grip point = neck column + LEFT_HIP (cell px), follows the frame's bob through the neck row
                nx, ny = data["dirs"]["left"]["frames"][f]["neck"]
                m, c = None, (nx + LEFT_HIP[0], ny + LEFT_HIP[1])
            else:
                m, c = fist_mask(cell, np.array(FIST[d][f], float))
                if m is None:
                    c = FIST[d][f]
            hands.append([round(c[0], 1), round(c[1], 1)])
            if FRONT[d] and m is not None:
                hc = body_cell(hand_sheet, f)
                hc[m] = cell[m]
        hand_path = "Sprites/astral-kin/walk/hand/warrior-hand-" + d
        if FRONT[d]:
            Image.fromarray(hand_sheet).save(os.path.join(RES, hand_path + ".png"))
        sword["dirs"].append({"dir": d, "front": FRONT[d], "idleAngle": IDLE_ANGLE[d], "angles": WALK[d], "hands": [x for h in hands for x in h],
                              "handSheet": hand_path if FRONT[d] else ""})
        print(d, hands)
    sheet = np.asarray(Image.open(os.path.join(ROOT, "Assets", "ArtLibrary", "astral-kin", "sheets", "warrior.png")).convert("RGBA"))
    for race in ("lion", "rabbit", "fox"):
        idle = np.asarray(Image.open(os.path.join(RES, "Sprites", "astral-kin", "warrior-%s.png" % race)).convert("RGBA"))
        h, w = idle.shape[:2]
        sx, sy = IDLE_FIST_SHEET[race]
        # sheet -> sprite px: crop left = feet x - w / 2 / G, top = figures top - 2, scale G
        p = np.array([(sx - RACE_FEET_X[race]) * G + w / 2.0, (sy - (RACE_TOP[race] - 2)) * G])
        m, c = fist_mask(idle, p)
        over = np.zeros_like(idle)
        if m is not None:
            over[m] = idle[m]
        path = "Sprites/astral-kin/walk/hand/warrior-hand-idle-" + race
        Image.fromarray(over).save(os.path.join(RES, path + ".png"))
        # hand in cell px of a figure whose feet centre is at (feetX, soleRow): sprite bottom row = sole, centred
        sword["idle"].append({"race": race, "hand": [round(c[0] - w / 2.0 + CW / 2.0, 1), round(SOLE - (h - 1 - c[1]), 1)], "angle": IDLE_ANGLE["down"],
                              "handOverlay": path, "spriteW": w, "spriteH": h})
        print("idle", race, c)
    data["sword"] = sword
    with open(DATA, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1)


def rot_paste(canvas, sw, pivot, at, angle):
    """Paste the tip-up sword rotated clockwise by `angle` with its pivot on `at` (canvas px)."""
    big = Image.new("RGBA", (sw.width * 3, sw.height * 3), (0, 0, 0, 0))
    big.alpha_composite(sw, (sw.width, sw.height))
    c = (sw.width + pivot[0], sw.height + pivot[1])
    r = big.rotate(-angle, resample=Image.BICUBIC, center=c)
    canvas.alpha_composite(r, (int(round(at[0] - c[0])), int(round(at[1] - c[1]))))


def check(out_dir, race="lion"):
    """Per direction: 8 walk frames composited as the game draws them (tail, body, head, sword front/behind, fingers) + idle-down, and a
    3x zoom of the hand / grip per frame."""
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import importlib.util
    spec = importlib.util.spec_from_file_location("w", os.path.join(ROOT, "Tools", "build-astral-kin-walk.py"))
    w = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(w)
    os.makedirs(out_dir, exist_ok=True)
    data = json.load(open(DATA, encoding="utf-8"))
    S = data["sword"]
    sw = Image.open(os.path.join(RES, S["sprite"] + ".png")).convert("RGBA")
    rows, zrows = [], []
    for D in S["dirs"]:
        d = D["dir"]
        hand_sheet = np.asarray(Image.open(os.path.join(RES, D["handSheet"] + ".png")).convert("RGBA")) if D["front"] else None
        tiles, zooms = [], []
        for f in range(8):
            big, o = w.compose(d, race, f, data)
            hx, hy = D["hands"][2 * f] + o, D["hands"][2 * f + 1] + o  # hands were read on the baked (bobbed) cells
            if D["front"]:
                rot_paste(big, sw, S["pivot"], (hx, hy), D["angles"][f])
                hc = Image.fromarray(body_cell(hand_sheet, f).copy())
                big.alpha_composite(hc, (o, o))
            else:
                under = Image.new("RGBA", big.size, (0, 0, 0, 0))
                rot_paste(under, sw, S["pivot"], (hx, hy), D["angles"][f])
                under.alpha_composite(big)
                big = under
            bg = Image.new("RGBA", big.size, (238, 214, 168, 255))
            bg.alpha_composite(big)
            tiles.append(bg.crop((o - 20, o - 80, o + CW + 20, o + CH + 10)))
            z = bg.crop((int(hx - 45), int(hy - 45), int(hx + 45), int(hy + 45))).resize((270, 270), Image.NEAREST)
            ImageDraw.Draw(z).text((4, 4), "%s F%d" % (d, f + 1), fill=(0, 0, 0))
            zooms.append(z)
        rows.append(tiles)
        zrows.append(zooms)
    tw, th = rows[0][0].size
    out = Image.new("RGB", (tw * 8, th * 4), (238, 214, 168))
    for r, tiles in enumerate(rows):
        for i, t in enumerate(tiles):
            out.paste(t.convert("RGB"), (i * tw, r * th))
    out.save(os.path.join(out_dir, "sword-walk-%s-4dirs.png" % race))
    zo = Image.new("RGB", (270 * 8, 270 * 4), (255, 255, 255))
    for r, zs in enumerate(zrows):
        for i, z in enumerate(zs):
            zo.paste(z.convert("RGB"), (i * 270, r * 270))
    zo.save(os.path.join(out_dir, "sword-grip-zoom-%s.png" % race))
    # idle-down with sword
    I = [x for x in S["idle"] if x["race"] == race][0]
    idle = Image.open(os.path.join(RES, "Sprites", "astral-kin", "warrior-%s.png" % race)).convert("RGBA")
    cell = Image.new("RGBA", (CW + 200, CH + 200), (238, 214, 168, 255))
    ox, oy = 100 + CW // 2 - idle.width // 2, 100 + SOLE - idle.height + 1
    cell.alpha_composite(idle, (ox, oy))
    rot_paste(cell, sw, S["pivot"], (I["hand"][0] + 100, I["hand"][1] + 100), I["angle"])
    cell.alpha_composite(Image.open(os.path.join(RES, I["handOverlay"] + ".png")).convert("RGBA"), (ox, oy))
    cell.convert("RGB").save(os.path.join(out_dir, "sword-idle-%s.png" % race))
    print("wrote", out_dir)


if __name__ == "__main__":
    if sys.argv[1] == "write":
        write()
    else:
        for r in ("lion", "rabbit", "fox"):
            check(sys.argv[2], r)
