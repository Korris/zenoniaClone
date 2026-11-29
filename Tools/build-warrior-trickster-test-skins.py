"""Warrior test skins in the Trickster Online style (idle only), drawn by ChatGPT chat "Thiet ke nhan vat Trickster" (28/11/2026).

Two skins, each a layered set with one 8-row idle sheet (Dir8 rows down, down-right, right, up-right, up, up-left, left, down-left, all
painted = HeroLayeredSet.AllDirs, nothing mirrored at run time), sword + shield baked into the art, no hair layer, no grips:
  trickster : hand-painted turnaround (ChatGPT, magenta key)            -> Sprites/classes/warrior/body/trickster-test/idle.png
  pixel     : true pixel art, 72 px tall (ChatGPT image snapped to its
              7.6 px grid, 40 colours, Tools/snap-chatgpt-fake-pixel-art-to-grid.py; green key)                      -> Sprites/classes/warrior/body/pixel-art-test/idle.png
Data: Data/classes/warrior/test-skins/<skin>/{class,body}.json. Picked by dev-start.json "warriorTestSkin" (HeroRenderer.LayeredSetFor).

Sources (Assets/ArtLibrary/classes/warrior/trickster-test/): <skin>-5dir.png = front, 3/4 front, side, 3/4 back, back, the side views facing
LEFT (they fill the left rows as painted). <skin>-right-3dir.png (optional) = 3/4 front, side, 3/4 back facing RIGHT; without it the right rows
are the left ones mirrored, which puts the sword in the left hand (said in the report).
Size: the front figure (hair top to soles) is drawn as tall as Warrior V3 idle (body + hair 0 = 245 px at bodyPx 200), via bodyPx.

usage: python Tools/build-warrior-trickster-test-skins.py [trickster|pixel|trickster-baked|all]
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-test")
V3_FIGURE_PX, V3_BODY_PX = 245.0, 200.0  # Warrior V3 idle down: hair top -1.5 .. soles 243 in its cell, bodyPx 200

MAX_TEX = 4096  # Resources sprite import limit (Assets/Editor/ResourceTextureImportSettings.cs)
DIR8 = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
# walk drawn for 4 dirs first (user 28/11: down, up, left, right; down-right was already drawn): a missing dir walks with the nearest drawn one,
# diagonals preferring the side view (up-right -> right, up-left / down-left -> left)
NEAREST = [[0], [1, 2, 0], [2], [3, 2, 4], [4], [5, 6, 4], [6], [7, 6, 0]]

SKINS = {
    "trickster": {"sheet_dir": "Sprites/classes/warrior/body/trickster-test", "key": "magenta", "margin": 12},
    "pixel": {"sheet_dir": "Sprites/classes/warrior/body/pixel-art-test", "key": "green", "margin": 3},
    # 29/11 "vẽ nguyên con" test (user: hair + face drawn INTO the sprite, look of trickster-lineup-chatgpt-2.png): sources drawn one image
    # per group in chat Tay "Compare Sprite Designs": down.png (1 figure), left4.png (3/4 front, side, 3/4 back, back, facing LEFT),
    # right3.png (3/4 front, side, 3/4 back, facing RIGHT), in Assets/ArtLibrary/classes/warrior/trickster-baked/
    "trickster-baked": {"sheet_dir": "Sprites/classes/warrior/body/trickster-baked", "key": "magenta", "margin": 12,
                        # GREY-HAIRED sources (Recolor Standard V2, ChatGPT 29/11): the approved frames with only the hair repainted grey by
                        # ChatGPT, in trickster-baked/grey/ (same file names); the blond versions stay one folder up as the art reference
                        "split_src": os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/grey"),
                        # mask = grey pixels of the hair mass (Tools/baked_hair_dye.grey_hair_weight) -> idle-mask.png; default look = the
                        # approved blond as a 5-tone ramp (read from the blond frames, deep,shadow,base,light,line)
                        "hair_grey": True, "hair_ramp": "#CE5143,#E76C48,#FDCB73,#FDDC8B,#7A2322",
                        # hairstyles (H in game): [name, grey source folder]; style 0 = split_src. Each extra style = the same approved
                        # frames with only the hair changed by ChatGPT (coloured version approved first, then its grey edit)
                        "hairstyles": [["Spiky", os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/grey")],
                                       ["Swept", os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/hair1/grey")]]},
}


def alpha_of(rgb, key):
    """Alpha from the flat key colour. Magenta: soft key + despill (painted art); green: exact #00FF00 (pixel art, hard edges)."""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    if key == "green":
        return np.where((r == 0) & (g == 255) & (b == 0), 0.0, 1.0)
    keyness = np.minimum(r, b) - g
    a = np.clip((170.0 - keyness) / 90.0, 0.0, 1.0)
    # darker magenta (drop shadows ChatGPT adds under the feet, key-tinted cell borders) is key too: magenta HUE at any brightness
    mx = np.maximum(np.maximum(r, b), 1.0)
    shadow = (np.minimum(r, b) - g > 0.55 * mx) & (np.abs(r - b) < 0.3 * mx) & (mx > 60)
    return np.where(shadow, 0.0, a)


