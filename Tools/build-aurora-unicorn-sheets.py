"""Aurora Unicorn mount (24/12/2026): ChatGPT sheets on flat magenta -> game sheets + Data/mounts/aurora-unicorn.json (MountSet format).

Source  docs/reference/mounts/astral-mount-system/aurora-unicorn-idle-walk-4x4-chatgpt.png   1280 x 1280, 4 x 4 cells of 320, rows down, up, left, right;
                                                                                             col 1 = standing, cols 2-4 = walk loop
        docs/reference/mounts/astral-mount-system/aurora-unicorn-idle-cute-4x4-chatgpt.png   same grid, 4 frames of the "nod off, wag the tail" idle action
Output  Assets/Resources/Sprites/mounts/aurora-unicorn/run.png, idle-cute.png   4 x 4 cells of CELL px (feet on row FEET), keyed, no magenta fringe
        Assets/Resources/Sprites/mounts/aurora-unicorn/portrait.png            right-facing standing cell, trimmed (Mount Shop card)
        Assets/Resources/Data/mounts/aurora-unicorn.json                       cell, feet, unitsPerPx, per row: seat per frame (run frames, then the 4 idle-action frames),
                                                                               cut, walkStart 1, cuteSheet + cuteMs
Check   Assets/ArtLibrary/mounts/aurora-unicorn/check/aurora-check.png         keyed cells on green with the feet line (red) and the seat (blue)

Keying: distance to #FF00FF, soft ramp, edge pixels un-mixed against the magenta (fg = (c - (1 - a) * M) / a) and de-spilled, then the RGB of fully
transparent pixels is bled from the nearest opaque pixel so bilinear filtering never pulls magenta in.
Feet: lowest GOLD pixel (hoof bands) in the lower part of the figure (the tail may hang lower than the hooves in the up view); every cell is shifted so
that line lands on FEET.
Seat = top-centre of the saddle: the teal blanket + gold cantle (rows up / left / right); the front view shows only the gold saddle arc above the head,
its top-centre is used. SEAT_DROP lowers it a few px (the rider's crotch sits in the saddle, not on its rim).
Cut: down row 0 (the whole unicorn is drawn over the rider: head and mane in front), up row -1 (rider in front of everything), sides seat - 12
(HeroRenderer draws both parts behind the rider from the side). Scale: the saddle top stands SEAT_UNITS world units above the feet (premium mounts: 0.62 of the
20.5 unit hero, build-mount-sheets.py), a chibi unicorn: with the seated animal riders the whole ride is ~130-145 % of a standing hero.

  python Tools/build-aurora-unicorn-sheets.py
"""
import json, os, re, uuid
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC = f"{ROOT}/docs/reference/mounts/astral-mount-system"
WALK_SRC, CUTE_SRC = f"{SRC}/aurora-unicorn-idle-walk-4x4-chatgpt.png", f"{SRC}/aurora-unicorn-idle-cute-4x4-chatgpt.png"
FOLDER = "aurora-unicorn"
OUT, DATA, CHECK = f"{ROOT}/Assets/Resources/Sprites/mounts/{FOLDER}", f"{ROOT}/Assets/Resources/Data/mounts", f"{ROOT}/Assets/ArtLibrary/mounts/{FOLDER}/check"
META_TEMPLATE = f"{ROOT}/Assets/Resources/Sprites/monsters/taurus/tauAmberSporeling/tauAmberSporeling.png.meta"

SRC_CELL, CELL, FEET, PAD_X = 320, 352, 336, 16      # source cell -> game cell (16 px side margin, feet line 336, 16 px below it for a hanging tail)
SEAT_UNITS = 6.7                                      # world units from the feet to the saddle top. 24/12 user "lúc cưỡi thú đang bị to hơn bình thường": 12.7 drew the rider ~1.9x the walking hero (eye gap 42 vs 22 px at 1080p) -> 12.7 * 0.53
SEAT_DROP = {0: 0, 1: 0, 2: 0, 3: 0}                  # px below the detected saddle top (unused while SEAT_FIXED is on)
# ChatGPT's saddle points (rider art brief, 24/12), source 320 cell px, y down, same for every walk AND idle-cute frame: down, up, left, right.
# They move with the cell's feet shift. Set to None to use the detected saddle top-centre (seat_of) instead.
SEAT_FIXED = {0: (160, 64), 1: (160, 133), 2: (178, 155), 3: (142, 155)}
CUT_ABOVE, CLIP_BELOW = 12, 12
CUTE_MS = [150, 250, 350, 150]
MAGENTA = np.array([255.0, 0.0, 255.0])


