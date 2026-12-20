"""Build race-swapped Warrior attack sheets from the approved Lion body poses.

The 3x2 Lion sheets supply the shared armor, limbs and sword. Each new race's
existing walk head and tail layers are placed using the same per-direction
neck/hip anchors. A hand-authored matte removes only the Lion head/tail; the
tail underlay is reconstructed locally so the cape remains continuous.
"""
import json
import shutil
import uuid
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SPR = ROOT / "Assets/Resources/Sprites/astral-kin"
DATA = ROOT / "Assets/Resources/Data/astral-kin/warrior-walk.json"
ART = ROOT / "Assets/ArtLibrary/astral-kin/attack"
ANCHORS = ART / "warrior-lion-swordattack-anchors-v3.json"
OUT = SPR / "attack"
CELL = 512
SCALE = CELL / 470.0  # walk cells are 420x470; attack cells are 512x512

# Local to each attack frame, top-left origin. Polygons trace the old Lion head
# and tail while leaving the collar, armor, cape and embedded sword intact.
HEAD = {
    "down": [(80, 88), (100, 42), (143, 5), (205, 0), (280, 0), (344, 30), (395, 82), (435, 142), (430, 180), (390, 213), (330, 234), (260, 236), (193, 232), (140, 215), (103, 184), (82, 135)],
    "up": [(78, 88), (103, 37), (150, 0), (280, 0), (350, 31), (405, 86), (440, 151), (435, 195), (390, 226), (320, 250), (250, 254), (184, 242), (132, 216), (98, 180), (78, 130)],
    "left": [(76, 95), (97, 43), (145, 8), (195, 0), (253, 0), (307, 22), (370, 59), (430, 103), (475, 145), (460, 181), (425, 211), (380, 232), (286, 240), (244, 237), (202, 219), (156, 198), (112, 166), (86, 128)],
    "right": [(76, 95), (98, 43), (147, 8), (198, 0), (258, 0), (312, 22), (375, 60), (435, 103), (478, 146), (463, 183), (426, 212), (381, 233), (289, 241), (246, 238), (204, 220), (158, 198), (113, 166), (86, 128)],
}
# The tail swings across the cape during the six attack poses, so each frame
# needs its own matte. Coordinates are local to a 512x512 cell.
TAIL = {
    "down": [[(388, 244), (399, 226), (417, 220), (437, 225), (455, 243), (465, 269), (462, 296), (449, 322), (431, 340), (411, 341), (395, 326), (385, 303), (383, 276)]] * 6,
    "up": [
        [(220, 298), (230, 284), (246, 280), (262, 284), (274, 297), (280, 314), (277, 330), (266, 343), (251, 349), (236, 343), (224, 331), (218, 315)],
        [(220, 298), (230, 284), (246, 280), (262, 284), (274, 297), (280, 314), (277, 330), (266, 343), (251, 349), (236, 343), (224, 331), (218, 315)],
        [(220, 298), (230, 284), (246, 280), (262, 284), (274, 297), (280, 314), (277, 330), (266, 343), (251, 349), (236, 343), (224, 331), (218, 315)],
        [(270, 241), (308, 254), (354, 278), (399, 314), (435, 353), (453, 378), (445, 397), (422, 407), (392, 399), (359, 380), (329, 355), (301, 332), (276, 313), (256, 287)],
        [(220, 298), (230, 284), (246, 280), (262, 284), (274, 297), (280, 314), (277, 330), (266, 343), (251, 349), (236, 343), (224, 331), (218, 315)],
        [(220, 298), (230, 284), (246, 280), (262, 284), (274, 297), (280, 314), (277, 330), (266, 343), (251, 349), (236, 343), (224, 331), (218, 315)],
    ],
    "left": [[(389, 242), (400, 225), (418, 218), (436, 222), (452, 239), (460, 260), (456, 282), (444, 303), (427, 316), (409, 316), (394, 303), (386, 283), (385, 261)]] * 6,
    "right": [[(55, 244), (66, 226), (84, 219), (102, 223), (119, 240), (128, 261), (125, 283), (113, 304), (96, 317), (78, 317), (63, 304), (55, 284), (52, 262)]] * 6,
}
def sprite_path(relative):
    return ROOT / "Assets/Resources" / (relative + ".png")