def despill_magenta(rgb, a):
    out = rgb.copy()
    edge = a < 0.999
    # unmix the key from semi-transparent edge pixels, then clamp the magenta tint (min(R, B) above G)
    k = np.array([255.0, 0.0, 255.0])
    aa = np.maximum(a[..., None], 0.05)
    out[edge] = np.clip((rgb[edge] - (1.0 - aa[edge]) * k) / aa[edge], 0, 255)
    spill = np.maximum(0.0, np.minimum(out[..., 0], out[..., 2]) - out[..., 1] - 40.0)
    out[..., 0] -= spill * edge
    out[..., 2] -= spill * edge
    return np.clip(out, 0, 255)


def figures(path, key, count):
    """The `count` figures of a strip, left to right: list of RGBA arrays cropped to their bbox."""
    rgb = np.array(Image.open(path).convert("RGB")).astype(float)
    a = alpha_of(rgb, key)
    if key == "magenta":
        rgb = despill_magenta(rgb, a)
    solid = a > 0.5
    cols = solid.sum(0) > (2 if key == "magenta" else 0)
    runs, start = [], None
    for x, on in enumerate(list(cols) + [False]):
        if on and start is None:
            start = x
        elif not on and start is not None:
            runs.append((start, x))
            start = None
    runs = sorted(sorted(runs, key=lambda r: r[1] - r[0], reverse=True)[:count])
    if len(runs) != count:
        raise SystemExit("%s: found %d figures, want %d" % (path, len(runs), count))
    out = []
    for x0, x1 in runs:
        sub = solid[:, x0:x1]
        ys = np.where(sub.any(1))[0]
        y0, y1 = ys.min(), ys.max() + 1
        rgba = np.dstack([rgb[y0:y1, x0:x1], a[y0:y1, x0:x1] * 255.0]).astype(np.uint8)
        out.append(rgba)
    return out


def head_center_x(fig):
    """Horizontal centre of the head (top 22 % of the figure): anchor of every hand-painted idle / walk frame, so the head stays put while the legs step."""
    a = fig[..., 3] > 128
    xs = np.where(a[:max(1, int(a.shape[0] * 0.22))].any(0))[0]
    return (xs.min() + xs.max()) / 2.0


