"""Warrior sword tiers t0..t9 (29/11/2026): cut the 2 ChatGPT sheets (5 upright swords each, flat key) into keyed, trimmed PNGs at GAME scale,
measure the grip, write tiers.json and the contact sheet.

Design + art: ChatGPT (Tan Pham) chat "Thiết kế 10 kiếm Warrior" https://chatgpt.com/c/6b0c400f-f4f8-83ec-a992-0e8774f2fb23
Sources: Assets/ArtLibrary/classes/warrior/weapons-tiers/src/sword-t0-t4-chatgpt-N.png (#FF00FF), sword-t5-t9-chatgpt-N.png (#00FF00).

Scale: the baked Warrior idle (trickster-baked/down.png) goes into the 406x510 game cell at 0.404; its painted sword measures tip -> bottom of
the cross-guard 467 src px = 188.7 game px (T0_BLADE_GAME_PX). The t0 redraw is scaled so that its tip -> top of the wrapped grip matches that,
which fixes the TOTAL length (tip -> pommel) for every tier: all 10 swords are written at that same length.

Usage: python Tools/build-warrior-sword-tiers.py cut     (writes sword-tN.png + tiers.json)
       python Tools/build-warrior-sword-tiers.py sheet   (writes the contact sheet)
Keying: Tools/trickster_paperdoll_key.py (border flood fill + rim matte, no erode).
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(__file__))
import trickster_paperdoll_key as K  # noqa: E402

ROOT = os.path.join(os.path.dirname(__file__), "..")
OUT = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/weapons-tiers")
SRC = os.path.join(OUT, "src")
BAKED = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/down.png")
SHEET_OUT = os.path.join(ROOT, "docs/reference/character-trickster-style/warrior-sword-tiers-t0-t9.png")

BAKED_TO_GAME = 0.404      # baked source px -> game cell px (406x510 cell, feet 498)
T0_BLADE_GAME_PX = 188.7   # baked t0: tip -> bottom of cross-guard, in game px
PAD = 2                    # transparent px around each trimmed sword

# per sheet: file, first tier; the newest version of a single tier can override (OVERRIDE: tier -> (file, index in that file))
SHEETS = [("sword-t0-t4-chatgpt-1.png", 0), ("sword-t5-t9-chatgpt-1.png", 5)]
# redraw after ChatGPT's score 1 (T1 8,5 / T6 8,7 / T8 8,8): 3 swords on #00FF00
OVERRIDE = {1: ("sword-t1-t6-t8-chatgpt-2.png", 0), 6: ("sword-t1-t6-t8-chatgpt-2.png", 1), 8: ("sword-t1-t6-t8-chatgpt-2.png", 2)}

NAMES = ["Starbound Sword", "Ironfang", "Emerald Fang", "Crimson Valor", "Frostbreaker",
         "Inferno Fang", "Thunder Sovereign", "Dragonheart", "Astral Excalibur", "Solarius Ascendant"]
NAMES_VI = ["Kiếm Khởi Hành", "Nanh Thép", "Nanh Lục Bảo", "Kiếm Huyết Dũng", "Kiếm Phá Băng",
            "Nanh Hỏa Long", "Kiếm Lôi Vương", "Kiếm Long Tâm", "Thánh Kiếm Tinh Tú", "Thần Kiếm Thái Dương"]
NOTES = ["default sword (ChatGPT redraw of the baked one, grip + pommel added); silver, navy fuller, gold guard, blue gem",
         "forged steel, copper fuller, thick fang guard with gold boss, brown leather grip (redraw 2)", "leaf blade, emerald fuller + leaf guard", "ruby fuller, winged gold guard",
         "ice-crystal blade, crystal guard, sapphire", "dark violet steel, molten fuller, dragon-horn guard",
         "zig-zag lightning edges, bright violet core, layered gold bolt guard, amethyst (redraw 2)", "dragon-scale blade, dragon-wing guard, big ruby",
         "layered white-silver blade with side edges around royal-blue core, 3-layer angel wings, 4-point star gem (redraw 2)", "layered golden sun blade, 8-ray sun crown guard, sapphire"]


def keyed_swords(path, count=5):
    """The `count` swords of one sheet as RGBA crops (left -> right), keyed on the sheet's own flat key."""
    rgb = np.array(Image.open(path).convert("RGB"))
    alpha, col, _, rep = K.key_layers(rgb)
    rgba = K.to_rgba(alpha, col)
    rgba, _ = K.drop_small(rgba, 40)
    lab, n = ndimage.label(rgba[..., 3] > 0)
    sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
    keep = [i + 1 for i in np.argsort(sizes)[::-1][:count]]
    boxes = []
    for i in keep:
        ys, xs = np.where(lab == i)
        boxes.append((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1, i))
    boxes.sort()
    out = []
    for x0, y0, x1, y1, i in boxes:
        crop = rgba[y0:y1, x0:x1].copy()
        crop[lab[y0:y1, x0:x1] != i] = 0  # nothing of a neighbour
        out.append(crop)
    return out, rep


