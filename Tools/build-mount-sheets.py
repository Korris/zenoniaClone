"""Rideable mounts (05/12/2026, user: "ok làm vào game đi pet thì chỉ cần đi 4 hướng thôi 8 hướng phức tạp quá"): 4 directions only.

Source  Assets/ArtLibrary/mounts/<mount>/<short>-run-chatgpt-N.png   ChatGPT 4 x 3 sheet (4 run frames x rows down, up, right; left = right mirrored),
        flat #FF00FF or #00FF00 (keyed like the monster sheets, Tools/build-ro-soft-monsters.py key_any / frames_4x3). Highest N wins.
Output  Assets/Resources/Sprites/mounts/<mount>/run.png   4 x 4 cells CELL px, rows down, up, left, right; feet on row FEET
        Assets/Resources/Data/mounts/<mount>.json          cell, feet, unitsPerPx, per row: seat (x, y) per frame, front cut row, idle frame
Check   Assets/ArtLibrary/mounts/<mount>/check/<mount>-rider.png   every frame with the class idle cut at the hips on the seat (a quick SEAT / scale
        preview only: the game draws the SEATED body, Tools/build-mount-rider-seated.py; check those in game)

Seat (SEAT): where the rider's crotch goes on frame 0 of a row, cell px, read off the check sheet; later frames follow the body's bob (row alpha
profile of the upper body matched to frame 0). Cut (CUT): mount pixels below this row of frame 0 are drawn OVER the rider, the rest behind.
Scale: SEAT_H = seat height above the feet in hero heights H (concept v4: the saddle sits at ~0.6 H), measured on the right row.

  python Tools/build-mount-sheets.py build <mount|all>
  python Tools/build-mount-sheets.py check <mount|all> [cls]
"""
import glob, importlib.util, json, os, re, sys
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC, OUT, DATA = f"{ROOT}/Assets/ArtLibrary/mounts", f"{ROOT}/Assets/Resources/Sprites/mounts", f"{ROOT}/Assets/Resources/Data/mounts"
CELL, FEET, MARGIN = 448, 440, 4
HERO_UNITS = 20.5            # HeroLayeredSet.BodyUnits: the hero's full height in world units (before the dev hero scale)
# judicator-leon (the old soft lion art, replaced 05/12 by imperius-leon) was deleted 06/12 with its art (user: "có" to deleting it)
# frostfang-sovereign + imperius-leon = premium shop mounts (ChatGPT concept docs/reference/mounts/premium-mounts-wolf-lion-concept-chatgpt-v2.png)
SHORT = {"brambleback-boar": "boar", "galebeak-runner": "galebeak", "moonblossom-stag": "stag", "imperius-leon": "imperius", "frostfang-sovereign": "frostfang", "stormwing-drake": "drake", "voidfang-kirin": "kirin"}
SEAT_H = {"brambleback-boar": 0.58, "galebeak-runner": 0.62, "moonblossom-stag": 0.66,
          "imperius-leon": 0.62, "frostfang-sovereign": 0.62, "stormwing-drake": 0.62, "voidfang-kirin": 0.62}
# rows: 0 down, 1 up, 2 left (mirror of right, filled in), 3 right. (seat x, seat y) on frame 0; cut row; idle frame
# seats after ChatGPT's review of the first composite (05/12, chat "Thiết kế pet cưỡi": rider too high, side views most; Stag / Leon too small)
# 2nd pass after ChatGPT's in-game review of the SEATED riders (9.0/10): Boar front + sides, Galebeak sides a little lower; Stag up lower, side toward the tail
SEAT = {"brambleback-boar": {0: (224, 235), 1: (224, 270), 3: (187, 292)},
        "galebeak-runner": {0: (224, 184), 1: (224, 240), 3: (209, 288)},
        "moonblossom-stag": {0: (224, 208), 1: (224, 261), 3: (184, 289)},
        # shop mounts: the old Judicator Leon's seats ((224, 190), (224, 234), (202, 289)), then ChatGPT's in-game review (06/12, H ~ 243 mount px): Leon / Frostfang down lower ~1.5 % H,
        # Frostfang sides lower 1 %, Drake sides 2 % / Kirin sides 3 % back toward the tail, Drake / Kirin up lower 1 %
        "imperius-leon": {0: (224, 194), 1: (224, 234), 3: (202, 289)},
        "frostfang-sovereign": {0: (224, 194), 1: (224, 234), 3: (202, 291)},
        "stormwing-drake": {0: (224, 190), 1: (224, 236), 3: (197, 289)},
        "voidfang-kirin": {0: (224, 190), 1: (224, 238), 3: (195, 291)}}  # 2nd review: kirin sides + up 1 % H lower
