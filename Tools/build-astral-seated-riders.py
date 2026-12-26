"""Seated animal riders (24/12/2026): ChatGPT M11_*_Seated.png (896 x 896, 2 x 2 cells of 448, magenta) -> keyed
Assets/Resources/Sprites/astral-kin/ride/<figure>-seated.png (TL down, TR up, BL left, BR right), then a composite on the Aurora Unicorn to compare
with docs/reference/mounts/astral-mount-system/M11_Rider_Check.png.

Run Tools/build-aurora-unicorn-sheets.py first (the composite reads its sheet + json). Same magenta key as the unicorn.
Seat = (224, 336) in every 448 cell (bottom of the seat). RATIO = rider px * ratio = unicorn px (ChatGPT, measured on the 320 unicorn cell; the game
cell is 352 with the same pixel size). Game side: Data/astral-kin/ride/seated-riders.json (`cell` 448, `scale`) -> RIDER_SCALE below is the number
that goes into `scale` (= ratio * unicorn unitsPerPx * figure ppu 19.35; printed at the end).

  python Tools/build-astral-seated-riders.py
"""
import importlib.util, json, os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
spec = importlib.util.spec_from_file_location("aurora", f"{ROOT}/Tools/build-aurora-unicorn-sheets.py")
au = importlib.util.module_from_spec(spec); spec.loader.exec_module(au)

SRC = f"{ROOT}/docs/reference/mounts/astral-mount-system"
OUT = f"{ROOT}/Assets/Resources/Sprites/astral-kin/ride"
FIG = {"mechanic-rabbit": ("M11_Mechanic_Rabbit_Seated.png", 0.86), "battlemage-cat": ("M11_Battlemage_Cat_Seated.png", 0.84),
       "archer-fox": ("M11_Archer_Fox_Seated.png", 1.12), "cleric-deer": ("M11_Cleric_Deer_Seated.png", 1.00)}
CELL, SEAT = 448, (224, 336)
HERO_PPU = 19.35


def main():
    os.makedirs(OUT, exist_ok=True)
    js = json.load(open(f"{ROOT}/Assets/Resources/Data/mounts/aurora-unicorn.json"))
    upp = js["unitsPerPx"]
    sheet = Image.open(f"{ROOT}/Assets/Resources/Sprites/mounts/aurora-unicorn/run.png").convert("RGBA")
    C = js["cell"]
    scales = {}
    TOP = C // 2                     # headroom: the rider sticks out above the unicorn cell
    board = Image.new("RGBA", (4 * C, 4 * (C + TOP)), (168, 206, 120, 255))
    for i, (fig, (fname, ratio)) in enumerate(FIG.items()):
        keyed = au.key_magenta(np.asarray(Image.open(f"{SRC}/{fname}").convert("RGB")).astype(float))
        img = Image.fromarray(keyed)
        img.save(f"{OUT}/{fig}-seated.png")
        au.write_meta(f"{OUT}/{fig}-seated.png")
        scales[fig] = round(ratio * upp * HERO_PPU, 3)
        for r in range(4):
            cell = img.crop(((r % 2) * CELL, (r // 2) * CELL, (r % 2) * CELL + CELL, (r // 2) * CELL + CELL))
            k = int(round(CELL * ratio))
            rider = cell.resize((k, k), Image.LANCZOS)
            sx, sy = js["rows"][r]["seatX"][0], js["rows"][r]["seatY"][0]
            pos = (int(round(sx - SEAT[0] * ratio)), int(round(sy - SEAT[1] * ratio)))
            canvas = Image.new("RGBA", (C, C + TOP), (0, 0, 0, 0))
            uni = sheet.crop((0, r * C, C, (r + 1) * C))
            if r == 0:                      # down: unicorn body -> rider -> head + mane over it (whole unicorn over the rider, cut 0)
                canvas.alpha_composite(rider, (pos[0], pos[1] + TOP))
                canvas.alpha_composite(uni, (0, TOP))
            else:
                canvas.alpha_composite(uni, (0, TOP))
                canvas.alpha_composite(rider, (pos[0], pos[1] + TOP))
            board.alpha_composite(canvas, (r * C, i * (C + TOP)))
    os.makedirs(au.CHECK, exist_ok=True)
    board.convert("RGB").save(f"{au.CHECK}/aurora-riders-check.png")
    print("composite:", f"{au.CHECK}/aurora-riders-check.png")
    print("put these `scale` values in Data/astral-kin/ride/seated-riders.json:", scales)


if __name__ == "__main__":
    main()
