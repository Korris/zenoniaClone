"""Compose one layered Warrior frame exactly in HeroLayeredView order (greatsword test skin, 08/12/2026).

Order: weapon behind, body, weapon front, fist overlay (hand/), head (hair entry, dyed), iris plate, collar, weapon overHead.
Usage as module: compose(res, skin, anim, d, f, style=0, weapon=True) -> RGBA PIL image (cellW x cellH).
CLI: python Tools/warrior_greatsword_compose.py RES SKIN ANIM DIR OUT.png [frames] -> strip of frames (bg tan) at 1x.
"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image
import baked_hair_dye as dye

_cache = {}


def _png(res, rel):
    p = os.path.join(res, rel + ".png")
    if p not in _cache:
        _cache[p] = np.array(Image.open(p).convert("RGBA")) if os.path.exists(p) else None
    return _cache[p]


def _json(res, rel):
    with open(os.path.join(res, rel + ".json"), encoding="utf-8") as fh:
        return json.load(fh)


def place(canvas, art, gx, gy, x, y, angle, flip):
    """Item art with grip (gx, gy) on cell point (x, y), rotated `angle` deg clockwise from upright (HeroLayeredView.PlaceWeapon)."""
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


def compose(res, skin, anim, d, f, style=0, weapon=True, offhand=True, pad=0):
    """pad > 0: canvas grown by pad px on every side so a long blade is not clipped at the cell edge (the game never clips)."""
    base = "Data/classes/warrior/test-skins/%s/" % skin
    b, c = _json(res, base + "body"), _json(res, base + "class")
    cw, ch = b["cellW"], b["cellH"]
    cell = lambda a, col: None if a is None or a.shape[0] < (d + 1) * ch or a.shape[1] < (col + 1) * cw else a[d * ch:(d + 1) * ch, col * cw:(col + 1) * cw]
    sheets = b["sheets"]
    canvas = Image.new("RGBA", (cw + 2 * pad, ch + 2 * pad))
    grips = [g for g in c["grips"] if g.get("anim") == anim and g["dir"] == d and g["f"] == f]
    grips = [g for g in grips if (g["part"] != "weapon" or weapon) and (g["part"] != "offhand" or offhand)]

    def draw_grip(g):
        w = next((x for x in c["weapons"] if x["part"] == g["part"] and x["view"] == g.get("view", 0) and x.get("item", 0) == 0), None)
        if w is None:
            return
        place(canvas, _png(res, w["sheet"]), w["gx"], w["gy"], g["x"] + pad, g["y"] + pad, g["angle"], g.get("flip", False))

    for g in grips:
        if g["behind"]:
            draw_grip(g)
    body = cell(_png(res, sheets + anim), f)
    if body is not None:
        canvas.alpha_composite(Image.fromarray(body), (pad, pad))
    for g in grips:
        if not g["behind"] and not g.get("overHead"):
            draw_grip(g)
    hand = cell(_png(res, sheets + "hand/" + anim), f)
    if hand is not None:
        canvas.alpha_composite(Image.fromarray(hand), (pad, pad))
    hd = next(h for h in c["hair"] if h["style"] == style)
    he = next((h for h in b["head"] if h["anim"] == anim and h["dir"] == d and h["f"] == f), None)
    if he is not None and he.get("w", 1) != 0:  # w 0 = head painted into the body (HeroLayeredView scales the head to 0)
        ox, oy = int(round(he["x"] - hd["ax"])), int(round(he["y"] - hd["ay"]))
        row = [0, 1, 2, 3, 4, 3, 2, 1][d]
        strip = lambda rel: _png(res, rel)
        def head_cell(rel):
            a = strip(rel)
            n = a.shape[1] // cw
            col = d if n >= 8 else row
            return np.roll(np.roll(a[:ch, col * cw:(col + 1) * cw], oy, 0), ox, 1)
        tones = dye.ramp_tones(c["hairRamp"])
        canvas.alpha_composite(Image.fromarray(dye.recolour(head_cell(hd["sheet"]), head_cell(hd["mask"]), tones)), (pad, pad))
        fe = next((e for e in c.get("face", []) if e.get("forHair") == style), None)
        if fe:
            canvas.alpha_composite(Image.fromarray(dye.recolour(head_cell(fe["sheet"]), head_cell(fe["mask"]), dye.ramp_tones(fe["eyeRamp"]))), (pad, pad))
    col = cell(_png(res, sheets + "collar/" + anim), f)
    if col is not None:
        canvas.alpha_composite(Image.fromarray(col), (pad, pad))
    for g in grips:
        if not g["behind"] and g.get("overHead"):
            draw_grip(g)
    return canvas


if __name__ == "__main__":
    res, skin, anim, d, out = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4]), sys.argv[5]
    n = int(sys.argv[6]) if len(sys.argv) > 6 else 1
    cells = [compose(res, skin, anim, d, f) for f in range(n)]
    W, H = cells[0].size
    s = Image.new("RGBA", (W * n, H), (214, 196, 160, 255))
    for i, cimg in enumerate(cells):
        s.alpha_composite(cimg, (i * W, 0))
    s.convert("RGB").save(out)
    print(out)
