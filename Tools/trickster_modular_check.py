"""Check images of the Warrior Trickster modular idle (Tools/build-warrior-trickster-modular-skin.py check OUT_DIR).

Composes every Dir8 row the way HeroLayeredView draws it (weapon / offhand behind, body, hair on the head anchor, weapon / offhand in front,
hand over the sword handle, shield over the hand), hair recoloured with HeroRecolor's Ramp5 (same knots as the shader), next to the approved
one-piece idle. Writes:
  idle-8dir-styles.png   rows: approved one-piece; face 0 + hair 0 (own blond); face 0 + hair 1; face 1 + hair 0; face 1 + hair 1;
                         blank bald body; hair dyed (palettes.json colours)
  idle-down-x3.png       down, approved vs modular hair 0 vs hair 1, 3x nearest
  layers-down.png        down layers apart: body, hair grey, sword, shield, hand
"""
import json
import os

import numpy as np
from PIL import Image

import trickster_modular_core as core
import trickster_modular_gear as gear
import trickster_modular_hair as hairmod

PAINTED_ROW = [0, 1, 2, 3, 4, 3, 2, 1]
KNOTS = [0.12, 0.28, 0.41, 0.65, 0.86]


def hexc(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def ramp5(cell, ramp):
    """Grey hair cell coloured like HeroRecolor Ramp5 (ramp = deep, shadow, base, light, line)."""
    deep, shadow, base, light, line = [hexc(c) for c in ramp]
    l = cell[..., 0].astype(float) / 255.0
    tones = [line, deep, shadow, base, light]
    out = np.zeros(cell.shape[:2] + (3,))
    for i in range(3):
        out[..., i] = np.interp(l, KNOTS, [t[i] for t in tones])
    c = cell.copy()
    c[..., :3] = np.clip(out, 0, 255).astype(np.uint8)
    return c


def place(dst, img, pivot, x, y):
    return core.paste(dst, img, int(round(x - pivot[0])), int(round(y - pivot[1])))


def compose(m, d, style, ramp, face=0):
    b = m["b"]
    cell = np.zeros((b["cellH"], b["cellW"], 4), np.uint8)
    sx, sy, sang, sbehind = gear.SWORD[d]
    hx, hy, hang, view, hbehind = gear.SHIELD[d]
    sw, swp = gear.rotate_about(m["sword"], m["sgrip"], sang)
    sh, shp = gear.rotate_about(m["shields"][view], m["shgrips"][view], hang)
    if sbehind:
        cell = place(cell, sw, swp, sx, sy)
    if hbehind:
        cell = place(cell, sh, shp, hx, hy)
    cell = core.paste(cell, m["bodies"][d], 0, 0)
    fcells = None if face < 0 else m["faces"][face][0]
    if fcells is not None:
        fc = fcells[d] if len(fcells) >= 8 else (fcells[PAINTED_ROW[d]][:, ::-1] if d >= 5 else fcells[PAINTED_ROW[d]])
        ax, ay = m["anchors"][d]
        cell = core.paste(cell, fc, int(round(ax - hairmod.HAX)), int(round(ay - hairmod.HAY)))
        if len(m["faces"][face]) > 3:  # Paper Doll V3 FaceMouth strip (8 cells), drawn over the eyes layer
            cell = core.paste(cell, m["faces"][face][3][d], int(round(ax - hairmod.HAX)), int(round(ay - hairmod.HAY)))
    cells = None if style < 0 else m["hair0"] if style == 0 else m["hair1"]
    if cells is not None:
        if len(cells) >= 8:
            hc = cells[d]
        else:
            hc = cells[PAINTED_ROW[d]]
            if d >= 5:
                hc = hc[:, ::-1]
        hc = ramp5(hc, ramp)
        ax, ay = m["anchors"][d]
        cell = core.paste(cell, hc, int(round(ax - hairmod.HAX)), int(round(ay - hairmod.HAY)))
    if not sbehind:
        cell = place(cell, sw, swp, sx, sy)
    cell = core.paste(cell, m["hands"][d], 0, 0)
    if not hbehind:
        cell = place(cell, sh, shp, hx, hy)
    return cell


def run(m, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    b = m["b"]
    W, H = b["cellW"], b["cellH"]
    with open(os.path.join(core.ROOT, "Assets/Resources/Data/hero-layered/palettes.json"), encoding="utf-8") as fh:
        pal = json.load(fh)
    dyes = [r.split(",") for r in pal["hairRamps"]]
    rows = [[m["refs"][d] for d in range(8)], [compose(m, d, 0, m["ramp"]) for d in range(8)]]
    if m["hair1"] is not None:
        rows.append([compose(m, d, 1, m["ramp"]) for d in range(8)])
    if 1 in m["faces"]:
        rows.append([compose(m, d, 0, m["ramp"], face=1) for d in range(8)])
        rows.append([compose(m, d, 1, m["ramp"], face=1) for d in range(8)])
    rows.append([compose(m, d, -1, m["ramp"], face=-1) for d in range(8)])  # blank body, no face, no hair
    rows.append([compose(m, d, d % 2, dyes[(1, 3, 4, 5, 6, 7, 0, 2)[d]]) for d in range(8)])
    sheet = Image.new("RGBA", (W * 8, H * len(rows)), (74, 96, 84, 255))
    for r, row in enumerate(rows):
        for d, c in enumerate(row):
            sheet.alpha_composite(Image.fromarray(c, "RGBA"), (d * W, r * H))
    sheet.save(os.path.join(out_dir, "idle-8dir-styles.png"))
    trio = [m["refs"][0], rows[1][0]] + ([rows[2][0]] if m["hair1"] is not None else []) + ([compose(m, 0, 1, m["ramp"], face=1)] if 1 in m["faces"] else [])
    big = Image.new("RGBA", (W * len(trio), H), (74, 96, 84, 255))
    for i, c in enumerate(trio):
        big.alpha_composite(Image.fromarray(c, "RGBA"), (i * W, 0))
    big.resize((big.width * 3, big.height * 3), Image.NEAREST).save(os.path.join(out_dir, "idle-down-x3.png"))
    parts = [m["bodies"][0], np.pad(m["hair0"][0], ((0, H - hairmod.HCH), (0, W - hairmod.HCW) if W > hairmod.HCW else (0, 0), (0, 0))), m["hands"][0]]
    lay = Image.new("RGBA", (W * 5, H), (74, 96, 84, 255))
    for i, c in enumerate(parts):
        lay.alpha_composite(Image.fromarray(c[:H, :W], "RGBA"), (i * W, 0))
    lay.alpha_composite(Image.fromarray(m["sword"], "RGBA"), (3 * W + 20, 20))
    lay.alpha_composite(Image.fromarray(m["shields"][0], "RGBA"), (3 * W + 160, 20))
    lay.alpha_composite(Image.fromarray(m["shields"][1], "RGBA"), (3 * W + 160, 180))
    lay.alpha_composite(Image.fromarray(m["shields"][2], "RGBA"), (3 * W + 160, 340))
    lay.save(os.path.join(out_dir, "layers-down.png"))
    print("wrote", out_dir)
