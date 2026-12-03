"""Warrior V6.4 walk (03/12/2026, user: "khi đi cây kiếm lắc lên lắc xuống kì vậy, khi đi tay phải đánh tới lui ... lấy cái hình mẫu ở
nhánh unity kêu nó vẽ tay chân chuyển động theo nhưng giữ nguyên nhân vật hiện tại"): proofs composed from the INSTALLED skin exactly in
the HeroLayeredView order (sword / shield behind, body, sword front, shield front, hand, shield overHand, head + iris, collar).

usage (WARRIOR_RES = <build copy>/Assets/Resources, default D:/temp/zu-copy/Assets/Resources):
  python Tools/warrior-v64-walk-proof.py refs OUT_DIR        idle WITHOUT weapons, 8 dirs, 2x (ChatGPT reference "as the game draws it")
  python Tools/warrior-v64-walk-proof.py game OUT.png        8 dirs x (idle + 8 walk frames) with sword + shield
  python Tools/warrior-v64-walk-proof.py neck OUT.png        chin / nape / collar 3x, fixed window on the idle head anchor, no weapons
  python Tools/warrior-v64-walk-proof.py gif OUT_DIR         one GIF per dir at the game frame time (WalkCycleMs 640 / 8 = 80 ms)
  python Tools/warrior-v64-walk-proof.py fists OUT.png       walk frames with the sword grip (red) / shield grip (blue) marked
  python Tools/warrior-v64-walk-proof.py grid DIR OUT.png    hand area of the 8 installed walk cells, 2x, 20 px grid (read V64_FIST_FIX)
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import baked_hair_dye as dye  # noqa: E402

RES = os.environ.get("WARRIOR_RES", "D:/temp/zu-copy/Assets/Resources")
SKIN = "Data/classes/warrior/test-skins/trickster-baked/"
BG = (214, 196, 160, 255)
DIRS = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
FRAME_MS = 80


def _json(rel):
    with open(os.path.join(RES, rel), encoding="utf-8") as fh:
        return json.load(fh)


_png_cache = {}


def _png(rel):
    if rel not in _png_cache:
        _png_cache[rel] = np.array(Image.open(os.path.join(RES, rel + ".png")).convert("RGBA"))
    return _png_cache[rel]


B = _json(SKIN + "body.json")
C = _json(SKIN + "class.json")
CW, CH = B["cellW"], B["cellH"]
N_OF = {a["name"]: a["frames"] for a in B["anims"]}


def cell(sheet, d, f):
    return sheet[d * CH:(d + 1) * CH, f * CW:(f + 1) * CW]


def strip_cell(a, d):
    return a[:, d * CW:(d + 1) * CW] if a.shape[1] >= 8 * CW else a[d * CH:(d + 1) * CH]


def place(canvas, art, gx, gy, x, y, angle, flip):
    """Item art with its grip on (x, y), rotated clockwise from upright (as HeroLayeredView; same as female_baked_write.place)."""
    im = Image.fromarray(art[:, ::-1] if flip else art)
    if flip:
        gx = art.shape[1] - gx
    pad = int(np.hypot(*art.shape[:2])) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2))
    big.alpha_composite(im, (int(round(pad - gx)), int(round(pad - gy))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    tmp = Image.new("RGBA", canvas.size)
    tmp.paste(big, (int(round(x - pad)), int(round(y - pad))))
    canvas.alpha_composite(tmp)


def weapon_entry(part, view, item=0):
    for w in C["weapons"]:
        if w["part"] == part and w.get("view", 0) == view and w.get("item", 0) == item:
            return w
    return next(w for w in C["weapons"] if w["part"] == part and w.get("view", 0) == view)


def compose(anim, d, f, weapons=True, style=0):
    sheets = B["sheets"]
    body = cell(_png(sheets + anim), d, f)
    hand = cell(_png(sheets + "hand/" + anim), d, f) if os.path.exists(os.path.join(RES, sheets + "hand/" + anim + ".png")) else None
    collar = cell(_png(sheets + "collar/" + anim), d, f)
    hd = next(h for h in C["hair"] if h["style"] == style)
    he = next(h for h in B["head"] if h["anim"] == anim and h["dir"] == d and h["f"] == f)
    ox, oy = int(round(he["x"] - hd["ax"])), int(round(he["y"] - hd["ay"]))
    sh = lambda a: np.roll(np.roll(a, oy, 0), ox, 1)
    grips = [g for g in C["grips"] if g["anim"] == anim and g["dir"] == d and g["f"] == f] if weapons else []
    cv = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
    sw = next((g for g in grips if g["part"] == "weapon"), None)
    shd = next((g for g in grips if g["part"] == "offhand"), None)

    def put(g):
        w = weapon_entry(g["part"], g.get("view", 0))
        place(cv, _png(w["sheet"]), w["gx"], w["gy"], g["x"], g["y"], g["angle"], g.get("flip", False))

    over = shd is not None and weapon_entry("offhand", shd.get("view", 0)).get("overHand", False)
    over = over and not (sw is not None and sw.get("overShield") and not sw["behind"])
    for g in (sw, shd):
        if g is not None and g["behind"]:
            put(g)
    cv.alpha_composite(Image.fromarray(body))
    front = [g for g in (sw, shd) if g is not None and not g["behind"] and not (g is shd and over)]
    if sw is not None and sw.get("overShield"):
        front = front[::-1]
    for g in front:
        put(g)
    if hand is not None and weapons:
        cv.alpha_composite(Image.fromarray(hand))
    if shd is not None and not shd["behind"] and over:
        put(shd)
    tones = dye.ramp_tones(C["hairRamp"])
    cv.alpha_composite(Image.fromarray(dye.recolour(sh(strip_cell(_png(hd["sheet"]), d)), sh(strip_cell(_png(hd["mask"]), d)), tones)))
    fe = next((e for e in C.get("face", []) if e.get("forHair") == style), None)
    if fe:
        cv.alpha_composite(Image.fromarray(dye.recolour(sh(strip_cell(_png(fe["sheet"]), d)), sh(strip_cell(_png(fe["mask"]), d)),
                                                        dye.ramp_tones(fe["eyeRamp"]))))
    cv.alpha_composite(Image.fromarray(collar))
    return cv


def on_bg(im):
    t = Image.new("RGBA", im.size, BG)
    t.alpha_composite(im)
    return t.convert("RGB")


def refs(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    for d in range(8):
        im = compose("idle", d, 0, weapons=False)
        a = np.array(im)[..., 3] > 0
        ys, xs = np.nonzero(a)
        box = (max(0, xs.min() - 30), max(0, ys.min() - 20), min(CW, xs.max() + 30), min(CH, ys.max() + 14))
        bg = Image.new("RGBA", im.size, (0, 255, 0, 255))
        bg.alpha_composite(im)
        c = bg.crop(box).convert("RGB")
        c = c.resize((c.width * 2, c.height * 2), Image.NEAREST)
        p = os.path.join(out_dir, "warrior-idle-noweapon-d%d-%s-x2.png" % (d, DIRS[d]))
        c.save(p)
        print(p)


def game(out):
    Y0, Y1 = 50, CH
    s = Image.new("RGB", (CW * 9, (Y1 - Y0) * 8), BG[:3])
    dr = ImageDraw.Draw(s)
    for d in range(8):
        s.paste(on_bg(compose("idle", d, 0)).crop((0, Y0, CW, Y1)), (0, d * (Y1 - Y0)))
        for f in range(N_OF["walk"]):
            s.paste(on_bg(compose("walk", d, f)).crop((0, Y0, CW, Y1)), ((f + 1) * CW, d * (Y1 - Y0)))
        dr.text((6, d * (Y1 - Y0) + 6), "d%d %s  idle | walk f0..f7" % (d, DIRS[d]), fill=(0, 0, 0))
    s = s.resize((s.width // 2, s.height // 2), Image.LANCZOS)
    s.save(out)
    print(out)


def neck(out, z=3):
    """Window 150 x 90 around the idle head anchor of each dir (fixed for all frames): idle | f0..f7."""
    ww, wh = 150, 90
    s = Image.new("RGB", (ww * 9 * z, (wh + 6) * 8 * z), (255, 255, 255))
    dr = ImageDraw.Draw(s)
    for d in range(8):
        ih = next(h for h in B["head"] if h["anim"] == "idle" and h["dir"] == d)
        X, Y = int(ih["x"]), int(ih["y"])
        box = (X - ww // 2, Y - 45, X + ww // 2, Y + 45)
        cells = [compose("idle", d, 0, weapons=False)] + [compose("walk", d, f, weapons=False) for f in range(N_OF["walk"])]
        for i, im in enumerate(cells):
            c = on_bg(im).crop(box).resize((ww * z, wh * z), Image.NEAREST)
            s.paste(c, (i * ww * z, d * (wh + 6) * z))
        y = d * (wh + 6) * z
        for k in range(0, wh, 10):  # 10 px ticks, red = idle anchor row
            dr.line([(0, y + k * z), (10, y + k * z)], fill=(255, 0, 0) if k == 40 else (0, 0, 0))
        dr.line([(0, y + 45 * z), (ww * 9 * z, y + 45 * z)], fill=(255, 0, 0))
        dr.text((14, y + 4), "d%d %s idle | f0..f7" % (d, DIRS[d]), fill=(255, 0, 0))
    s.save(out)
    print(out)


def gifs(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    for d in range(8):
        fr = [on_bg(compose("walk", d, f)).crop((40, 60, CW - 40, CH)) for f in range(N_OF["walk"])]
        fr = [f.resize((f.width // 2, f.height // 2), Image.LANCZOS) for f in fr]
        p = os.path.join(out_dir, "warrior-walk-d%d-%s.gif" % (d, DIRS[d]))
        fr[0].save(p, save_all=True, append_images=fr[1:], duration=FRAME_MS, loop=0)
        print(p)


def fists(out):
    Y0, Y1 = 150, CH
    s = Image.new("RGB", (CW * 8, (Y1 - Y0) * 8), BG[:3])
    for d in range(8):
        for f in range(N_OF["walk"]):
            im = on_bg(compose("walk", d, f, weapons=False))
            dr = ImageDraw.Draw(im)
            for g in C["grips"]:
                if g["anim"] == "walk" and g["dir"] == d and g["f"] == f:
                    col = (255, 0, 0) if g["part"] == "weapon" else (0, 60, 255)
                    dr.ellipse([g["x"] - 5, g["y"] - 5, g["x"] + 5, g["y"] + 5], outline=col, width=3)
            s.paste(im.crop((0, Y0, CW, Y1)), (f * CW, d * (Y1 - Y0)))
    s = s.resize((s.width // 2, s.height // 2), Image.LANCZOS)
    s.save(out)
    print(out)


def grid(out, d, X0=100, X1=320, Y0=300, Y1=420, z=2):
    """Installed walk body cells of dir d (hand area) at 2x with a 20 px grid labelled in GAME px: read the fists for V64_FIST_FIX
    (Tools/build-warrior-v6-layered-skin.py)."""
    sh = Image.fromarray(_png(B["sheets"] + "walk"))
    w, h = (X1 - X0) * z, (Y1 - Y0) * z
    s = Image.new("RGB", (w * 4, h * 2), (255, 255, 255))
    for f in range(8):
        c = sh.crop((f * CW + X0, d * CH + Y0, f * CW + X1, d * CH + Y1))
        im = on_bg(c).resize((w, h), Image.NEAREST)
        dr = ImageDraw.Draw(im)
        for x in range(X0 - X0 % 20 + 20, X1, 20):
            dr.line([((x - X0) * z, 0), ((x - X0) * z, h)], fill=(0, 0, 255) if x % 100 == 0 else (120, 120, 255))
            if x % 40 == 0:
                dr.text(((x - X0) * z + 2, 2), str(x), fill=(0, 0, 160))
        for y in range(Y0 - Y0 % 20 + 20, Y1, 20):
            dr.line([(0, (y - Y0) * z), (w, (y - Y0) * z)], fill=(255, 0, 0) if y % 100 == 0 else (255, 140, 140))
            dr.text((2, (y - Y0) * z + 2), str(y), fill=(160, 0, 0))
        dr.text((w - 30, 2), "f%d" % f, fill=(0, 0, 0))
        s.paste(im, ((f % 4) * w, (f // 4) * h))
    s.save(out)
    print(out)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    fn = {"refs": refs, "game": game, "neck": neck, "gif": gifs, "fists": fists}.get(cmd)
    if cmd == "grid":
        grid(sys.argv[3], int(sys.argv[2]))
    elif fn is None:
        print(__doc__)
    else:
        fn(sys.argv[2])
