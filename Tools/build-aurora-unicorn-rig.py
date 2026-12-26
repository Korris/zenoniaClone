"""Aurora Unicorn "sandwich" mount + rider rig (24/12/2026, user: "làm cách 2").

ChatGPT (이은창, chat https://chatgpt.com/c/6b2ca0e1-ad94-83ee-8228-f50cce8dcfc5) painted, in ONE 320 px cell frame shared by mount and riders
(docs/reference/mounts/astral-mount-system/rider-rig/zip/M11Rig/, Rider_Rig.json = the template):
  M11_Walk_Back / M11_IdleCute_Back  4x4, magenta bg: the whole unicorn (rows down, up, left, right; walk col 0 = stand, 1-3 = walk)
  M11_Walk_Front / M11_IdleCute_Front 4x4, transparent: only what covers the rider (handle over the fingers, near flap, down-view head + mane)
  Rider_<Class>.png                   2x2 of 320 (TL down, TR up, BL left, BR right), magenta bg, drawn in the SAME cell frame as the mount
Installs:
  Sprites/mounts/aurora-unicorn/{run,idle-cute,front,front-cute,portrait}.png + Data/mounts/aurora-unicorn.json (MountSet frontSheet = overlay)
  Sprites/astral-kin/ride/<figure>-seated.png + Data/astral-kin/ride/seated-riders.json (cell 320, seat = template seat, one scale)
Scale: rider eye gap 17 art px must read like the walking hero (22 px at 1080p, the old rider at scale 1.664 showed its 42.5 px gap as 42 px)
-> RIDER_SCALE 2.18; the mount art is the same pixel size: unitsPerPx = RIDER_SCALE / 19.35 (AstralSeatedRider ppu, see build-astral-seated-riders.py).
Check: Assets/ArtLibrary/mounts/aurora-unicorn/check/aurora-rig-check.png (back -> rider -> front from the INSTALLED files).
  python Tools/build-aurora-unicorn-rig.py
"""
import importlib.util, json, os, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
spec = importlib.util.spec_from_file_location("au", f"{ROOT}/Tools/build-aurora-unicorn-sheets.py")
au = importlib.util.module_from_spec(spec); spec.loader.exec_module(au)   # key_magenta, write_meta

SRC = sys.argv[1] if len(sys.argv) > 1 else f"{ROOT}/docs/reference/mounts/astral-mount-system/rider-rig/zip/M11Rig"   # or the 2x set
MOUNT_OUT, MOUNT_DATA = f"{ROOT}/Assets/Resources/Sprites/mounts/aurora-unicorn", f"{ROOT}/Assets/Resources/Data/mounts/aurora-unicorn.json"
RIDE_OUT, RIDE_DATA = f"{ROOT}/Assets/Resources/Sprites/astral-kin/ride", f"{ROOT}/Assets/Resources/Data/astral-kin/ride/seated-riders.json"
CHECK = f"{ROOT}/Assets/ArtLibrary/mounts/aurora-unicorn/check"
RIDERS = {"mechanic-rabbit": "Rider_Mechanic.png", "battlemage-cat": "Rider_Battlemage.png", "archer-fox": "Rider_Archer.png", "cleric-deer": "Rider_Cleric.png"}
FIGURE_PPU, CUTE_MS = 19.35, [150, 250, 350, 150]
# 2.18 at a 320 cell = eye gap like the walking hero; 24/12 user "khi cưỡi cơ thể bị nhỏ đi" -> x 1.2. Scaled by 320 / cell for the 2x (640) export.
BODY_BOOST = 1.2
CELL = RIDER_SCALE = None   # set from Rider_Rig.json in main()


def keyed(path):
    """The 2x export ships ready RGBA copies (Unity_RGBA/, ChatGPT's own soft alpha): use them; else key the magenta ourselves."""
    rgba = os.path.join(os.path.dirname(path), "Unity_RGBA", os.path.basename(path))
    if os.path.exists(rgba):
        return Image.open(rgba).convert("RGBA")
    return Image.fromarray(au.key_magenta(np.asarray(Image.open(path).convert("RGB")).astype(float)))


def overlay(front_path, back_keyed):
    """The front layer takes its colours from the keyed back (ChatGPT cut it from that very image, 0 px differ) and its shape from its own alpha."""
    fa = np.asarray(Image.open(front_path).convert("RGBA"))[..., 3].astype(float)
    b = np.asarray(back_keyed).astype(float)
    out = b.copy()
    out[..., 3] = np.minimum(b[..., 3], fa)
    return Image.fromarray(out.round().astype(np.uint8))