def mask_polygon(points):
    mask = Image.new("L", (CELL, CELL), 0)
    ImageDraw.Draw(mask).polygon(points, fill=255)
    return np.asarray(mask) > 0


def paste_layer(canvas, path, pivot, anchor, scale=SCALE):
    layer = Image.open(sprite_path(path)).convert("RGBA")
    layer = layer.resize((round(layer.width * scale), round(layer.height * scale)), Image.Resampling.LANCZOS)
    px, py = pivot
    x = round(anchor[0] - px * scale)
    y = round(anchor[1] - py * scale)
    canvas.alpha_composite(layer, (x, y))


def paste_tail(canvas, path, direction, race, frame):
    layer = Image.open(sprite_path(path)).convert("RGBA")
    size_scale = SCALE * {"lion": 0.8, "fox": 0.65, "rabbit": 1.2}[race]
    layer = layer.resize((round(layer.width * size_scale), round(layer.height * size_scale)), Image.Resampling.LANCZOS)
    centers = {
        "down": [(407, 290), (407, 285), (407, 276), (407, 303), (417, 302), (407, 289)],
        "up": [(255, 302), (255, 302), (255, 305), (280, 307), (294, 312), (256, 307)],
        "left": [(407, 269), (424, 262), (439, 249), (414, 283), (415, 293), (430, 281)],
        "right": [(109, 270), (85, 260), (67, 243), (111, 279), (120, 292), (86, 279)],
    }
    cx, cy = centers[direction][frame]
    canvas.alpha_composite(layer, (round(cx - layer.width / 2), round(cy - layer.height / 2)))


def sword_pixels(rgba, frame_data):
    mask = Image.new("L", (CELL, CELL), 0)
    draw = ImageDraw.Draw(mask)
    grip, tip = frame_data["grip"], frame_data["tip"]
    draw.line((tuple(grip), tuple(tip)), fill=255, width=60)
    for point in (grip, tip):
        x, y = point
        draw.ellipse((x - 23, y - 23, x + 23, y + 23), fill=255)
    corridor = np.asarray(mask) > 0
    hsv = cv2.cvtColor(rgba[..., :3], cv2.COLOR_RGB2HSV)
    hue, sat, val = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    blade = ((hue >= 88) & (hue <= 140) & (sat >= 55) & (val >= 125))
    gold = ((hue <= 38) & (sat >= 90) & (val >= 95))
    steel = (sat <= 90) & (val >= 205)
    grip_hand = (hue <= 32) & (sat >= 30) & (val <= 175)
    keep = (corridor & (blade | gold | steel | grip_hand)).astype(np.uint8)
    return cv2.dilate(keep, np.ones((3, 3), np.uint8), iterations=1) > 0