def write_meta(png):
    """Texture .meta like the other mount sheets (nPOTScale 0), a fresh guid; kept when present."""
    if os.path.exists(png + ".meta"):
        return
    txt = open(META_TEMPLATE, encoding="utf-8").read()
    txt = re.sub(r"guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, txt, count=1)
    open(png + ".meta", "w", encoding="utf-8").write(txt)


def key_magenta(rgb):
    """rgb float (H, W, 3) -> RGBA uint8, magenta keyed with a soft edge, un-mixed, de-spilled, RGB bled into the transparent area."""
    d = np.sqrt(((rgb - MAGENTA) ** 2).sum(-1))
    a = np.clip((d - 60.0) / 90.0, 0.0, 1.0)             # 60 = background (+ noise), 150 = lightest legit pastel (mane lilac ~170)
    a[a < 0.06] = 0.0
    out = rgb.copy()
    band = (a > 0) & (a < 1)
    if band.any():
        fg = (rgb - (1 - a[..., None]) * MAGENTA) / np.maximum(a[..., None], 0.05)
        fg = np.clip(fg, 0, 255)
        spill = np.maximum(0, np.minimum(fg[..., 0], fg[..., 2]) - fg[..., 1] - 30)   # leftover magenta lean on edge pixels only
        fg[..., 0] -= spill * 0.7
        fg[..., 2] -= spill * 0.7
        out[band] = np.clip(fg[band], 0, 255)
    solid = a > 0
    idx = ndimage.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    out = out[idx[0], idx[1]] * (~solid)[..., None] + out * solid[..., None]            # transparent texels take the nearest opaque colour
    return np.dstack([np.clip(out, 0, 255), a * 255.0]).round().astype(np.uint8)


def masks(cell):
    """(alpha > 0.5, gold, teal) masks of an RGBA cell (gold = hooves, horn, saddle trim; teal = saddle blanket)."""
    hsv = np.asarray(Image.fromarray(np.ascontiguousarray(cell[..., :3])).convert("HSV")).astype(int)
    h, s, v = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    solid = cell[..., 3] > 128
    gold = solid & (h >= 18) & (h <= 36) & (s >= 115) & (v >= 170)
    teal = solid & (h >= 124) & (h <= 153) & (s >= 107) & (v >= 70) & (v <= 185)
    return solid, gold, teal


def feet_row(cell):
    """Lowest gold pixel row in the lower part of the figure; falls back to the lowest opaque row."""
    solid, gold, _ = masks(cell)
    ys = np.nonzero(solid.any(1))[0]
    top, bottom = int(ys.min()), int(ys.max())
    lo = top + int(0.55 * (bottom - top))
    g = np.nonzero(gold[lo:].any(1))[0]
    return lo + int(g.max()) if len(g) else bottom


def seat_of(cell, row):
    """Saddle top-centre (x, y) in cell px (y down), or None. Row 0 = front view: the gold arc above the head."""
    if SEAT_FIXED:
        return SEAT_FIXED[row]
    solid, gold, teal = masks(cell)
    ys = np.nonzero(solid.any(1))[0]
    if row == 0:
        y0 = int(ys.min())
        xs = np.nonzero(solid[y0:y0 + 6].any(0))[0]
        return float(xs.mean()), float(y0 + SEAT_DROP[0])
    lab, n = ndimage.label(teal)
    keep = np.zeros_like(teal)
    for i in range(1, n + 1):
        if (lab == i).sum() >= 40:
            keep |= lab == i
    yy, xx = np.nonzero(keep)
    if len(yy) == 0:
        return None
    x0, x1, y0, y1 = xx.min(), xx.max(), yy.min(), yy.max()
    gy, gx = np.nonzero(gold[max(0, y0 - 45):y1 + 1, max(0, x0 - 4):x1 + 5])
    top = y0
    if len(gy):
        top = min(top, int(gy.min()) + max(0, y0 - 45))
    return float((x0 + x1) / 2), float(top + SEAT_DROP[row])


def load_cells(path):
    """The sheet keyed and cut: cells[row][col] RGBA uint8 (SRC_CELL square)."""
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(float)
    keyed = key_magenta(rgb)
    return [[keyed[r * SRC_CELL:(r + 1) * SRC_CELL, c * SRC_CELL:(c + 1) * SRC_CELL] for c in range(4)] for r in range(4)]


def place(cells):
    """cells -> (sheet image, per-cell seat [row][col] in game cell px or None, per-cell feet shift)."""
    sheet = Image.new("RGBA", (4 * CELL, 4 * CELL), (0, 0, 0, 0))
    seats = [[None] * 4 for _ in range(4)]
    for r in range(4):
        for c in range(4):
            cell = cells[r][c]
            dy = FEET - feet_row(cell)
            canvas = np.zeros((CELL, CELL, 4), np.uint8)
            h = min(SRC_CELL, CELL - dy)                      # rows of the source that still fit under the feet margin (only empty texels fall off)
            canvas[dy:dy + h, PAD_X:PAD_X + SRC_CELL] = cell[:h]
            sheet.paste(Image.fromarray(canvas), (c * CELL, r * CELL))
            s = seat_of(cell, r)
            seats[r][c] = None if s is None else (s[0] + PAD_X, s[1] + dy)
    return sheet, seats


def fill_missing(row_seats):
    """A frame whose saddle was not found takes the previous found frame (or the next one)."""
    good = [s for s in row_seats if s is not None]
    if not good:
        raise SystemExit("no saddle found in a whole row: check the keyed art")
    out, last = [], good[0]
    for s in row_seats:
        last = s if s is not None else last
        out.append(last)
    return out


def main():
    os.makedirs(OUT, exist_ok=True); os.makedirs(DATA, exist_ok=True); os.makedirs(CHECK, exist_ok=True)
    run_sheet, run_seats = place(load_cells(WALK_SRC))
    cute_sheet, cute_seats = place(load_cells(CUTE_SRC))
    run_sheet.save(f"{OUT}/run.png"); cute_sheet.save(f"{OUT}/idle-cute.png")
    write_meta(f"{OUT}/run.png"); write_meta(f"{OUT}/idle-cute.png")

    seats = [fill_missing(run_seats[r] + cute_seats[r]) for r in range(4)]        # 8 frames per row: 4 run, 4 idle-action
    # The painted saddle stays put on every frame (ChatGPT drew it fixed); per-frame detection jitters (mane / tail crossing it),
    # which would shake the rider -> one seat per row = the standing frame's.
    seats = [[seats[r][0]] * len(seats[r]) for r in range(4)]
    saddle_px = float(np.median([FEET - seats[r][0][1] + SEAT_DROP[r] for r in (2, 3)]))  # side rows, standing frame: saddle top above the feet
    units_per_px = SEAT_UNITS / saddle_px
    rows = []
    for r in range(4):
        sy0 = seats[r][0][1]
        cut = 0 if r == 0 else -1 if r == 1 else int(round(sy0 - CUT_ABOVE))
        rows.append({"seatX": [round(s[0], 1) for s in seats[r]], "seatY": [round(s[1], 1) for s in seats[r]], "cut": cut, "clipBelow": CLIP_BELOW,
                     "bob": [int(round(s[1] - sy0)) for s in seats[r]], "idle": 0})
    js = {"note": "Tools/build-aurora-unicorn-sheets.py; rows down, up, left, right; frames 0-3 = run sheet (0 standing, 1-3 walk), 4-7 = idle-cute sheet; "
                  "seat = saddle top-centre (cell px, y down); cut: 0 whole mount over the rider, -1 whole mount behind it",
          "sheet": f"Sprites/mounts/{FOLDER}/run", "cuteSheet": f"Sprites/mounts/{FOLDER}/idle-cute", "cuteMs": CUTE_MS, "walkStart": 1,
          "cell": CELL, "feet": FEET, "unitsPerPx": round(units_per_px, 5), "rows": rows}
    json.dump(js, open(f"{DATA}/{FOLDER}.json", "w"), indent=1)

    # Mount Shop portrait: the standing right-facing cell, trimmed with a small margin (the card draws it 200 px per unit, pivot at the feet).
    cell = run_sheet.crop((0, 3 * CELL, CELL, 4 * CELL))
    box = cell.getbbox()
    cell.crop((max(0, box[0] - 8), max(0, box[1] - 8), min(CELL, box[2] + 8), min(CELL, box[3] + 8))).save(f"{OUT}/portrait.png")
    write_meta(f"{OUT}/portrait.png")

    # check board: both sheets on green, feet line red, seat blue
    board = Image.new("RGBA", (8 * CELL, 4 * CELL), (168, 206, 120, 255))
    board.alpha_composite(run_sheet, (0, 0)); board.alpha_composite(cute_sheet, (4 * CELL, 0))
    dr = ImageDraw.Draw(board)
    for r in range(4):
        for k in range(8):
            x0, y0 = k * CELL, r * CELL
            dr.line([(x0, y0 + FEET), (x0 + CELL, y0 + FEET)], fill=(200, 60, 50, 255))
            sx, sy = seats[r][k]
            dr.ellipse([x0 + sx - 4, y0 + sy - 4, x0 + sx + 4, y0 + sy + 4], outline=(0, 0, 255, 255), width=2)
    board.convert("RGB").save(f"{CHECK}/aurora-check.png")
    print(f"unitsPerPx {units_per_px:.5f} (saddle {saddle_px:.0f} px above feet = {SEAT_UNITS} units)")
    for r in range(4):
        print("row", r, "cut", rows[r]["cut"], "seatY", rows[r]["seatY"])
    print(f"check board: {CHECK}/aurora-check.png")


if __name__ == "__main__":
    main()
