"""Twin Fang pose sheets for the Warrior lion (ChatGPT, 21/12/2026) -> game sheets.

Input : Assets/ArtLibrary/astral-kin/twin-fang/warrior-lion-twinfang-<dir>-raw-v<N>.png
        1536x1024, 3x2 cells of 512, flat #00FF00 key, sole roughly on y=460 of each cell.
Output: Assets/Resources/Sprites/astral-kin/twin-fang/warrior-lion-twinfang-<dir>-3x2.png
        RGBA 1920x1120, 3x2 cells of 640x560, sole on y=500 of each cell, horizontal centre of the drawn cell kept at x=320.
        The figure is scaled so the guard pose (cell 6) is as tall as the approved basic-attack guard
        (Assets/ArtLibrary/astral-kin/attack/warrior-lion-swordattack-<dir>-3x2-v3.png cell 1), so the runtime can draw it at the
        attack sheets' density (512 px cell = 470 px walk cell). Bigger cells than the attack sheets: scaled up, the raised / lunging
        blade would leave a 512 cell.
Key: soft alpha from the distance to pure green, green spill pulled down to max(r, b) on the edge pixels.

Usage: python Tools/build-twin-fang-lion-sheet.py right v1
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SRC_CELL, OUT_W, OUT_H, OUT_SOLE = 512, 640, 560, 500


def key(rgb):
    a = rgb.astype(np.float32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    spill = g - np.maximum(r, b)                       # how green the pixel is
    alpha = np.clip(1.0 - (spill - 40.0) / 90.0, 0.0, 1.0)  # >=130 greener than r/b: key; <=40: solid
    alpha[(g < 120)] = 1.0
    g2 = np.where(spill > 0, np.maximum(r, b) + np.clip(spill, 0, None) * 0.15, g)  # despill
    out = np.dstack([r, np.minimum(g, g2), b, alpha * 255.0])
    out[..., :3] *= (alpha[..., None] > 0)
    return np.clip(out, 0, 255).astype(np.uint8)


def cell_box(alpha, i):
    cx, cy = (i % 3) * SRC_CELL, (i // 3) * SRC_CELL
    ys, xs = np.nonzero(alpha[cy:cy + SRC_CELL, cx:cx + SRC_CELL] > 40)
    return ys.min(), ys.max(), xs.min(), xs.max()


def main():
    direction, ver = sys.argv[1], sys.argv[2]
    src = ROOT / f"Assets/ArtLibrary/astral-kin/twin-fang/warrior-lion-twinfang-{direction}-raw-{ver}.png"
    ref = ROOT / f"Assets/ArtLibrary/astral-kin/attack/warrior-lion-swordattack-{direction}-3x2-v{3 if direction in ('left', 'right') else 1}.png"
    rgba = key(np.asarray(Image.open(src).convert("RGB")))
    alpha = rgba[..., 3]
    refa = np.asarray(Image.open(ref))[..., 3]
    soles = [cell_box(alpha, i)[1] for i in range(6)]
    sole = int(np.median(soles))
    top, bottom, _, _ = cell_box(alpha, 5)
    rtop = int(np.nonzero(refa[0:512, 0:512] > 40)[0].min())
    rbottom = int(np.nonzero(refa[0:512, 0:512] > 40)[0].max())
    k = (rbottom - rtop) / float(bottom - top)
    print(f"{direction}: soles {soles} -> {sole}; guard {bottom - top}px vs approved {rbottom - rtop}px -> scale {k:.3f}")
    sheet = Image.new("RGBA", (OUT_W * 3, OUT_H * 2), (0, 0, 0, 0))
    full = Image.fromarray(rgba, "RGBA")
    for i in range(6):
        cx, cy = (i % 3) * SRC_CELL, (i // 3) * SRC_CELL
        cell = full.crop((cx, cy, cx + SRC_CELL, cy + SRC_CELL))
        big = cell.resize((round(SRC_CELL * k), round(SRC_CELL * k)), Image.LANCZOS)
        # cell centre x -> 320, sole -> 500
        ox = round(OUT_W / 2 - (SRC_CELL / 2) * k)
        oy = round(OUT_SOLE - soles[i] * k)  # each cell on its own sole: the planted foot stays on the ground line
        tile = Image.new("RGBA", (OUT_W, OUT_H), (0, 0, 0, 0))
        tile.alpha_composite(big, (max(ox, 0), max(oy, 0)), (max(-ox, 0), max(-oy, 0)))
        a = np.asarray(tile)[..., 3]
        edge = a[:, 0].max(), a[:, -1].max(), a[0, :].max(), a[-1, :].max()
        if max(edge) > 40:
            print(f"  cell {i + 1}: art touches the cell edge {edge}")
        sheet.alpha_composite(tile, ((i % 3) * OUT_W, (i // 3) * OUT_H))
    out = ROOT / f"Assets/Resources/Sprites/astral-kin/twin-fang/warrior-lion-twinfang-{direction}-3x2.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out)
    print("wrote", out.relative_to(ROOT))


if __name__ == "__main__":
    main()
