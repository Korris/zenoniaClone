"""Astral Kin lineup demo (14/12/2026, user: 18 idle-down animal-folk figures standing on the soft-cel beach, `--astral-lineup`,
AstralKinDemo.cs). ChatGPT (pham tan, chat https://chatgpt.com/c/6b1f4575-85a8-83ec-9130-8dea9cdbc058) paints one sheet per class:
1536 x 1024, flat #FF00FF, three figures left to right lion / rabbit / fox, soles on one line (v3 direction + Astral Kin Style Bible V1.0).

This tool keys the sheet (flood fill from the border, edge matte: trickster_paperdoll_key), splits the three figures (biggest connected
parts; loose bits such as an ear tip or tail go to the nearest figure by x), scales the three figures of a sheet by one factor so
that sheet's lion stands TARGET_H (LION_H) cell px tall (the in-game hero is ~384 cell px from hair top to sole at bodyPx 396.73 = 20.5 units), crops it
with the feet centre in the middle and the sole on the bottom row, and writes Resources/Sprites/astral-kin/<class>-<race>.png +
Resources/Data/astral-kin/lineup.json (ppu 396.73 / 20.5 like the hero cells).

usage: python Tools/build-astral-kin-figures.py write        all sheets found in Assets/ArtLibrary/astral-kin/sheets/<class>.png
       python Tools/build-astral-kin-figures.py preview OUT  the installed figures on sand, as the game sizes them
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from trickster_paperdoll_key import key_layers  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "astral-kin", "sheets")
OUT_SPR = os.path.join(ROOT, "Assets", "Resources", "Sprites", "astral-kin")
OUT_DAT = os.path.join(ROOT, "Assets", "Resources", "Data", "astral-kin")
CLASSES = ["warrior", "battlemage", "archer", "assassin", "cleric", "mechanic"]
RACES = ["lion", "rabbit", "fox"]
TARGET_H = 400.0   # cell px: lion figure, hair (+ round ears) to sole
LION_H = {"battlemage": 390.0}  # the Battlemage lion's height includes the big witch hat
PPU = 396.73 / 20.5
SIZE_K = 1.5  # in-game check 14/12: at the hero-cell ppu the figures stood ~0.65 x the Warrior on screen (hero ~160 px vs lion ~105 px at --zoom 100)


def figures(path):
    rgb = np.asarray(Image.open(path).convert("RGB"))
    alpha, col, _g, rep = key_layers(rgb)
    rgba = np.dstack([np.clip(col, 0, 255), alpha * 255.0]).astype(np.uint8)
    # leftover key on fine hair wisps (strong magenta near the background, or pure key enclosed between strands): drop it (no art
    # in these sheets is that hot: purples / pinks have more green or less red)
    c = rgba.astype(int)
    hot = (c[..., 0] > 200) & (c[..., 2] > 150) & (c[..., 1] < 110) & (np.abs(c[..., 0] - c[..., 2]) < 90)
    near = ndimage.binary_dilation(alpha < 0.5, iterations=3)
    pure = (c[..., 0] > 220) & (c[..., 2] > 160) & (c[..., 1] < 80) & (np.abs(c[..., 0] - c[..., 2]) < 90)  # enclosed key gaps between strands
    rgba[(hot & near) | pure, 3] = 0
    # magenta despill on the rim: pull the common R/B excess over G back (only within 3 px of the background)
    ex = np.clip(np.minimum(c[..., 0], c[..., 2]) - c[..., 1] - 30, 0, 255) * near
    for ch in (0, 2):
        rgba[..., ch] = np.clip(c[..., ch] - ex, 0, 255).astype(np.uint8)
    alpha = rgba[..., 3] / 255.0
    a = alpha > 0.1
    lab, n = ndimage.label(a)
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    big = [i + 1 for i in np.argsort(sizes)[::-1][:3]]
    cx = {i: np.where(lab == i)[1].mean() for i in big}
    big.sort(key=lambda i: cx[i])
    owner = np.zeros_like(lab)
    for k, i in enumerate(big):
        owner[lab == i] = k + 1
    for i in range(1, n + 1):
        if i in big or sizes[i - 1] < 40:
            continue
        x = np.where(lab == i)[1].mean()
        owner[lab == i] = 1 + int(np.argmin([abs(x - cx[j]) for j in big]))
    out = []
    for k in range(3):
        m = owner == k + 1
        f = rgba.copy()
        f[~m] = 0
        ys, xs = np.where(m)
        bottom = ys.max()
        feet = m[bottom - 40:bottom + 1]
        fx = np.where(feet.any(0))[0]
        out.append((f, ys.min(), bottom, (fx.min() + fx.max()) / 2.0, xs.min(), xs.max()))
    return out


def write():
    os.makedirs(OUT_SPR, exist_ok=True)
    os.makedirs(OUT_DAT, exist_ok=True)
    figs = []
    for cls in CLASSES:
        p = os.path.join(SRC, cls + ".png")
        if not os.path.exists(p):
            print("skip", cls)
            continue
        fs = figures(p)
        s = LION_H.get(cls, TARGET_H) / float(fs[0][2] - fs[0][1] + 1)  # per sheet: ChatGPT's figure size differs between sheets
        for race, (f, top, bottom, fx, x0, x1) in zip(RACES, fs):
            half = max(fx - x0, x1 - fx) + 4
            l, r = int(fx - half), int(fx + half)
            crop = Image.fromarray(f).crop((l, int(top) - 2, r, int(bottom) + 1))
            crop = crop.resize((max(1, round(crop.width * s)), max(1, round(crop.height * s))), Image.LANCZOS)
            name = cls + "-" + race
            crop.save(os.path.join(OUT_SPR, name + ".png"))
            figs.append({"sprite": "Sprites/astral-kin/" + name, "name": name})
            print(name, crop.size)
    lineup = {"note": "Astral Kin idle-down lineup (Tools/build-astral-kin-figures.py, AstralKinDemo.cs, flag --astral-lineup): one class per column, rows lion / rabbit / fox",
              "map": "sunshoreBeach1", "ppu": PPU / SIZE_K, "columns": 6, "spacingX": 41.0, "spacingY": -50.0, "anchor": [615.0, 1180.0], "offsetX": 0.0, "offsetY": 0.0,  # world feet of the top row centre: open sand south of the shipwreck skeleton (spawn 328, 1410); R2: x 579 -> 615, spacing 46 -> 41 to clear the beach chairs
              "figures": []}
    # order: row r = race, column c = class
    for race in RACES:
        for cls in CLASSES:
            name = cls + "-" + race
            if any(f["name"] == name for f in figs):
                lineup["figures"].append({"sprite": "Sprites/astral-kin/" + name, "name": name})
    with open(os.path.join(OUT_DAT, "lineup.json"), "w", encoding="utf-8") as f:
        json.dump(lineup, f, indent=1)
    print("figures", len(lineup["figures"]))


def preview(out_png):
    lineup = json.load(open(os.path.join(OUT_DAT, "lineup.json"), encoding="utf-8"))
    W, H = 6 * 330, 3 * 460
    sheet = Image.new("RGBA", (W, H), (232, 204, 150, 255))
    for i, f in enumerate(lineup["figures"]):
        im = Image.open(os.path.join(ROOT, "Assets", "Resources", f["sprite"] + ".png"))
        c, r = i % 6, i // 6
        sheet.alpha_composite(im, (int(c * 330 + 165 - im.width / 2), int(r * 460 + 440 - im.height)))
    sheet.convert("RGB").save(out_png)
    print("wrote", out_png)


if __name__ == "__main__":
    if sys.argv[1] == "write":
        write()
    else:
        preview(sys.argv[2])
