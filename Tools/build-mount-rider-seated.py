"""Seated rider body for the mounts (05/12/2026, user: "ủa bạn dùng sprite đứng à, làm sprite ngồi cong chân trên pet chứ").

ChatGPT EDITS the class's approved idle (4 figures: down, right, up, left, head included, on #FF00FF) into a riding pose: everything above the
belt kept, legs bent straddling a saddle. The game body stays HEADLESS with the shared head layer, so:
  rows above CUT (cell px, the belt)  = the approved idle headless body, pixel for pixel (neck, collar, head anchor = idle: no new neck)
  rows from CUT down                   = the ChatGPT seated legs, registered onto the idle by the upper body (scale + shift search)
  back view (up): from the newest rider-<cls>-seated-up-chatgpt-N.png when there is one (06/12 straddle pose, see latest())
Writes (trickster-baked skin of the class):
  Sprites/classes/<cls>/body/trickster-baked/ride.png         8 Dir8 rows x 1 frame (406 x 510 cells); diagonals copy the nearest side / front row
  Sprites/classes/<cls>/body/trickster-baked/collar/ride.png  = collar/idle.png
  Data/classes/<cls>/test-skins/trickster-baked/body.json     anims += ride (1 frame), head[] += ride = idle anchors
  Data/mounts/riders/<cls>.json                               seat point (crotch, cell px) per Dir8 row
Check   Assets/ArtLibrary/mounts/rider-seated/<cls>/check/    figures as the game composes them + zoomed neck / chin strip vs idle

  python Tools/build-mount-rider-seated.py write <cls> [RES]     (RES default: D:/temp/zu-copy/Assets/Resources)
  python Tools/build-mount-rider-seated.py check <cls> [RES]
"""
import glob, importlib.util, json, os, re, sys, uuid
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC = f"{ROOT}/Assets/ArtLibrary/mounts/rider-seated"
CW, CH = 406, 510
FIG_DIRS = [0, 2, 4, 6]            # left-to-right figure order in the ChatGPT image -> Dir8 row
CUT = {}                           # belt bottom row in the idle cell (idle above, seated legs below); V6.2 waist 329 + belt -> 338 by default
CUT_DEFAULT = 338
BLEND = 4                          # rows of cross-fade under CUT
UP_SINK = 15                       # back view: the rider sits this many cell px deeper (crotch point raised): ChatGPT review 06/12 "hạ 20-25% chiều cao quần short"

_s = importlib.util.spec_from_file_location("fm", f"{ROOT}/Tools/v6_face_measure.py"); fm = importlib.util.module_from_spec(_s); _s.loader.exec_module(fm)
_m = importlib.util.spec_from_file_location("meadow", f"{ROOT}/Tools/build-meadow-monsters.py"); mm = importlib.util.module_from_spec(_m); _m.loader.exec_module(mm)


def latest(cls, up=False):
    """Newest ChatGPT source: -seated- (with head) or -seated-headless- (body only). up=True: the newest -seated-up- edit (only its 3rd figure, the
    back view, is used: user 06/12 approved a new back-view pose, thighs straddling a wide back, boots at the flanks; None when there is none)."""
    p = [q for q in glob.glob(f"{SRC}/{cls}/src/rider-{cls}-seated-*chatgpt-*.png") if ("-seated-up-" in os.path.basename(q)) == up]
    return max(p, key=lambda q: int(re.findall(r"-(\d+)\.png$", q)[0])) if p else None


def key_flat(path):
    """Key the flat #FF00FF / #00FF00 (read from the corners) by colour DISTANCE (not by magenta excess like the monster keyer: that eats pink / purple cloth, Assassin's pink coat
    tails came out tan). <= 70 from the key = background, 70-130 = soft edge with the key colour unmixed."""
    px = np.asarray(Image.open(path).convert("RGB"), dtype=np.float32) / 255.0
    corner = np.concatenate([px[:8, :8].reshape(-1, 3), px[:8, -8:].reshape(-1, 3)]).mean(0)
    key = np.array([0.0, 1.0, 0.0] if corner[1] > 0.6 and corner[0] < 0.4 else [1.0, 0.0, 1.0], np.float32)   # #00FF00 sources for pink art
    d = np.sqrt(((px - key) ** 2).sum(2)) * 255.0
    a = np.clip((d - 70.0) / 60.0, 0.0, 1.0)
    rgb = np.clip((px - (1.0 - a)[..., None] * key) / np.maximum(a, 1e-3)[..., None], 0.0, 1.0) * (a > 0)[..., None]
    return np.dstack([rgb, a]).astype(np.float32)