# scale: SEAT_H measured at this side-view seat row (the first, saddle-top reading), times SCALE_MUL (review: Boar +5 %, Stag +15 %, Leon +10 %)
SCALE_SEAT_Y = {"brambleback-boar": 268, "galebeak-runner": 272, "moonblossom-stag": 274,
                "imperius-leon": 274, "frostfang-sovereign": 274, "stormwing-drake": 274, "voidfang-kirin": 274}
SCALE_MUL = {"brambleback-boar": 1.05, "galebeak-runner": 1.0, "moonblossom-stag": 1.15,
             "imperius-leon": 1.10, "frostfang-sovereign": 1.10, "stormwing-drake": 1.10, "voidfang-kirin": 1.25}  # kirin 1.25: the hoofed redraw (kirin-run-2) is drawn smaller
CUT = {m: {0: 0, 1: -1, 3: None} for m in SHORT}          # None = CUT_ABOVE px above the seat row; 0 = the whole cell is drawn over the rider;
# -1 = the whole cell is drawn behind the rider (up row, user 06/12: "hướng trên thì cho phép hiện nhân vật ngồi trên con thú hết, không cắt đôi nữa")
# (down row, user 06/12: everything above the seat there is the head / mane / crest, which is in FRONT of the rider; a cut sliced the mane in two)
CUT_ABOVE, CLIP_BELOW = 12, 12   # the front part starts above the seat and the rider is clipped below it, so the mask's straight edge (long hair, skirts)
                                 # is always under the mount's front part, never in view
IDLE = {m: {0: 0, 1: 0, 3: 0} for m in SHORT}
IDLE["moonblossom-stag"][3] = 2      # right row frame 0 is mid-leap; frame 2 has the hooves down

_spec = importlib.util.spec_from_file_location("rosoft", f"{ROOT}/Tools/build-ro-soft-monsters.py")
rs = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(rs)
mm = rs.mm


def latest(mount):
    paths = glob.glob(f"{SRC}/{mount}/{SHORT[mount]}-run-chatgpt-*.png")
    if not paths:
        raise SystemExit(f"no source {SHORT[mount]}-run-chatgpt-N.png in {SRC}/{mount}")
    return max(paths, key=lambda p: int(re.findall(r"-(\d+)\.png$", p)[0]))


META_TEMPLATE = f"{ROOT}/Assets/Resources/Sprites/monsters/taurus/tauAmberSporeling/tauAmberSporeling.png.meta"


