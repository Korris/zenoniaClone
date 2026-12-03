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
                                       ["Swept", os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/hair1/grey")]],
                        # faces (Ctrl+H): [name, folder]; face 0 = the approved face; others = the approved grey frames edited by ChatGPT into a
                        # BALD head with the new face (blue key irises): down.png / left4.png / right3.png / up-right.png / up-left.png
                        # TEMPLATE-FIRST (29/11): replaces hairstyles / faces above when present
                        "template": {"template": os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/template"),
                                     "body": os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/template-body"),
                                     "gear": {"sword_scale": 1.0},
                                     # WHOLE HEADS (30/11, user: no layer extracted by subtracting the template, the edges tore): one ChatGPT
                                     # drawing of hair + face together per (face, hairstyle) pair, folder heads/f<face>h<hair>/ (down, right3,
                                     # left4, up-right, up-left). mirror: left dirs = flipped right dirs (only symmetric hairstyles)
                                     "hair_names": ["Spiky", "Swept"], "faces_shipped": [["Original", "o"]],  # user 30/11 (final): the ORIGINAL approved face (bandage removed), no face swap; f0 / f1 art kept
                                     "heads": os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/heads"),
                                     "mirror_hair": {"Spiky": False, "Swept": False}},
                        "faces": [["Determined", None],
                                  ["Friendly", os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-baked/face1")]]},
}


SHARED_HEADS = "Sprites/heroes/heads/male-v1"  # shared hero heads (30/11), relative to Assets/Resources


def bsh_neck_ext():
    import baked_shared_head
    return baked_shared_head.NECK_EXT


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
    frame_k = 1.0
    tallest = max([f.shape[0] for f in rows] + ([f.shape[0] for w in walk for f in w] if walk else []))
    if (tallest + 2 * m) * 8 > MAX_TEX:
        k = (MAX_TEX / 8.0 - 2 * m - 2) / tallest

        def shrink(f):
            return np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), max(1, round(f.shape[0] * k))), Image.LANCZOS))
        rows = [shrink(f) for f in rows]
        walk = [[shrink(f) for f in w] for w in walk] if walk else walk
        print("%s: frames x%.3f to fit 8 rows in %d px" % (skin, k, MAX_TEX))
        frame_k = k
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
    heads = []  # (style, name, strip path, mask path, base strip path) of a skin with hairstyles
    face_entries = []
    gear_weapons, gear_grips = [], []  # template-first baked skin: swappable sword / shield (Tools/baked_gear.py)
    head_anchor = None
    necks = None  # per Dir8 neck anchor (x, y) in cell px: where the head attaches (body frame) = the attach point in every head image
    if cfg.get("template"):
        # TEMPLATE-FIRST head (29/11, Tools/baked_template_head.py): every layer drawn by ChatGPT on one bald featureless template head
        import baked_template_head as bth
        import baked_face_swap
        tcfg = cfg["template"]
        sheet0 = np.array(sheet)
        T, Bd, cuts = bth.template_cells(sheet0, cell_h, split_rows(cfg, tcfg["template"], skin),
                                         split_rows(cfg, tcfg["body"], skin) if tcfg.get("body") else None)
        MH = bth.mirrored_heads(T, cuts)
        body_rgba, tmpl = bth.body_and_template(sheet0, T, cuts, cell_h, Bd, MH)
        if os.environ.get("BAKED_DEBUG"):
            np.save(os.path.join(os.environ["BAKED_DEBUG"], "T.npy"), np.concatenate(Bd, 0))
            np.save(os.path.join(os.environ["BAKED_DEBUG"], "sheet0.npy"), np.concatenate(T, 0))
            np.save(os.path.join(os.environ["BAKED_DEBUG"], "cuts.npy"), np.array(cuts))
        sheet = Image.fromarray(body_rgba, "RGBA")
        hair_ramp = cfg["hair_ramp"]
        d = os.path.dirname(out_png)
        for stale in os.listdir(d):  # outputs of the old template-diff layers (head-template, head-N, face-N)
            if stale.startswith(("head-", "face-", "idle-mask")) and stale.endswith((".png", ".png.meta")):
                try:
                    os.remove(os.path.join(d, stale))
                except OSError:  # Unity holds it open: harmless, nothing references it any more
                    print("%s: could not remove stale %s" % (skin, stale))
        head_anchor = (cell_w / 2.0, float(round(np.mean(cuts) / 2.0)))
        # neck anchor (30/11, coordinator: body anims drawn ONCE headless + one neck anchor per frame; the combo heads are reused): the cut row
        # under the chin and the middle of the body's opaque run on it. Heads are drawn in body-sized cells, so a head placed with its neck
        # anchor on a frame's neck anchor sits exactly as in idle.
        necks = []
        for i in range(8):
            row = body_rgba[i * cell_h + cuts[i] + 1, :, 3] > 128
            xs = np.where(row)[0]
            necks.append([round(float((xs.min() + xs.max()) / 2.0), 1) if xs.size else cell_w / 2.0, int(cuts[i])])
        report = {"necks": necks, "mirror_iou": {str(i): round(float(MH[i][3]), 3) for i in MH}, "cuts": cuts, "head_align_err": {}}
        q = baked_face_swap.modular_iris_quantiles()
        all_seams = []
        head_masks = []
        drawings = []  # per hairstyle: (colour drawing sheet, hair mask sheet) the head was cut from
        face_ref = None
        for fi, (fname, fsrc) in enumerate(tcfg["faces_shipped"]):
            for si, hname in enumerate(tcfg["hair_names"]):
                folder = os.path.join(tcfg["heads"], "%sh%d" % (fsrc, si))
                h, hm, plate, pm, framp, errs = bth.whole_heads(sheet0, T, cuts, cell_h, split_rows(cfg, folder, skin), q, MH,
                                                                tcfg["mirror_hair"].get(hname, False), Bd, face_ref)
                if face_ref is None:
                    face_ref = bth.whole_heads.features  # the first head (hairstyle 0) = the face size / place every head is matched to
                tag = "%sh%d" % (fsrc, si)
                report.setdefault("face_fit", {})[tag] = bth.whole_heads.fits
                all_seams.append(bth.whole_heads.seams)
                report.setdefault("seams", {})[tag] = [[int(v) for v in sm] for sm in bth.whole_heads.seams]
                hmc = hm.copy()
                hmc[..., 3] = h[..., 3]
                head_masks.append(hmc)
                drawings.append((bth.whole_heads.full, bth.whole_heads.hair))
                # SHARED head standard (30/11): every class uses these heads, Sprites/heroes/heads/male-v1/ (docs/sprite-rules.md item 10)
                hd = os.path.join(ROOT, "Assets/Resources", SHARED_HEADS)
                os.makedirs(hd, exist_ok=True)
                for nm, arr in (("head-%d" % si, h), ("head-%d-mask" % si, hm), ("iris-%d" % si, plate), ("iris-%d-mask" % si, pm)):
                    Image.fromarray(bth.hs.to_strip(arr, cell_h), "RGBA").save(os.path.join(hd, nm + ".png"))
                heads.append({"style": si, "forFace": fi, "name": hname, "sheet": SHARED_HEADS + "/head-%d" % si, "mask": SHARED_HEADS + "/head-%d-mask" % si,
                              "neck": necks})
                face_entries.append({"style": fi, "forHair": si, "name": fname, "gender": "male", "sheet": SHARED_HEADS + "/iris-%d" % si,
                                     "mask": SHARED_HEADS + "/iris-%d-mask" % si, "eyeRamp": framp,
                                     "cellW": cell_w, "cellH": cell_h, "ax": head_anchor[0], "ay": head_anchor[1], "refW": 1})
                report["head_align_err"][tag] = [round(float(e), 1) for e in errs]
        # body = the weaponless body below the cut + its own collar; collar overlay (drawn over the head) = the collar px in front of the neck
        # except where any head has hair (shared head standard 30/11, Tools/baked_shared_head.py)
        import baked_shared_head as bsh
        collar = np.zeros_like(body_rgba)
        for i in range(8):
            sl = slice(i * cell_h, (i + 1) * cell_h)
            hair_any = np.zeros((cell_h, cell_w), bool)
            for hp in head_masks:
                hair_any |= (hp[sl][..., 0] >= 128) & (hp[sl][..., 3] > 0)
            # the approved drawing's own hood above the cut (hairstyle 0), the other hairstyles' hood where their hair is shorter
            regs = [(fs_[sl], bsh.head_region(fs_[sl], cuts[i], hs_[sl])) for fs_, hs_ in drawings]
            heads_a = np.zeros((cell_h, cell_w), bool)
            for hp in head_masks:
                heads_a |= hp[sl][..., 3] > 128
            b0, c0 = bsh.body_and_collar(Bd[i], cuts[i], hair_any, regs[0][0], regs[0][1], necks[i][0], regs[1:], heads_a)
            body_rgba[sl] = b0
            collar[sl] = c0
        os.makedirs(os.path.join(d, "collar"), exist_ok=True)
        Image.fromarray(collar, "RGBA").save(os.path.join(d, "collar", "idle.png"))
        sheet = Image.fromarray(body_rgba, "RGBA")
        if tcfg.get("gear") and not os.environ.get("BAKED_NOGEAR"):
            # swappable sword (10 tiers) + shields (Tools/baked_gear.py): grips measured from the old painted frames vs the weaponless body
            import baked_gear as bg
            # per Dir8: right fist of the weaponless body (sword grip), sword angle (clockwise from tip-up, from the old painted sword),
            # sword in front (near hand, the band under the fist cleared); shield centre / size / front (left hand) measured on the template
            G = bg.GRIPS
            an = [{"sword": {"grip": G[i][0], "angle": G[i][1], "front": G[i][2]}, "shield": {"box": G[i][3], "front": G[i][4]}} for i in range(8)]
            sw = bg.swords()
            reach = 0.0
            k = frame_k / 0.404 * tcfg["gear"].get("sword_scale", 1.0)  # tiers.json is at the 0.404 source scale; this sheet's frames use cell_scale_k
            wdir = os.path.join(ROOT, "Assets/Resources/Sprites/classes/warrior/weapons/trickster-baked")
            os.makedirs(wdir, exist_ok=True)
            rel = "Sprites/classes/warrior/weapons/trickster-baked/"
            for ti, (art, (gx, gy), meta) in enumerate(sw):
                a = bg.resize(art, k)
                # the fist is ~2 x GUARD_CLEAR px tall: the grip point sits GUARD_CLEAR below the guard (the wrap top) so big guards (t6-t9)
                # clear the fist instead of lying on the fingers (coordinator 29/11)
                gy = min(max(gy, meta["grip_top_y"] + bg.GUARD_CLEAR / k), meta["grip_bottom_y"])
                g = (gx * a.shape[1] / art.shape[1], gy * a.shape[0] / art.shape[0])
                Image.fromarray(a, "RGBA").save(os.path.join(wdir, "sword-t%d.png" % ti))
                fr = a.copy()
                fr[max(0, int(g[1] - bg.GUARD_CLEAR + 1)):int(g[1] + bg.FIST_BAND)] = 0  # front view: the fist covers grip; the guard starts at its top edge
                Image.fromarray(fr, "RGBA").save(os.path.join(wdir, "sword-t%d-front.png" % ti))
                gear_weapons.append({"part": "weapon", "sheet": rel + "sword-t%d" % ti, "gx": round(g[0], 1), "gy": round(g[1], 1), "overHand": False, "view": 0, "item": ti})
                gear_weapons.append({"part": "weapon", "sheet": rel + "sword-t%d-front" % ti, "gx": round(g[0], 1), "gy": round(g[1], 1), "overHand": False, "view": 1, "item": ti})
            for i in range(8):
                swi = an[i].get("sword")
                if swi:
                    gear_grips.append({"part": "weapon", "anim": "idle", "dir": i, "f": 0, "x": round(swi["grip"][0], 1), "y": round(swi["grip"][1], 1),
                                       "angle": round(swi["angle"], 1), "behind": not swi["front"], "flip": False, "view": 1 if swi["front"] else 0})
            shs = bg.shields()
            for si, sart in enumerate(shs):
                for i in range(8):
                    shi = an[i].get("shield")
                    if not shi:
                        continue
                    x0, y0, x1, y1 = shi["box"]
                    a = np.array(Image.fromarray(sart, "RGBA").resize((x1 - x0, y1 - y0), Image.LANCZOS))
                    Image.fromarray(a, "RGBA").save(os.path.join(wdir, "shield-%d-d%d.png" % (si, i)))
                    gear_weapons.append({"part": "offhand", "sheet": rel + "shield-%d-d%d" % (si, i), "gx": a.shape[1] / 2.0, "gy": a.shape[0] / 2.0,
                                         "overHand": bool(shi["front"]), "view": i + 1, "item": si})
            for i in range(8):
                shi = an[i].get("shield")
                if shi:
                    x0, y0, x1, y1 = shi["box"]
                    gear_grips.append({"part": "offhand", "anim": "idle", "dir": i, "f": 0, "x": (x0 + x1) / 2.0, "y": (y0 + y1) / 2.0,
                                       "angle": 0, "behind": not shi["front"], "flip": False, "view": i + 1})
            report["gear"] = [{kk: (vv if not isinstance(vv, dict) else {a2: (round(float(b2), 1) if isinstance(b2, (float, np.floating)) else b2) for a2, b2 in vv.items()})
                               for kk, vv in an[i].items() if kk in ("sword", "shield")} for i in range(8)]
            report["sword_scale_k"] = round(k, 3)
            report["sword_reach_px"] = round(reach, 1)
        # heads.json of the shared set: what a class body needs to wear these heads
        with open(os.path.join(ROOT, "Assets/Resources", SHARED_HEADS, "heads.json"), "w", encoding="utf-8") as fh:
            json.dump({"note": "Shared male hero heads (docs/sprite-rules.md item 10 'Đầu dùng chung'): 8 cells of cellW x cellH (Dir8: down, down-right, "
                               "right, up-right, up, up-left, left, down-left), head + hair + neck skin only (grey hair: R of head-N-mask = hair + brows; "
                               "iris-N = the irises of head-N, grey, R of iris-N-mask = iris weight). neck[d] = [x, y] cell px where the head attaches: "
                               "a body frame puts its neck point there (body.json head[].neckX / neckY). cut[d] = chin row; the neck skin goes "
                               "neckExt rows below it (the body's collar must cover it). skullPx = skull width in cell px. Built by "
                               "Tools/build-warrior-trickster-test-skins.py trickster-baked from the approved Warrior frames.",
                       "cellW": cell_w, "cellH": cell_h, "bodyPx": body_px, "feetY": feet_y, "skullPx": round(0.32 * cell_w),
                       "neck": necks, "cut": [int(c) for c in cuts], "neckExt": bsh_neck_ext(),
                       "styles": [{"style": hd_["style"], "name": hd_["name"], "sheet": hd_["sheet"], "mask": hd_["mask"],
                                   "iris": SHARED_HEADS + "/iris-%d" % hd_["style"], "irisMask": SHARED_HEADS + "/iris-%d-mask" % hd_["style"]}
                                  for hd_ in heads if isinstance(hd_, dict)],
                       "eyeRamp": face_entries[0]["eyeRamp"] if face_entries else None, "hairRamp": hair_ramp}, fh, indent=1)
        with open(os.path.join(ROOT, "Tools", "baked-template-build-report.json"), "w", encoding="utf-8") as fh:
            json.dump(report, fh, indent=1)
        print("%s: WHOLE heads: %d faces x %d hairstyles, cuts %s" % (skin, len(tcfg["faces_shipped"]), len(tcfg["hair_names"]), cuts))
    elif cfg.get("hair_grey"):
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
            face_cfg = cfg.get("faces") or []
            if face_cfg:
                # faces (Tools/baked_face_swap.py): head base (hairBack) < face plate (face) < hair overlay (hair); face 0 = the approved face
                import baked_face_swap
                faces = []
                for fname, fsrc in face_cfg[1:]:
                    rows_f = split_rows(cfg, fsrc, skin)
                    reg = np.zeros_like(sheet0)
                    for i in range(8):
                        sl = slice(i * cell_h, (i + 1) * cell_h)
                        c = baked_head_swap.register(sheet0[sl], rows_f[i])
                        reg[sl] = baked_face_swap.fit_face(grey[sl], c, region[sl])
                    faces.append(reg)
                    if os.environ.get('BAKED_DEBUG'):
                        Image.fromarray(reg, 'RGBA').save(os.path.join(os.environ['BAKED_DEBUG'], 'face-reg-%s.png' % fname))
                        Image.fromarray(grey, 'RGBA').save(os.path.join(os.environ['BAKED_DEBUG'], 'grey0.png'))
                fitted = baked_head_swap.swap_sheets.fitted
                hreg = baked_head_swap.swap_sheets.head_region
                plates, pmasks, framps, hair_only, dbgP = baked_face_swap.build_faces(
                    grey, [g for g, _ in fitted], [m for _, m in fitted], faces, region, cell_h, 8)
                if os.environ.get('BAKED_DEBUG'):
                    dbg = np.zeros(region.shape + (3,), np.uint8); dbg[region] = (80, 80, 80); dbg[hair_only[0]] |= np.array([0, 0, 200], np.uint8); dbg[hair_only[1]] |= np.array([0, 200, 0], np.uint8); dbg[dbgP] = (255, 200, 0)
                    Image.fromarray(baked_head_swap.to_strip(dbg, cell_h)).save(os.path.join(os.environ['BAKED_DEBUG'], 'P.png'))
                for fi, (fname, _) in enumerate(face_cfg):
                    fp = os.path.join(os.path.dirname(out_png), "face-%d.png" % fi)
                    Image.fromarray(baked_head_swap.to_strip(plates[fi], cell_h), "RGBA").save(fp)
                    Image.fromarray(baked_head_swap.to_strip(pmasks[fi], cell_h), "RGBA").save(fp[:-4] + "-mask.png")
                    face_entries.append({"style": fi, "name": fname, "gender": "male", "sheet": res_sheet_dir + "/face-%d" % fi,
                                         "mask": res_sheet_dir + "/face-%d-mask" % fi, "eyeRamp": framps[fi] or framps[0],
                                         "cellW": cell_w, "cellH": cell_h, "ax": head_anchor[0], "ay": head_anchor[1], "refW": 1})
                for si, (g, m) in enumerate(fitted):  # hair overlay = head pixels of hair only (no brows), on the head region
                    ov = g.copy()
                    keep = hair_only[si] & hreg & (ov[..., 3] > 0)
                    from scipy import ndimage as _nd
                    for i in range(8):  # stray specks of the hair mask far from the hair (dots above the head)
                        sl = slice(i * cell_h, (i + 1) * cell_h)
                        lab, n = _nd.label(keep[sl], np.ones((3, 3)))
                        if n > 1:
                            sizes = _nd.sum(keep[sl], lab, range(1, n + 1))
                            keep[sl] &= np.isin(lab, np.where(sizes >= 30)[0] + 1)
                    ov[..., 3] = np.where(keep, ov[..., 3], 0)
                    om = m.copy()
                    om[..., 0] = np.where(hair_only[si] & hreg, om[..., 0], 0)
                    hp = os.path.join(os.path.dirname(out_png), "head-%d-hair.png" % si)
                    Image.fromarray(baked_head_swap.to_strip(ov, cell_h), "RGBA").save(hp)
                    Image.fromarray(baked_head_swap.to_strip(om, cell_h), "RGBA").save(hp[:-4] + "-mask.png")
                print("%s: %d faces x %d hairstyles (face-N, head-N-hair), eyeRamps %s" % (skin, len(face_cfg), len(styles), framps))
            for si, (name, _) in enumerate(styles):
                hp = os.path.join(os.path.dirname(out_png), "head-%d.png" % si)
                Image.fromarray(strips[si], "RGBA").save(hp)
                Image.fromarray(mstrips[si], "RGBA").save(hp[:-4] + "-mask.png")
                if face_entries:  # base head under the face plate (hairBack), hair overlay on top (hair)
                    heads.append((si, name, res_sheet_dir + "/head-%d-hair" % si, res_sheet_dir + "/head-%d-hair-mask" % si,
                                  res_sheet_dir + "/head-%d" % si))
                else:
                    heads.append((si, name, res_sheet_dir + "/head-%d" % si, res_sheet_dir + "/head-%d-mask" % si, None))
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
        body["head"] = [dict({"anim": "idle", "dir": i, "f": 0, "x": head_anchor[0], "y": head_anchor[1], "w": 1, "angle": 0},
                             **({"neckX": necks[i][0], "neckY": necks[i][1]} if necks else {})) for i in range(8)]
    cls = {"note": note, "body": "Data/classes/warrior/test-skins/%s/body" % skin, "fixedOutfit": True,
           "hair": [], "headgear": [], "weapons": [], "grips": []}
    if heads:
        heads = [hd if isinstance(hd, dict) else dict({"style": hd[0], "name": hd[1], "sheet": hd[2], "mask": hd[3]},
                                                       **({"backSheet": hd[4]} if hd[4] else {})) for hd in heads]
        cls["hair"] = [dict(hd, cellW=cell_w, cellH=cell_h, ax=head_anchor[0], ay=head_anchor[1], refW=1) for hd in heads]
    if gear_weapons:
        cls["weapons"], cls["grips"] = gear_weapons, gear_grips
        cls["fixedOutfit"] = True
    if face_entries:
        cls["face"] = face_entries
        cls["defaultFace"] = 0
        with open(os.path.join(ROOT, "Assets/Resources/Data/classes/warrior/test-skins/trickster-modular/class.json"), encoding="utf-8") as fh:
            mod = json.load(fh)  # the 8 eye colours of the modular faces (Ctrl+Shift+H)
        cls["eyeRamps"], cls["eyeRampNames"] = mod["eyeRamps"], mod["eyeRampNames"]
        if cfg.get("template"):  # 30/11 user: the eye palette = the hair palette (same count, colours, order)
            with open(os.path.join(ROOT, "Assets/Resources/Data/hero-layered/palettes.json"), encoding="utf-8") as fh:
                pal = json.load(fh)
            cls["eyeRamps"] = pal["hairRamps"]
            cls["eyeRampNames"] = [n.title() for n in pal["hairNames"]]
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
