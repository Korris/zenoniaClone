"""Astral Kin V4 "Cozy Storybook" idle-down test stills (24/12/2026, user: "làm idle lại cho các nhân vật còn lại ... so với 5 con cũ").

ChatGPT (pham tan, chat https://chatgpt.com/c/6b2c659a-46f0-83ec-ba25-005fb34dd270) repainted each hero's idle facing down on flat magenta
in the style of Mechanic V4 R3 (docs/reference/art-direction/astral-kin-style-bible/v4-cozy-five/v4-<figure>-magenta-chatgpt.png).
Keyed, cropped to the figure (no margin under the soles), downscaled to OUT_H px, written to Sprites/astral-kin/v4-idle/<figure>.png,
plus Data/astral-kin/v4-idle.json: height = figure height in hero-ppu pixels, feetX = feet centre (0-1). MechanicV4IdleTest draws them (Delete).
Height: the current idle's on-screen height at 1080p (ear / antler tip to soles, old-<class>_1.png at --tp 38,58), times 1.918 hero px per
screen px (the rabbit idle frame is 372 px * size 1.16 = 431.5 hero px and shows 225 px tall).
  python Tools/build-astral-v4-idle-test.py
"""
import importlib.util, json, os
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location("au", os.path.join(ROOT, "Tools", "build-aurora-unicorn-sheets.py"))
au = importlib.util.module_from_spec(spec); spec.loader.exec_module(au)   # key_magenta, write_meta

ART = os.path.join(ROOT, "docs/reference/art-direction/astral-kin-style-bible")
OUT = os.path.join(ROOT, "Assets/Resources/Sprites/astral-kin/v4-idle")
DATA = os.path.join(ROOT, "Assets/Resources/Data/astral-kin/v4-idle.json")
HERO_PX_PER_SCREEN_PX = 431.5 / 225
SCREEN_H = {"mechanic-rabbit": 225, "warrior-lion": 210, "battlemage-cat": 213.5, "archer-fox": 212.5, "cleric-deer": 231.5}
SRC = {f: os.path.join(ART, "v4-cozy-five", f"v4-{f}-magenta-chatgpt.png") for f in SCREEN_H}
SRC["mechanic-rabbit"] = os.path.join(ART, "mechanic-v4-cozy-storybook", "mechanic-v4-r4-magenta-chatgpt.png")   # R4 = P1 outline model (r3 kept)
SCREEN_H["warrior-lion-up"] = SCREEN_H["warrior-lion"]   # back view at the same height as the front (MechanicV4IdleTest: Facing 1 -> "<figure>-up")
SRC["warrior-lion-up"] = os.path.join(ART, "warrior-r5", "warrior-lion-r5-idle-up-chatgpt.png")
for side in ("left", "right"):   # side views drawn from the approved idle-down (Facing 2 / 3)
    SCREEN_H["warrior-lion-" + side] = SCREEN_H["warrior-lion"]
    # profile 90 deg (ChatGPT 24/12: side idles must match the side walk sheet; the 3/4 versions -{side}-chatgpt.png are kept, not used)
    SRC["warrior-lion-" + side] = os.path.join(ART, "warrior-r5", f"warrior-lion-r5-idle-{side}-profile-chatgpt.png")
SRC["warrior-lion"] =os.path.join(ART, "warrior-r5", "warrior-lion-r5-idle-chatgpt.png")   # 24/12: from the in-game lion idle, R4 paint + R5 outline (v4-cozy-five kept)
OUT_H, TOP = 480, 6   # texture height of the figure (about 2x its 1080p size), px of headroom


def key(path):
    """au.key_magenta, but only the magenta-ish area connected to the image border is background: purple / pink paint inside the outline
    (the Battlemage's staff crystals, ~134 from #FF00FF) stays opaque in its own colour instead of being half keyed and de-spilled to grey-green."""
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(float)
    rgba = au.key_magenta(rgb)
    d = np.sqrt(((rgb - au.MAGENTA) ** 2).sum(-1))
    lab, _ = ndimage.label(d < 150)
    # background = magenta-ish areas holding pure backdrop (d < 40): the outer field and enclosed gaps (between arm and staff)
    bg = np.unique(lab[(d < 40) & (lab > 0)])
    inside = (lab > 0) & ~np.isin(lab, bg)
    rgba[inside, :3] = rgb[inside].round().astype(np.uint8)
    rgba[inside, 3] = 255
    return rgba


def build(figure, path):
    rgba = key(path)
    a = rgba[..., 3]
    ys, xs = np.where(a > 40)
    top, low = ys.min(), ys.max()
    # soles = lowest row that is still wide (both boots); a sword / staff tip may reach lower, it hangs below the feet pivot
    rows_w = (a > 40).sum(axis=1)
    bot = max(y for y in range(top, low + 1) if rows_w[y] >= 0.12 * (xs.max() - xs.min()))
    # feet centre = middle of the boots in the lowest 40 rows above the soles; narrow runs (weapon tips) are ignored
    cols = np.where((a[bot - 40:bot + 1] > 40).any(axis=0))[0]
    runs = np.split(cols, np.where(np.diff(cols) > 1)[0] + 1)
    boots = np.concatenate(sorted(runs, key=len)[-2:])                # the two widest runs = the two boots (or one merged pair)
    feet = (boots.min() + boots.max()) / 2
    x0, x1 = xs.min(), xs.max() + 1
    k = OUT_H / (bot + 1 - top)                                       # top .. soles = OUT_H px
    img = Image.fromarray(rgba).crop((x0, top, x1, low + 1))
    img = img.resize((max(1, round(img.width * k)), max(1, round(img.height * k))), Image.LANCZOS)
    canvas = Image.new("RGBA", (img.width + 2 * TOP, img.height + TOP), (0, 0, 0, 0))
    canvas.alpha_composite(img, (TOP, TOP))
    out = os.path.join(OUT, figure + ".png")
    canvas.save(out); au.write_meta(out)
    below = canvas.height - (TOP + OUT_H)                             # px under the soles (weapon tip)
    height = SCREEN_H[figure] * HERO_PX_PER_SCREEN_PX * canvas.height / OUT_H
    return {"figure": figure, "height": round(float(height), 2), "feetX": round(float((TOP + (feet - x0) * k) / canvas.width), 4),
            "feetY": round(below / canvas.height, 4)}


def main():
    os.makedirs(OUT, exist_ok=True); os.makedirs(os.path.dirname(DATA), exist_ok=True)
    rows = [build(f, p) for f, p in SRC.items() if os.path.exists(p)]
    json.dump({"note": "Tools/build-astral-v4-idle-test.py (V4 Cozy Storybook idle-down test, Delete key)", "figures": rows}, open(DATA, "w"), indent=1)
    for r in rows: print(r)
    print("missing:", [f for f, p in SRC.items() if not os.path.exists(p)])


if __name__ == "__main__":
    main()