def walk_frames(path):
    """8 walk frames of a 2 x 4 grid image (row 1 = f1-f4, row 2 = f5-f8), each keyed and cropped to its bbox; cell borders are cut off."""
    im = Image.open(path).convert("RGB")
    cw, ch = im.width / 4.0, im.height / 2.0
    inset = 8
    out = []
    for f in range(8):
        x0, y0 = int((f % 4) * cw) + inset, int((f // 4) * ch) + inset
        cell = np.array(im.crop((x0, y0, int(x0 + cw) - 2 * inset, int(y0 + ch) - 2 * inset))).astype(float)
        a = alpha_of(cell, "magenta")
        rgb = despill_magenta(cell, a)
        ys, xs = np.where(a > 0.5)
        out.append(np.dstack([rgb, a * 255.0])[ys.min():ys.max() + 1, xs.min():xs.max() + 1].astype(np.uint8))
    return out


def load_walk(skin, rows):
    """Walk frames per Dir8 dir (<skin>-walk-<dir>.png), each dir scaled so its median frame is as tall as its idle; None when none drawn.
    A dir not drawn yet takes the nearest drawn dir (NEAREST) or 8 copies of the idle. Returns (walk, missing dirs)."""
    walk, missing = [], []
    for i, d in enumerate(DIR8):
        wp = os.path.join(SRC, "%s-walk-%s.png" % (skin, d))
        if not os.path.exists(wp):
            missing.append(d)
            walk.append(None)
            continue
        fr = walk_frames(wp)
        k = rows[i].shape[0] / float(np.median([f.shape[0] for f in fr]))
        walk.append([np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), max(1, round(f.shape[0] * k))), Image.LANCZOS))
                     for f in fr])
    if len(missing) == 8:
        return None, missing
    drawn = list(walk)
    for i in range(8):
        if walk[i] is None:  # nearest drawn dir, never mirrored (the sword stays in the right hand)
            o = next((drawn[j] for j in NEAREST[i] if drawn[j] is not None), None)
            walk[i] = o if o is not None else [rows[i]] * 8
    return walk, missing


def feet_center_x(fig):
    """Horizontal centre of the soles (lowest 10 % of the figure), so the sword / shield do not shift the stance."""
    a = fig[..., 3] > 128
    h = a.shape[0]
    xs = np.where(a[int(h * 0.9):].any(0))[0]
    return (xs.min() + xs.max()) / 2.0


def split_rows(cfg, src, skin=""):
    """Dir8 figures of a split source folder (down.png, left4.png, right3.png, optional <dir>.png): the 4 left views scaled as a group to the
    down figure, each right view to its left twin, a lone <dir>.png to the figure it replaces."""
    down = figures(os.path.join(src, "down.png"), cfg["key"], 1)[0]
    l4 = figures(os.path.join(src, "left4.png"), cfg["key"], 4)
    k4 = down.shape[0] / float(np.median([f.shape[0] for f in l4]))
    l4 = [np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k4)), max(1, round(f.shape[0] * k4))), Image.LANCZOS)) for f in l4]
    left = [down] + l4
    right = figures(os.path.join(src, "right3.png"), cfg["key"], 3)
    for i, f in enumerate(right):
        k = left[1 + i].shape[0] / float(f.shape[0])
        right[i] = np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), left[1 + i].shape[0]), Image.LANCZOS))
    rows = [left[0], right[0], right[1], right[2], left[4], left[3], left[2], left[1]]
    for i, d in enumerate(DIR8):
        op = os.path.join(src, d + ".png")
        if i and os.path.exists(op):
            f = figures(op, cfg["key"], 1)[0]
            k = rows[i].shape[0] / float(f.shape[0])
            rows[i] = np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), rows[i].shape[0]), Image.LANCZOS))
            print("%s: row %s from %s/%s.png" % (skin, d, os.path.basename(src), d))
    return rows