def write_meta(png):
    """Texture .meta like the monster sheets (nPOTScale 0: the 1792 sheet must not be scaled to a power of two, or the cells shift); kept if present."""
    import uuid
    if os.path.exists(png + ".meta"):
        return
    txt = open(META_TEMPLATE, encoding="utf-8").read()
    txt = re.sub(r"guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, txt, count=1)
    open(png + ".meta", "w", encoding="utf-8").write(txt)


def bob(canvases, row):
    """Vertical shift (px, + = down) of each frame's upper body vs frame 0: best match of the alpha row profile above the body's middle."""
    prof = [c[..., 3].sum(1) for c in canvases[row * 4:row * 4 + 4]]
    ys = np.nonzero(prof[0] > 1)[0]
    top, mid = int(ys.min()), int((ys.min() + ys.max()) / 2)
    ref = prof[0][top:mid]
    out = []
    for p in prof:
        best = min(range(-24, 25), key=lambda d: float(np.abs(p[top + d:mid + d] - ref).sum()))
        out.append(best)
    return out


def build(mount):
    frames = rs.frames_4x3(latest(mount))          # 16 frames, game rows down, up, left (mirrored), right
    s = min(1.0, min(min((CELL - 2 * MARGIN) / f["w"], (FEET - MARGIN) / f["h"]) for f in frames))
    canv = mm.place(frames, s, CELL, FEET)
    os.makedirs(f"{OUT}/{mount}", exist_ok=True); os.makedirs(DATA, exist_ok=True)
    mm.to_image(mm.sheet_from(canv, CELL)).save(f"{OUT}/{mount}/run.png")
    write_meta(f"{OUT}/{mount}/run.png")
    seat, rows = SEAT[mount], []
    for r in range(4):
        src = 3 if r == 2 else r
        sx, sy = seat[src]
        if r == 2:
            sx = CELL - sx
        b = bob(canv, r)
        cut = CUT[mount][src] if CUT[mount][src] is not None else sy - CUT_ABOVE
        rows.append({"seatX": [sx] * 4, "seatY": [sy + d for d in b], "cut": cut, "clipBelow": CLIP_BELOW, "bob": b, "idle": IDLE[mount][src]})
    seat_px = FEET - SCALE_SEAT_Y[mount]
    units_per_px = SEAT_H[mount] * SCALE_MUL[mount] * HERO_UNITS / seat_px
    js = {"note": "Tools/build-mount-sheets.py; rows down, up, left, right; seat = rider crotch (cell px, y down) per frame; cut = rows below are drawn over the rider",
          "sheet": f"Sprites/mounts/{mount}/run", "cell": CELL, "feet": FEET, "unitsPerPx": round(units_per_px, 5), "rows": rows}
    json.dump(js, open(f"{DATA}/{mount}.json", "w"), indent=1)
    print(f"{mount}: scale {s:.3f}, unitsPerPx {units_per_px:.4f}, bob " + " ".join(str(r['bob']) for r in rows))


def rider(cls, d8, res):
    """The class's idle frame (layered, head on its neck anchor) as the game composes it: (rgba array, crotch row, bodyPx, feetY)."""
    spec = importlib.util.spec_from_file_location("v6fm", f"{ROOT}/Tools/v6_face_measure.py")
    fm = importlib.util.module_from_spec(spec); spec.loader.exec_module(fm)
    full = fm.compose(res, cls, d8)[0]
    body = json.load(open(f"{res}/Data/classes/{cls}/test-skins/trickster-baked/body.json"))
    return full, body["bodyPx"], body["feetY"]


CROTCH_B = 0.52            # V6.2: crotch at 0.52 B below the chin, B = 240 px, sole 497 -> row 382 of the hero cell
CROTCH_ROW = 497 - 240 * (1 - CROTCH_B)


def check(mount, cls="warrior", res=f"{ROOT}/../temp/zu-copy/Assets/Resources"):
    js = json.load(open(f"{DATA}/{mount}.json"))
    sheet = Image.open(f"{OUT}/{mount}/run.png").convert("RGBA")
    pad = 8
    W, H = 4 * (CELL + pad) + pad, 4 * (CELL + 120 + pad) + pad
    board = Image.new("RGBA", (W, H), (168, 206, 120, 255))
    d = ImageDraw.Draw(board)
    d8_of_row = {0: 0, 1: 4, 2: 6, 3: 2}
    for r in range(4):
        full, body_px, feet_y = rider(cls, d8_of_row[r], res)
        k = (HERO_UNITS / body_px) / js["unitsPerPx"]          # hero px -> mount px
        hero = Image.fromarray(full).resize((round(full.shape[1] * k), round(full.shape[0] * k)), Image.LANCZOS)
        crotch = CROTCH_ROW * k
        clip = js["rows"][r]["clipBelow"]
        hero = hero.crop((0, 0, hero.width, int(crotch + clip)))  # mask: nothing below the hips (+ clipBelow, hidden by the front part)
        row = js["rows"][r]
        for c in range(4):
            x0, y0 = pad + c * (CELL + pad), pad + r * (CELL + 120 + pad) + 120
            cell = sheet.crop((c * CELL, r * CELL, (c + 1) * CELL, (r + 1) * CELL))
            cut = row["cut"] + row["bob"][c] if row["cut"] > 0 else (CELL if row["cut"] < 0 else 0)
            back, front = cell.copy(), cell.copy()
            back.paste((0, 0, 0, 0), (0, cut, CELL, CELL)); front.paste((0, 0, 0, 0), (0, 0, CELL, cut))
            board.alpha_composite(back, (x0, y0))
            hx = x0 + row["seatX"][c] - hero.width // 2
            hy = y0 + row["seatY"][c] + clip - hero.height
            board.alpha_composite(hero, (int(hx), int(hy)))
            board.alpha_composite(front, (x0, y0))
            d.line([(x0, y0 + js["feet"]), (x0 + CELL, y0 + js["feet"])], fill=(200, 60, 50, 255))
            d.ellipse([x0 + row["seatX"][c] - 3, y0 + row["seatY"][c] - 3, x0 + row["seatX"][c] + 3, y0 + row["seatY"][c] + 3], outline=(0, 0, 255, 255))
    os.makedirs(f"{SRC}/{mount}/check", exist_ok=True)
    out = f"{SRC}/{mount}/check/{mount}-rider-{cls}.png"
    board.convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    cmd, which = sys.argv[1], sys.argv[2]
    mounts = list(SHORT) if which == "all" else [which]
    for m in mounts:
        if cmd == "build":
            if glob.glob(f"{SRC}/{m}/{SHORT[m]}-run-chatgpt-*.png"):
                build(m)
        else:
            check(m, *(sys.argv[3:4] or ["warrior"]))