def build_sheets(source_path, direction, races, data, anchor_data):
    src = Image.open(source_path).convert("RGBA")
    if src.size != (CELL * 3, CELL * 2):
        raise ValueError(f"unexpected source sheet size: {source_path} {src.size}")
    body_sheet = Image.new("RGBA", src.size, (0, 0, 0, 0))
    head_sheets = {race: Image.new("RGBA", src.size, (0, 0, 0, 0)) for race in races}
    tail_sheets = {race: Image.new("RGBA", src.size, (0, 0, 0, 0)) for race in races}
    dir_index = {"down": 0, "up": 1, "left": 2, "right": 3}[direction]
    # Raise the race head slightly for the attack pose so the ears/hair clear
    # the collar and do not appear to sink into the shoulders.
    head_anchors = {
        "down": [(256, 229), (256, 227), (256, 221), (256, 225), (256, 229), (256, 229)],
        # In the back-facing attack pose and screen-right profile, the neck
        # sits lower than in the front/left pose. Keep those pivots lower so
        # the head meets the collar instead of floating above it.
        "up": [(256, 250), (256, 247), (256, 241), (256, 244), (256, 248), (256, 250)],
        "left": [(239, 226), (239, 222), (239, 216), (239, 222), (239, 226), (239, 226)],
        "right": [(273, 234), (273, 230), (273, 224), (273, 230), (273, 234), (273, 234)],
    }
    for frame in range(6):
        col, row = frame % 3, frame // 3
        box = (col * CELL, row * CELL, (col + 1) * CELL, (row + 1) * CELL)
        base = src.crop(box)
        rgba = np.asarray(base).copy()
        tailmask = mask_polygon(TAIL[direction][frame])
        # Keep the body opaque and reconstruct the small cape area underneath
        # the removed Lion tail; transparency here would show the map through.
        rgba[..., :3] = cv2.inpaint(
            rgba[..., :3], tailmask.astype(np.uint8) * 255, 7, cv2.INPAINT_TELEA
        )
        headmask = mask_polygon(HEAD[direction])
        swordmask = sword_pixels(rgba, anchor_data["directions"][direction]["frames"][frame])
        headmask &= ~swordmask
        rgba[..., 3][headmask] = 0
        body = Image.fromarray(rgba, "RGBA")
        body_sheet.paste(body, (col * CELL, row * CELL))
        dir_data = data["dirList"][dir_index]
        for race in races:
            race_layer = next(x for x in dir_data["races"] if x["race"] == race)
            head_cell = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
            tail_cell = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
            paste_layer(head_cell, race_layer["headSprite"], race_layer["headPivot"], head_anchors[direction][frame])
            paste_tail(tail_cell, race_layer["tailSprite"], direction, race, frame)
            head_sheets[race].paste(head_cell, (col * CELL, row * CELL))
            tail_sheets[race].paste(tail_cell, (col * CELL, row * CELL))
    return body_sheet, head_sheets, tail_sheets


def unique_meta(source_meta, dest_meta):
    if dest_meta.exists():
        return
    raw = source_meta.read_text(encoding="utf-8")
    lines = raw.splitlines()
    lines = ["guid: " + uuid.uuid4().hex if line.startswith("guid:") else line for line in lines]
    dest_meta.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    races = ("lion", "fox", "rabbit")
    data = json.loads(DATA.read_text(encoding="utf-8"))
    anchor_data = json.loads(ANCHORS.read_text(encoding="utf-8"))
    sources = {
        "down": ART / "warrior-lion-swordattack-down-3x2-v1.png",
        "up": ART / "warrior-lion-swordattack-up-3x2-v1.png",
        "left": ART / "warrior-lion-swordattack-left-3x2-v3.png",
        "right": ART / "warrior-lion-swordattack-right-3x2-v3.png",
    }
    meta_source = SPR / "walk/body/warrior-walk-down.png.meta"
    for direction, source in sources.items():
        body_sheet, head_sheets, tail_sheets = build_sheets(source, direction, races, data, anchor_data)
        outputs = {f"warrior-common-swordattack-{direction}-3x2-v1": body_sheet}
        for race in races:
            outputs[f"warrior-{race}-swordattack-{direction}-head-3x2-v1"] = head_sheets[race]
            outputs[f"warrior-{race}-swordattack-{direction}-tail-3x2-v1"] = tail_sheets[race]
        for name, sheet in outputs.items():
            dest = OUT / f"{name}.png"
            sheet.save(dest, optimize=True)
            unique_meta(meta_source, dest.with_suffix(dest.suffix + ".meta"))
            print(dest.relative_to(ROOT))


if __name__ == "__main__":
    main()
