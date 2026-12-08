"""Check sheet of the 3D attack template: each mannequin frame (template render) with the GAME sword / shield drawn on the joint
read-out (joints.json of render-chibi-walk-8dir-layers.py ... anim=attack), 8 dirs x 8 frames, half size.

  python preview-attack-template-with-sword.py RENDER_DIR OUT.png [dirs]

Sword: the trickster-baked sword art (item 0) gripped on the RIGHT fist, angle = projected blade direction, behind the body when the
blade middle is farther from the camera than the chest; shield (view d + 1) on the LEFT fist, behind when the left fist is farther.
Reads the installed skin in the build copy (WARRIOR_RES, default D:/temp/zu-copy/Assets/Resources).
"""
import json
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

RES = os.environ.get("WARRIOR_RES", "D:/temp/zu-copy/Assets/Resources")
SKIN = "Data/classes/warrior/test-skins/trickster-baked/class.json"
BG = (214, 196, 160, 255)


def weapon(cj, part, view):
    w = next((w for w in cj["weapons"] if w["part"] == part and w.get("view", 0) == view and w.get("item", 0) == 0), None)
    w = w or next(w for w in cj["weapons"] if w["part"] == part and w.get("view", 0) == view)
    return Image.open(os.path.join(RES, w["sheet"] + ".png")).convert("RGBA"), w["gx"], w["gy"]


def place(canvas, art, gx, gy, x, y, angle):
    pad = int(math.hypot(*art.size)) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2))
    big.alpha_composite(art, (int(round(pad - gx)), int(round(pad - gy))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    tmp = Image.new("RGBA", canvas.size)
    tmp.paste(big, (int(round(x - pad)), int(round(y - pad))))
    canvas.alpha_composite(tmp)


def blade_angle(jt):
    dx, dy = jt["tip"][0] - jt["fistR"][0], jt["tip"][1] - jt["fistR"][1]
    return math.degrees(math.atan2(dx, -dy))


def frame(rd, cj, d, f, jt):
    body = Image.open(os.path.join(rd, "tmpl", "d%d_f%d.png" % (d, f))).convert("RGBA")
    cv = Image.new("RGBA", body.size, BG)
    sw = weapon(cj, "weapon", 0)
    sh = weapon(cj, "offhand", d + 1)
    s_beh = jt["mid"][2] > jt["chest"][2]
    h_beh = jt["fistL"][2] > jt["chest"][2]
    items = [(sw, jt["fistR"], blade_angle(jt), s_beh), (sh, jt["fistL"], 0, h_beh)]
    for (art, gx, gy), p, a, beh in items:
        if beh:
            place(cv, art, gx, gy, p[0], p[1], a)
    cv.alpha_composite(body)
    for (art, gx, gy), p, a, beh in items:
        if not beh:
            place(cv, art, gx, gy, p[0], p[1], a)
    dr = ImageDraw.Draw(cv)
    n = jt["neck"]
    dr.ellipse([n[0] - 4, n[1] - 4, n[0] + 4, n[1] + 4], outline=(255, 0, 0, 255), width=2)
    dr.text((6, 6), "d%d f%d %s%s" % (d, f, "S-back " if s_beh else "", "H-back" if h_beh else ""), fill=(0, 0, 0, 255))
    return cv


def main():
    rd, out = sys.argv[1], sys.argv[2]
    dirs = [int(x) for x in sys.argv[3].split(",")] if len(sys.argv) > 3 else list(range(8))
    js = json.load(open(os.path.join(rd, "joints.json")))
    cj = json.load(open(os.path.join(RES, SKIN), encoding="utf-8"))
    W, H = 406, 510
    sheet = Image.new("RGBA", (W * 8, H * len(dirs)), BG)
    for r, d in enumerate(dirs):
        for f in range(8):
            sheet.paste(frame(rd, cj, d, f, js["d%d_f%d" % (d, f)]), (f * W, r * H))
    sheet = sheet.resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS)
    sheet.convert("RGB").save(out)
    print("wrote", out)


main()