def _longest_run(mask, lo, hi):
    best, run = (0, -1), None
    for y in range(lo, hi):
        if mask[y]:
            run = (run[0], y) if run else (y, y)
            if run[1] - run[0] > best[1] - best[0]:
                best = run
        else:
            run = None
    return best


def grip_rows(rgba):
    """(top, bottom, centre x) of the WRAPPED grip (where the fist closes). Main rule: the longest run of opaque, non-gold rows down the
    sword's centre line in the lower part (collars, pommel, guard are gold, the wrap never is). t4 has silver / ice collars, so a run that
    long (> 20 % of the sword) falls back to the narrowest-rows rule (the wrap is the slimmest part above the pommel point)."""
    h = rgba.shape[0]
    op = rgba[..., 3] > 128
    cols = np.where(op[int(h * 0.75)])[0]  # the handle row is centred on the sword axis
    cx0 = int(round((cols.min() + cols.max()) / 2))
    px = rgba[:, cx0 - 1:cx0 + 2, :3].astype(float).mean(1)
    r, g, b = px[:, 0], px[:, 1], px[:, 2]
    gold = (r > 150) & (g > 105) & (b < 0.7 * g) & (r - b > 70)
    top, bot = _longest_run(op[:, cx0] & ~gold, int(h * 0.6), int(h * 0.97))
    if bot - top > 0.2 * h:
        width = op.sum(1)
        lo, hi = int(h * 0.55), int(h * 0.92)  # stop above the pommel point (its tip rows are narrower than the grip)
        thr = width[lo:hi].min() * 1.12 + 1
        top, bot = _longest_run(width <= thr, lo, hi)
    xs = [np.where(op[y])[0] for y in range(top, bot + 1)]
    cx = float(np.mean([(q.min() + q.max()) / 2 for q in xs if len(q)]))
    return top, bot, cx


def resize_rgba(rgba, scale):
    im = Image.fromarray(rgba, "RGBA").convert("RGBa")  # premultiplied: no dark / key halo when shrinking
    w, h = max(1, round(rgba.shape[1] * scale)), max(1, round(rgba.shape[0] * scale))
    return np.array(im.resize((w, h), Image.LANCZOS).convert("RGBA"))


def trim(rgba):
    ys, xs = np.where(rgba[..., 3] > 0)
    c = rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    return np.pad(c, ((PAD, PAD), (PAD, PAD), (0, 0)))