def save(img, path):
    img.save(path); au.write_meta(path)


def main():
    global CELL, RIDER_SCALE
    rig = json.load(open(f"{SRC}/Rider_Rig.json"))
    CELL = int(rig["size"][0])
    RIDER_SCALE = round(2.18 * BODY_BOOST * 320.0 / CELL, 3)
    feet = int(rig["baseline"])
    seats = [d["seat"] for d in sorted(rig["directions"], key=lambda d: d["row"])]          # [x, y] per row, cell px y down
    os.makedirs(MOUNT_OUT, exist_ok=True); os.makedirs(RIDE_OUT, exist_ok=True); os.makedirs(CHECK, exist_ok=True)

    walk, cute = keyed(f"{SRC}/M11_Walk_Back.png"), keyed(f"{SRC}/M11_IdleCute_Back.png")
    walk_f, cute_f = overlay(f"{SRC}/M11_Walk_Front.png", walk), overlay(f"{SRC}/M11_IdleCute_Front.png", cute)
    for img, name in ((walk, "run"), (cute, "idle-cute"), (walk_f, "front"), (cute_f, "front-cute")):
        save(img, f"{MOUNT_OUT}/{name}.png")
    cell = walk.crop((0, 3 * CELL, CELL, 4 * CELL)); box = cell.getbbox()                     # shop portrait: standing, facing right
    save(cell.crop((max(0, box[0] - 8), max(0, box[1] - 8), min(CELL, box[2] + 8), min(CELL, box[3] + 8))), f"{MOUNT_OUT}/portrait.png")

    upp = RIDER_SCALE / FIGURE_PPU
    rows = [{"seatX": [float(s[0])] * 8, "seatY": [float(s[1])] * 8, "cut": 0, "clipBelow": CELL, "bob": [0] * 8, "idle": 0} for s in seats]
    js = {"note": "Tools/build-aurora-unicorn-rig.py (sandwich: run = back, front = overlay over the rider). Rows down, up, left, right; frames 0-3 run "
                  "(0 stand), 4-7 idle-cute. seat = Rider_Rig.json seat (cell px, y down), the rider sheets use the same cell frame.",
          "sheet": "Sprites/mounts/aurora-unicorn/run", "cuteSheet": "Sprites/mounts/aurora-unicorn/idle-cute",
          "frontSheet": "Sprites/mounts/aurora-unicorn/front", "frontCuteSheet": "Sprites/mounts/aurora-unicorn/front-cute",
          "cuteMs": CUTE_MS, "walkStart": 1, "cell": CELL, "feet": feet, "unitsPerPx": round(upp, 5), "rows": rows}
    json.dump(js, open(MOUNT_DATA, "w"), indent=1)

    table = {"note": "Tools/build-aurora-unicorn-rig.py: ChatGPT Rider Rig V1 (rider sheets in the mount's 320 cell frame). cell = 320, seat = the "
                     "template seat per direction (down, up, left, right), scale = " + str(RIDER_SCALE) + " (eye gap like the walking hero).", "riders": []}
    board = Image.new("RGBA", (4 * CELL, len(RIDERS) * CELL), (219, 234, 237, 255))
    for i, (fig, fname) in enumerate(RIDERS.items()):
        r = keyed(f"{SRC}/{fname}")
        save(r, f"{RIDE_OUT}/{fig}-seated.png")
        table["riders"].append({"figure": fig, "cell": CELL, "scale": RIDER_SCALE, "seat": [{"x": float(s[0]), "y": float(s[1])} for s in seats]})
        for row in range(4):
            c = Image.new("RGBA", (CELL, CELL))
            c.alpha_composite(walk.crop((CELL, row * CELL, 2 * CELL, (row + 1) * CELL)))                         # a walk frame
            c.alpha_composite(r.crop(((row % 2) * CELL, (row // 2) * CELL, (row % 2 + 1) * CELL, (row // 2 + 1) * CELL)))
            c.alpha_composite(walk_f.crop((CELL, row * CELL, 2 * CELL, (row + 1) * CELL)))
            board.alpha_composite(c, (row * CELL, i * CELL))
    json.dump(table, open(RIDE_DATA, "w"), indent=1)
    board.save(f"{CHECK}/aurora-rig-check.png")
    print("unitsPerPx", round(upp, 5), "feet", feet, "seats", seats, "check", f"{CHECK}/aurora-rig-check.png")


if __name__ == "__main__":
    main()