def build(skin):
    cfg = SKINS[skin]
    mirrored = False
    if cfg.get("split_src"):
        rows = split_rows(cfg, cfg["split_src"], skin)
    else:
        left = figures(os.path.join(SRC, skin + "-5dir.png"), cfg["key"], 5)  # front, 3/4 front, side, 3/4 back, back
        rpath = os.path.join(SRC, skin + "-right-3dir.png")
        if os.path.exists(rpath):
            right = figures(rpath, cfg["key"], 3)
            # drawn in another image: scale each to the height of its left-facing twin (same figure size in every row)
            resample = Image.NEAREST if cfg["key"] == "green" else Image.LANCZOS
            for i, f in enumerate(right):
                k = left[1 + i].shape[0] / float(f.shape[0])
                im = Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), left[1 + i].shape[0]), resample)
                right[i] = np.array(im)
        else:
            right = [f[:, ::-1] for f in left[1:4]]
            mirrored = True
        # Dir8 rows: down, down-right, right, up-right, up, up-left, left, down-left
        rows = [left[0], right[0], right[1], right[2], left[4], left[3], left[2], left[1]]
    painted = cfg["key"] == "magenta"
    anchor = head_center_x if painted else feet_center_x
    walk, walk_missing = load_walk(skin, rows) if painted and not cfg.get("split_src") else (None, [])
    m = cfg["margin"]
    # 8 rows must fit the 4096 px texture limit (ResourceTextureImportSettings maxTextureSize): a taller sheet is downscaled on import,
    # its cells no longer match body.json and the hero draws NOTHING (Sổ lỗi 28/11). Shrink every frame alike (bodyPx follows).
    tallest = max([f.shape[0] for f in rows] + ([f.shape[0] for w in walk for f in w] if walk else []))
    if (tallest + 2 * m) * 8 > MAX_TEX:
        k = (MAX_TEX / 8.0 - 2 * m - 2) / tallest

        def shrink(f):
            return np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), max(1, round(f.shape[0] * k))), Image.LANCZOS))
        rows = [shrink(f) for f in rows]
        walk = [[shrink(f) for f in w] for w in walk] if walk else walk
        print("%s: frames x%.3f to fit 8 rows in %d px" % (skin, k, MAX_TEX))
    figs = list(rows) + ([f for w in walk for f in w] if walk else [])
    half_w = max(max(anchor(f), f.shape[1] - anchor(f)) for f in figs)
    cell_w = int(np.ceil(half_w + m)) * 2
    cell_h = max(f.shape[0] for f in figs) + 2 * m
    feet_y = cell_h - m

    def place(sheet, f, col, row):
        x = col * cell_w + int(round(cell_w / 2.0 - anchor(f)))
        sheet.alpha_composite(Image.fromarray(f, "RGBA"), (x, row * cell_h + feet_y - f.shape[0]))

    sheet = Image.new("RGBA", (cell_w, cell_h * 8), (0, 0, 0, 0))
    for i, f in enumerate(rows):
        place(sheet, f, 0, i)
    front_h = rows[0].shape[0]
    body_px = round(front_h * V3_BODY_PX / V3_FIGURE_PX, 2)

    res_sheet_dir = cfg["sheet_dir"]
    out_png = os.path.join(ROOT, "Assets/Resources", res_sheet_dir, "idle.png")
    os.makedirs(os.path.dirname(out_png), exist_ok=True)
    hair_ramp = None
    heads = []  # (style, name, strip path, mask path) of a skin with hairstyles
    head_anchor = None
    if cfg.get("hair_grey"):
        import baked_hair_dye
        sheet0 = np.array(sheet)
        grey, mask = baked_hair_dye.dye_grey_sheet(sheet0, cell_h, 8)
        hair_ramp = cfg["hair_ramp"]
        styles = cfg.get("hairstyles") or []
        mask_png = out_png[:-4] + "-mask.png"
        if not styles:
            sheet = Image.fromarray(grey, "RGBA")
            Image.fromarray(mask, "RGBA").save(mask_png)
            print("%s: grey hair -> idle-mask.png, hairRamp %s" % (skin, hair_ramp))
        else:
            # hairstyles (Tools/baked_head_swap.py): body without hair + one head strip (+ mask) per style on a fixed head anchor
            import baked_head_swap
            others = []
            for name, src in styles[1:]:
                rows_s = split_rows(cfg, src, skin)
                reg = np.zeros_like(sheet0)
                for i in range(8):
                    reg[i * cell_h:(i + 1) * cell_h] = baked_head_swap.register(sheet0[i * cell_h:(i + 1) * cell_h], rows_s[i])
                others.append(baked_hair_dye.dye_grey_sheet(reg, cell_h, 8))
            body_rgba, strips, mstrips, region = baked_head_swap.swap_sheets(grey, mask, others, cell_h, 8)
            sheet = Image.fromarray(body_rgba, "RGBA")
            if os.path.exists(mask_png):
                os.remove(mask_png)  # the body has no hair left: no body mask
            ys = [np.where(region[i * cell_h:(i + 1) * cell_h].any(1))[0] for i in range(8)]
            head_anchor = (cell_w / 2.0, float(round(np.mean([(y.min() + y.max()) / 2.0 for y in ys if y.size]))))
            for si, (name, _) in enumerate(styles):
                hp = os.path.join(os.path.dirname(out_png), "head-%d.png" % si)
                Image.fromarray(strips[si], "RGBA").save(hp)
                Image.fromarray(mstrips[si], "RGBA").save(hp[:-4] + "-mask.png")
                heads.append((si, name, res_sheet_dir + "/head-%d" % si, res_sheet_dir + "/head-%d-mask" % si))
            print("%s: %d hairstyles -> body idle.png + head-N.png (+ -mask), head anchor %s, hairRamp %s"
                  % (skin, len(styles), head_anchor, hair_ramp))
    sheet.save(out_png)
    anims = [{"name": "idle", "frames": 1}]
    if walk:
        ws = Image.new("RGBA", (cell_w * 8, cell_h * 8), (0, 0, 0, 0))
        for i, fr in enumerate(walk):
            for c, f in enumerate(fr):
                place(ws, f, c, i)
        ws.save(os.path.join(os.path.dirname(out_png), "walk.png"))
        anims.append({"name": "walk", "frames": 8})
        print("%s walk: 8 dirs x 8 frames%s" % (skin, (", nearest drawn dir for " + ", ".join(walk_missing)) if walk_missing else ""))
    data_dir = os.path.join(ROOT, "Assets/Resources/Data/classes/warrior/test-skins", skin)
    os.makedirs(data_dir, exist_ok=True)
    note = ("Warrior test skin '%s' (Tools/build-warrior-trickster-test-skins.py): %s, 8 painted rows, sword + shield baked in, "
            "no hair layer; anims not listed draw the idle frame with the stand-in motion (HeroRenderer.Layered.cs).%s"
            % (skin, "idle + 8-frame walk" if walk else "idle only", " Right rows = left rows mirrored (sword in the left hand)." if mirrored else ""))
    body = {"note": note, "cellW": cell_w, "cellH": cell_h, "feetY": feet_y, "bodyPx": body_px,
            "sheets": res_sheet_dir + "/", "anims": anims, "head": []}
    if head_anchor:  # the head strips are drawn over the body at the same point in every direction (cells as big as the body cell)
        body["head"] = [{"anim": "idle", "dir": i, "f": 0, "x": head_anchor[0], "y": head_anchor[1], "w": 1, "angle": 0} for i in range(8)]
    cls = {"note": note, "body": "Data/classes/warrior/test-skins/%s/body" % skin, "fixedOutfit": True,
           "hair": [], "headgear": [], "weapons": [], "grips": []}
    if heads:
        cls["hair"] = [{"style": si, "name": name, "sheet": sp, "mask": mp, "cellW": cell_w, "cellH": cell_h,
                        "ax": head_anchor[0], "ay": head_anchor[1], "refW": 1} for si, name, sp, mp in heads]
    if hair_ramp:
        cls["hairRamp"] = hair_ramp  # the drawing's own blond (deep, shadow, base, light, line): no dye = the painted look
    with open(os.path.join(data_dir, "body.json"), "w", encoding="utf-8") as fh:
        json.dump(body, fh, indent=1)
    with open(os.path.join(data_dir, "class.json"), "w", encoding="utf-8") as fh:
        json.dump(cls, fh, indent=1)
    print("%s: cell %dx%d feet %d, front figure %d px -> bodyPx %s, right rows %s"
          % (skin, cell_w, cell_h, feet_y, front_h, body_px, "MIRRORED" if mirrored else "painted"))


if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    for s in ([k for k in SKINS if k != "trickster-baked"] if which == "all" else [which]):
        build(s)
