"""Mechanic / Archer V6.4 walk (03/12/2026): cells composed from an INSTALLED skin the way the game draws them (no Unity needed).

User: "mày lấy cái hình mẫu ở nhánh unity kêu nó vẽ tay chân chuyển động theo nhưng giữ nguyên nhân vật hiện tại". Used for the
ChatGPT references (idle without weapon) and for every proof of the new walk (strips, neck strips, GIF).

Layer order (HeroLayeredView): weapon behind < body < weapon front < hand < head (hair dyed with hairRamp) < iris < collar.

usage: python Tools/male-v64-walk-compose.py refs <class> OUT_DIR          idle per dir WITHOUT weapon, 2x, sand bg (ChatGPT ref)
       python Tools/male-v64-walk-compose.py strip <class> <anim> OUT.png   8 dirs x frames, idle first column, with weapon
       python Tools/male-v64-walk-compose.py gif <class> OUT_DIR            walk GIF per dir at game timing (WalkCycleMs / frames)
env MALE_RES = <copy>/Assets/Resources (default D:/temp/zu-copy/Assets/Resources)
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import baked_hair_dye as HD  # noqa: E402

RES = os.environ.get("MALE_RES", "D:/temp/zu-copy/Assets/Resources")
NAMES = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
OWN_HAIR = {"mechanic": "Goggles", "archer": "Messy"}
BG = (214, 196, 160, 255)
_cache = {}


def _img(rel):
    if rel not in _cache:
        p = os.path.join(RES, rel + ".png")
        _cache[rel] = np.array(Image.open(p).convert("RGBA")) if os.path.exists(p) else None
    return _cache[rel]


def skin(cls):
    d = os.path.join(RES, "Data/classes/%s/test-skins/trickster-baked/" % cls)
    return json.load(open(d + "body.json", encoding="utf-8")), json.load(open(d + "class.json", encoding="utf-8"))


def place_art(canvas, art, grip, x, y, angle):
    """As build-male-v62-skins.place_art (art rotated by angle around its grip, grip on (x, y))."""
    import math
    a = Image.fromarray(art)
    pad = int(math.hypot(a.width, a.height)) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2), (0, 0, 0, 0))
    big.paste(a, (int(round(pad - grip[0])), int(round(pad - grip[1]))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    tmp = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    tmp.paste(big, (int(round(x - pad)), int(round(y - pad))), big)
    return tmp


def cell(cls, anim, d, f, weapon=True, B=None, C=None):
    if B is None:
        B, C = skin(cls)
    cw, ch = B["cellW"], B["cellH"]
    sl = (slice(d * ch, (d + 1) * ch), slice(f * cw, (f + 1) * cw))
    body = _img(B["sheets"] + anim)[sl]
    canvas = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    gl = [g for g in C["grips"] if g["anim"] == anim and g["dir"] == d and g["f"] == f] if weapon else []
    hs = _img(B["sheets"] + "hand/" + anim)
    hand = None if hs is None else hs[sl]
    placed = []
    for g in gl:  # Mechanic cannon = part "weapon", Archer bow = its own part (left hand)
        w = next(w for w in C["weapons"] if w["part"] == g["part"] and w.get("view", 0) == g.get("view", 0))
        art = _img(w["sheet"])
        if g.get("flip"):
            art, grip = art[:, ::-1].copy(), (art.shape[1] - w["gx"], w["gy"])
        else:
            grip = (w["gx"], w["gy"])
        placed.append((place_art(canvas, art, grip, g["x"], g["y"], g["angle"]), g["behind"]))
    for wl, beh in placed:
        if beh:
            canvas.alpha_composite(wl)
    canvas.alpha_composite(Image.fromarray(body))
    for wl, beh in placed:
        if not beh:
            canvas.alpha_composite(wl)
    if any(not b for _, b in placed) and hand is not None:
        canvas.alpha_composite(Image.fromarray(hand))
    h = next(h for h in B["head"] if h["anim"] == anim and h["dir"] == d and h["f"] == f)
    hair = next(x for x in C["hair"] if x.get("name") == OWN_HAIR[cls])
    dx, dy = int(round(h["x"] - hair["ax"])), int(round(h["y"] - hair["ay"]))
    hc = hair["cellW"]
    head = _img(hair["sheet"])[:, d * hc:(d + 1) * hc]
    head = HD.recolour(head, _img(hair["mask"])[:, d * hc:(d + 1) * hc], HD.ramp_tones(C["hairRamp"]))
    layers = [head]
    face = next((x for x in C.get("face", []) if x.get("forHair", 0) == hair["style"]), None)
    if face and _img(face["sheet"]) is not None:
        layers.append(HD.recolour(_img(face["sheet"])[:, d * hc:(d + 1) * hc], _img(face["mask"])[:, d * hc:(d + 1) * hc],
                                  HD.ramp_tones(face["eyeRamp"])))
    for lay in layers:
        canvas.alpha_composite(Image.fromarray(lay), (0, 0)) if (dx, dy) == (0, 0) else canvas.alpha_composite(
            _shift(Image.fromarray(lay), dx, dy))
    col = _img(B["sheets"] + "collar/" + anim)
    if col is not None:
        canvas.alpha_composite(Image.fromarray(col[sl]))
    return canvas


def _shift(im, dx, dy):
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    out.paste(im, (dx, dy), im)
    return out


def refs(cls, out):
    os.makedirs(out, exist_ok=True)
    for d in range(8):
        im = Image.new("RGBA", (406, 510), BG)
        im.alpha_composite(cell(cls, "idle", d, 0, weapon=False))
        im = im.crop((0, 60, 406, 505)).convert("RGB")
        im.resize((im.width * 2, im.height * 2), Image.NEAREST).save(
            os.path.join(out, "%s-idle-noweapon-d%d-%s-x2.png" % (cls, d, NAMES[d])))
    print("ok", out)


def strip(cls, anim, out, z=0.5):
    B, C = skin(cls)
    n = {a["name"]: a["frames"] for a in B["anims"]}[anim]
    cw, ch = int(406 * z), int(450 * z)
    img = Image.new("RGBA", (cw * (n + 1), (ch + 14) * 8), BG)
    dr = ImageDraw.Draw(img)
    for d in range(8):
        y = d * (ch + 14)
        dr.text((3, y), "%s %s d%d %s: idle | f0..f%d" % (cls, anim, d, NAMES[d], n - 1), fill=(0, 0, 0, 255))
        for i, (a, f) in enumerate([("idle", 0)] + [(anim, f) for f in range(n)]):
            c = cell(cls, a, d, f, True, B, C).crop((0, 50, 406, 500)).resize((cw, ch), Image.LANCZOS)
            img.alpha_composite(c, (i * cw, y + 14))
            dr.line([(i * cw, y + 14 + int(447 * z)), ((i + 1) * cw, y + 14 + int(447 * z))], fill=(90, 60, 30, 255))
    img.convert("RGB").save(out)
    print("wrote", out)


def gif(cls, out, cycle_ms=560):
    B, C = skin(cls)
    n = {a["name"]: a["frames"] for a in B["anims"]}["walk"]
    os.makedirs(out, exist_ok=True)
    for d in range(8):
        frames = []
        for f in range(n):
            im = Image.new("RGBA", (406, 450), BG)
            im.alpha_composite(cell(cls, "walk", d, f, True, B, C).crop((0, 50, 406, 500)))
            frames.append(im.convert("RGB").resize((203, 225), Image.LANCZOS))
        p = os.path.join(out, "%s-walk-d%d-%s.gif" % (cls, d, NAMES[d]))
        frames[0].save(p, save_all=True, append_images=frames[1:], duration=cycle_ms // n, loop=0)
    print("ok", out)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "refs":
        refs(sys.argv[2], sys.argv[3])
    elif cmd == "strip":
        strip(sys.argv[2], sys.argv[3], sys.argv[4])
    elif cmd == "gif":
        gif(sys.argv[2], sys.argv[3])
    else:
        print(__doc__)