def figures(path):
    """The 4 figures (float RGBA crops + their x0, y0 in the source), left to right."""
    rgba = key_flat(path)
    a = rgba[..., 3] > 0.3
    xs = mm.valleys(a.sum(0), 4)
    out = []
    for i in range(4):
        sub = a[:, xs[i]:xs[i + 1]]
        ys, xx = np.nonzero(sub)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs[i] + xx.min(), xs[i] + xx.max() + 1
        out.append((rgba[y0:y1, x0:x1], x0, y0))
    return out


def solo_figure(path):
    """-up-solo- source: ONE back-view rider cut out by ChatGPT from the approved mounted concept (06/12: user rejected code-spread legs; the concept
    pose is used as drawn). Largest opaque blob's bounding box."""
    rgba = key_flat(path)
    a = rgba[..., 3] > 0.3
    ys, xs = np.nonzero(a)
    return rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1], xs.min(), ys.min()


def to_cell(fig, s, dx, dy):
    """Figure scaled by s and put into a 406 x 510 cell with its top-left at (dx, dy)."""
    small = mm.resize(fig, s)
    cell = np.zeros((CH, CW, 4), np.float32)
    h, w = small.shape[:2]
    x0, y0 = int(round(dx)), int(round(dy))
    sx0, sy0 = max(0, -x0), max(0, -y0)
    cx0, cy0 = max(0, x0), max(0, y0)
    cx1, cy1 = min(CW, x0 + w), min(CH, y0 + h)
    if cx1 > cx0 and cy1 > cy0:
        cell[cy0:cy1, cx0:cx1] = small[sy0:sy0 + cy1 - cy0, sx0:sx0 + cx1 - cx0]
    return cell


def register(fig, idle_full, cut, scales=np.arange(0.60, 0.76, 0.005)):
    """(s, dx, dy) putting the figure's upper body (above `cut`) on the idle's: best alpha IoU over a scale / shift search."""
    ref = idle_full[:cut, :, 3] > 128
    ys, xs = np.nonzero(ref)
    top, cx = ys.min(), (xs.min() + xs.max()) / 2
    best = (-1, None)
    fa = fig[..., 3] > 0.5
    fys, fxs = np.nonzero(fa)
    for s in scales:
        # first guess: same top, same centre of the upper half
        h = fig.shape[0] * s
        up = fa[: int(fa.shape[0] * 0.55)]
        uys, uxs = np.nonzero(up)
        fcx = (uxs.min() + uxs.max()) / 2 * s
        for ddy in range(-6, 7, 2):
            for ddx in range(-6, 7, 2):
                dx, dy = cx - fcx + ddx, top + ddy
                c = to_cell(fig, s, dx, dy)[:cut, :, 3] > 0.5
                iou = (c & ref).sum() / max(1, (c | ref).sum())
                if iou > best[0]:
                    best = (iou, (s, dx, dy))
    s, dx, dy = best[1]
    for ddy in (-1, 0, 1):                              # 1 px refine
        for ddx in (-1, 0, 1):
            c = to_cell(fig, s, dx + ddx, dy + ddy)[:cut, :, 3] > 0.5
            iou = (c & ref).sum() / max(1, (c | ref).sum())
            if iou > best[0]:
                best = (iou, (s, dx + ddx, dy + ddy))
    return best


def load(res, rel):
    return np.asarray(Image.open(f"{res}/{rel}").convert("RGBA")).astype(np.float32) / 255.0