def cut():
    crops = {}
    for f, first in SHEETS:
        sw, rep = keyed_swords(os.path.join(SRC, f))
        print(f, rep)
        for k, c in enumerate(sw):
            crops[first + k] = (c, f)
    for t, (f, k) in OVERRIDE.items():
        n = 1 + max(kk for ff, kk in OVERRIDE.values() if ff == f)
        crops[t] = (keyed_swords(os.path.join(SRC, f), n)[0][k], f)
    t0 = crops[0][0]
    g0 = grip_rows(t0)
    target_len = T0_BLADE_GAME_PX * t0.shape[0] / g0[0]  # tip (row 0) -> grip top = baked blade+guard
    rows = []
    for t in range(10):
        c, f = crops[t]
        s = target_len / c.shape[0]
        g = trim(resize_rgba(c, s))
        top, bot, cx = grip_rows(g)
        Image.fromarray(g, "RGBA").save(os.path.join(OUT, "sword-t%d.png" % t))
        rows.append({"tier": t, "name": NAMES[t], "name_vi": NAMES_VI[t], "file": "sword-t%d.png" % t,
                     "length_px": int(g.shape[0] - 2 * PAD), "width_px": int(g.shape[1] - 2 * PAD),
                     "grip_x": round(cx, 1), "grip_y": round((top + bot) / 2, 1),
                     "grip_top_y": int(top), "grip_bottom_y": int(bot), "source": "src/" + f, "notes": NOTES[t]})
        print(rows[-1])
    meta = {"note": "Upright (tip up), keyed, trimmed, at GAME cell scale of the trickster-baked Warrior (406x510 cell); all tiers same total "
                    "length (tip -> pommel). grip_x/grip_y = centre of the wrapped grip in the png (y down); grip_top_y..grip_bottom_y = wrap. "
                    "Built by Tools/build-warrior-sword-tiers.py; design chat https://chatgpt.com/c/6b0c400f-f4f8-83ec-a992-0e8774f2fb23",
            "scale_from_baked_src": BAKED_TO_GAME, "tiers": rows}
    with open(os.path.join(OUT, "tiers.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, ensure_ascii=False, indent=1)


def sheet():
    """Row 1: the 10 swords side by side at game scale on 3 backgrounds. Row 2: each one upright beside the baked Warrior game idle cell (down, with its painted t0), grip at his fist height."""
    meta = json.load(open(os.path.join(OUT, "tiers.json"), encoding="utf-8"))["tiers"]
    sw = [Image.open(os.path.join(OUT, r["file"])).convert("RGBA") for r in meta]
    # the baked Warrior as the game draws it: down.png keyed and scaled into the 406x510 cell (feet row 497, sword tip x 12), whole figure
    rgb = np.array(Image.open(BAKED).convert("RGB"))
    al, co, _, _ = K.key_layers(rgb)
    src = Image.fromarray(K.to_rgba(al, co), "RGBA")
    src = Image.fromarray(resize_rgba(np.array(src), BAKED_TO_GAME), "RGBA")
    fig = Image.new("RGBA", (406, 560), (0, 0, 0, 0))
    fig.alpha_composite(src, (round(12 - 90 * BAKED_TO_GAME), round(40 + 497 - 1322 * BAKED_TO_GAME)))
    fist_y = 312  # the baked Warrior's sword fist in the game cell: each sword stands beside him with its grip at that height
    colw = 560
    W = colw * 10
    bgs = [(70, 70, 76), (222, 205, 160), (250, 250, 250)]
    H = 3 * 300 + 560
    out = Image.new("RGBA", (W, H), (40, 40, 44, 255))
    for row, bg in enumerate(bgs):
        y0 = row * 300
        out.paste(Image.new("RGBA", (W, 300), bg + (255,)), (0, y0))
        for t, im in enumerate(sw):
            out.alpha_composite(im, (t * colw + (colw - im.width) // 2, y0 + 300 - 20 - im.height))
    y0 = 900
    for t, (im, r) in enumerate(zip(sw, meta)):
        bg = Image.new("RGBA", (colw, 560), (120, 140, 110, 255))
        bg.alpha_composite(fig, (0, 0))
        bg.alpha_composite(im, (int(round(470 - r["grip_x"])), int(round(40 + fist_y - r["grip_y"]))))
        out.alpha_composite(bg, (t * colw, y0))
    os.makedirs(os.path.dirname(SHEET_OUT), exist_ok=True)
    out.convert("RGB").save(SHEET_OUT)
    print("wrote", SHEET_OUT, out.size)


if __name__ == "__main__":
    {"cut": cut, "sheet": sheet}[sys.argv[1]]()