def build_rows(cls, res):
    body_rel = f"Sprites/classes/{cls}/body/trickster-baked/"
    idle = load(res, body_rel + "idle.png")
    cut = CUT.get(cls, CUT_DEFAULT)
    src = latest(cls)
    headless = "-headless-" in os.path.basename(src)
    collar = load(res, body_rel + "collar/idle.png") if os.path.exists(f"{res}/{body_rel}collar/idle.png") else None
    rows, info = {}, {}
    figs = figures(src)
    up_src = latest(cls, up=True)
    solo = up_src is not None and "-solo-" in os.path.basename(up_src)
    if up_src:                                          # same frame as the approved source (ChatGPT edit of it): only the back-view figure is swapped
        figs[2] = solo_figure(up_src) if solo else figures(up_src)[2]
        print(f"{cls}: back view from {os.path.basename(up_src)}")
    for (fig, _, _), d in zip(figs, FIG_DIRS):
        if headless:   # the ChatGPT edit was made on the headless body + collar: register on that
            b = idle[d * CH:(d + 1) * CH]
            c = collar[d * CH:(d + 1) * CH] if collar is not None else np.zeros_like(b)
            a = c[..., 3:4] + b[..., 3:4] * (1 - c[..., 3:4])
            full = (np.concatenate([(c[..., :3] * c[..., 3:4] + b[..., :3] * b[..., 3:4] * (1 - c[..., 3:4])) / np.maximum(a, 1e-4), a], 2) * 255).astype(np.uint8)
        else:
            full = fm.compose(res, cls, d)[0]
        if d == 4 and solo:                             # rider cut out of a mounted concept: any scale, guess it from the head + shoulders width
            ra = full[:cut, :, 3] > 128; fa = fig[: int(fig.shape[0] * 0.45), :, 3] > 0.5
            s0 = np.ptp(np.nonzero(ra.any(0))[0]) / max(1, np.ptp(np.nonzero(fa.any(0))[0]))
            iou, (s, dx, dy) = register(fig, full, cut, np.arange(s0 * 0.85, s0 * 1.15, s0 * 0.005))
        else:
            iou, (s, dx, dy) = register(fig, full, cut)
        seated = to_cell(fig, s, dx, dy)
        base = idle[d * CH:(d + 1) * CH].copy()
        out = base.copy()
        out[cut:] = seated[cut:]
        for k in range(BLEND):                          # soft hand-over just under the belt
            t = (k + 1) / (BLEND + 1)
            r = cut + k
            out[r] = base[r] * (1 - t) + seated[r] * t
        a = out[..., 3] > 0.5
        lows = np.nonzero(a.any(1))[0]
        rows[d] = out
        info[d] = {"iou": round(float(iou), 3), "scale": round(float(s), 3), "sole": int(lows.max())}
        print(f"{cls} dir {d}: upper-body IoU {iou:.3f}, scale {s:.3f}, shift ({dx:.0f}, {dy:.0f}), lowest row {lows.max()}")
    return rows, info


def seat_point(cell, d):
    """Crotch (cell px) of a seated body row: down / up = the bottom of the shorts between the legs on the centre column band;
    sides = the lowest opaque row of the seat under the hips (the column band where the torso is, behind the thigh)."""
    a = cell[..., 3] > 0.5
    ys, xs = np.nonzero(a)
    cx = int(np.median(xs[(ys > 250) & (ys < 330)]))
    band = a[:, cx - 6:cx + 7]
    if d in (0, 4):
        col = band.any(1)
        y = 340
        while y < CH - 1 and col[y]:
            y += 1                                      # first gap under the shorts between the legs
        return cx, y
    rows = np.nonzero(band.any(1))[0]
    return cx, int(rows[rows < 470].max()) if (rows < 470).any() else 400


def write(cls, res):
    rows, info = build_rows(cls, res)
    body_rel = f"Sprites/classes/{cls}/body/trickster-baked/"
    sheet = np.zeros((8 * CH, CW, 4), np.float32)
    near = {0: 0, 1: 2, 2: 2, 3: 2, 4: 4, 5: 6, 6: 6, 7: 6}   # diagonals are never drawn while riding (4-direction mounts); copy the side rows
    for d8 in range(8):
        sheet[d8 * CH:(d8 + 1) * CH] = rows[near[d8]]
    out = f"{res}/{body_rel}ride.png"
    Image.fromarray(np.round(sheet * 255).astype(np.uint8), "RGBA").save(out)
    for p, src in ((out, f"{res}/{body_rel}idle.png"), (f"{res}/{body_rel}collar/ride.png", f"{res}/{body_rel}collar/idle.png")):
        if p.endswith("collar/ride.png"):
            Image.open(src).save(p)
        if not os.path.exists(p + ".meta"):
            txt = open(src + ".meta", encoding="utf-8").read()
            open(p + ".meta", "w", encoding="utf-8").write(re.sub(r"guid: [0-9a-f]{32}", "guid: " + uuid.uuid4().hex, txt, count=1))
    bj = f"{res}/Data/classes/{cls}/test-skins/trickster-baked/body.json"
    b = json.load(open(bj, encoding="utf-8"))
    b["anims"] = [a for a in b["anims"] if a["name"] != "ride"] + [{"name": "ride", "frames": 1}]
    b["head"] = [h for h in b["head"] if h["anim"] != "ride"] + [dict(h, anim="ride") for h in b["head"] if h["anim"] == "idle"]
    json.dump(b, open(bj, "w", encoding="utf-8"), indent=1)
    front = {d: seat_point(rows[d], d) for d in (0, 4)}
    if latest(cls, up=True):
        front[4] = (front[4][0], front[4][1] - UP_SINK)
    # sides: the thigh hides the crotch, so the seat height is the front / back one (the upper body is the idle's in every row) on the torso's centre
    y_side = int(round((front[0][1] + seat_point(rows[4], 4)[1]) / 2))
    side = {d: (seat_point(rows[d], d)[0], y_side) for d in (2, 6)}
    seats = [list({**front, **side}[near[d8]]) for d8 in range(8)]
    os.makedirs(f"{res}/Data/mounts/riders", exist_ok=True)
    json.dump({"note": "Tools/build-mount-rider-seated.py: crotch (cell px, y down) of the seated body per Dir8 row; the game puts it on the mount's seat",
               "cellW": CW, "cellH": CH, "feetY": b["feetY"], "seats": [{"x": int(x), "y": int(y)} for x, y in seats], "fit": info},
              open(f"{res}/Data/mounts/riders/{cls}.json", "w", encoding="utf-8"), indent=1)
    print("seats", seats)


def check(cls, res):
    """Composite as the game does (headless seated body + head on the idle anchor + collar) next to idle, + a 3x neck strip."""
    os.makedirs(f"{SRC}/{cls}/check", exist_ok=True)
    seats = [(p["x"], p["y"]) for p in json.load(open(f"{res}/Data/mounts/riders/{cls}.json"))["seats"]]
    tiles, strip = [], []
    for d in FIG_DIRS:
        idle = fm.compose(res, cls, d)[0]
        body_rel = f"Sprites/classes/{cls}/body/trickster-baked/"
        ride_body = np.asarray(Image.open(f"{res}/{body_rel}ride.png").convert("RGBA"))[d * CH:(d + 1) * CH]
        # compose: idle composite with its body rows swapped for the ride body (same head anchor + collar as idle)
        idle_body = np.asarray(Image.open(f"{res}/{body_rel}idle.png").convert("RGBA"))[d * CH:(d + 1) * CH]
        head_only = fm.compose(res, cls, d)[1]
        can = Image.new("RGBA", (CW, CH), (150, 200, 120, 255))
        can.alpha_composite(Image.fromarray(ride_body))
        can.alpha_composite(Image.fromarray(head_only))
        col = np.asarray(Image.open(f"{res}/{body_rel}collar/ride.png").convert("RGBA"))[d * CH:(d + 1) * CH]
        can.alpha_composite(Image.fromarray(col))
        ref = Image.new("RGBA", (CW, CH), (150, 200, 120, 255)); ref.alpha_composite(Image.fromarray(idle))
        dr = ImageDraw.Draw(can); sx, sy = seats[d]; dr.ellipse([sx - 4, sy - 4, sx + 4, sy + 4], outline=(0, 0, 255, 255))
        tiles += [ref.convert("RGB"), can.convert("RGB")]
        box = (110, 190, 300, 330)   # chin / nape / collar
        strip += [ref.crop(box).resize((570, 420), Image.NEAREST), can.crop(box).resize((570, 420), Image.NEAREST)]
    w = Image.new("RGB", (CW * len(tiles), CH)); [w.paste(t, (i * CW, 0)) for i, t in enumerate(tiles)]
    w.save(f"{SRC}/{cls}/check/{cls}-ride-vs-idle.png")
    z = Image.new("RGB", (570 * len(strip), 420)); [z.paste(t, (i * 570, 0)) for i, t in enumerate(strip)]
    z.save(f"{SRC}/{cls}/check/{cls}-ride-neck-zoom3x.png")
    print(f"{SRC}/{cls}/check/{cls}-ride-vs-idle.png")


if __name__ == "__main__":
    cmd, cls = sys.argv[1], sys.argv[2]
    res = sys.argv[3] if len(sys.argv) > 3 else "D:/temp/zu-copy/Assets/Resources"
    write(cls, res) if cmd == "write" else check(cls, res)
