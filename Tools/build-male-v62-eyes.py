"""Iris layer for the shared MALE heads male-v62 (01/12/2026; user: eye colour selectable again with Ctrl+Shift+H, eye colour independent
of the hairstyle). Same model as the female set (HeroLayeredSet face[] entries with forHair, HeroLayeredView face plate over the head,
HeroRecolor on the mask R):
  Sprites/heroes/heads/male-v62/iris-<s>.png       the iris px of head-<s> in neutral grey (alpha = iris weight), 8 cells
  Sprites/heroes/heads/male-v62/iris-<s>-mask.png  R = iris weight
  head-<s>.png itself: the same px turned grey too (no coloured rim under the plate)
Iris = saturated blue (hue 180-265) or green (70-170) blobs of 25+ px inside the face (eye zone), soft anti-aliased rim by saturation;
whites, the dark pupil core (low saturation), white highlights and lash lines stay as drawn.
class.json of warrior / mechanic / archer: face[] = one entry per hair entry (forHair = its index), eyeRamp = the class's approved eye
colour read from its own head before greying (Warrior / Mechanic blue, Archer green), eyeRamps / eyeRampNames = the Warrior list.

usage: python Tools/build-male-v62-eyes.py install ROOT     (run AFTER build-male-v62-skins.py and build-archer-v62-skin.py install)
       python Tools/build-male-v62-eyes.py check ROOT OUT.png
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import baked_hair_dye as dye  # noqa: E402
import warrior_v6_layered_cells as C  # noqa: E402

ROOT = C.ROOT
HEADS = "Sprites/heroes/heads/male-v62/"
CW, CH = 406, 510
OWN = {"warrior": 0, "mechanic": 2, "archer": 3}
WARRIOR_REPO = os.path.join(ROOT, "Assets/Resources/Data/classes/warrior/test-skins/trickster-baked/class.json")


def iris_weight(cell):
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    a = cell[..., 3] > 128
    sk = C.skin(cell) & a
    lab, n = ndimage.label(sk)
    if not n:
        return np.zeros(a.shape, np.float32)
    sz = ndimage.sum(sk, lab, range(1, n + 1))
    face = ndimage.binary_fill_holes(ndimage.binary_closing(lab == (int(np.argmax(sz)) + 1), iterations=6))
    face = ndimage.binary_dilation(face, iterations=2)
    col = ((hue >= 180) & (hue <= 265)) | ((hue >= 70) & (hue <= 170))
    core = a & col & (sat > 0.35) & (val > 0.12)  # hair is grey, goggles orange: no face mask needed (the skin blob missed the eyes)
    lab2, n2 = ndimage.label(core)
    if n2:
        sizes = ndimage.sum(core, lab2, range(1, n2 + 1))
        core = np.isin(lab2, np.where((sizes >= 25) & (sizes <= 2500))[0] + 1)
    soft = col & (sat > 0.10) & a
    w = core.astype(np.float32)
    rim = ndimage.binary_dilation(core, iterations=3) & ~core & soft
    w[rim] = np.clip((sat[rim] - 0.10) / 0.20, 0, 1)
    return w


def ramp_of(cell, w):
    """eyeRamp csv ("deep,shadow,base,light,line") of the drawn iris colours at each Ramp5 knot."""
    m = w > 0.9
    rgb = cell[..., :3][m].astype(np.float32) / 255.0
    if len(rgb) < 20:
        return None
    g = dye.luma(rgb)
    tones = []
    for k in dye.KNOTS:
        sel = np.abs(g - k) < 0.08
        tones.append(np.median(rgb[sel], 0) if sel.sum() > 5 else None)
    fill = [t for t in tones if t is not None]
    tones = [t if t is not None else fill[min(i, len(fill) - 1)] for i, t in enumerate(tones)]
    line, deep, shadow, base, light = tones
    hx = lambda t: "#%02X%02X%02X" % tuple(int(round(min(1, v) * 255)) for v in t)
    return ",".join(hx(t) for t in (deep, shadow, base, light, line))


def process(res):
    """Writes iris-<s>(-mask) and greys head-<s> irises; returns {s: eyeRamp of its dir-0 iris}."""
    ramps = {}
    for s in range(4):
        hp = os.path.join(res, HEADS, "head-%d.png" % s)
        ip = os.path.join(res, HEADS, "iris-%d.png" % s)
        if not os.path.exists(hp):
            continue
        head = np.array(Image.open(hp).convert("RGBA"))
        done = os.path.exists(ip) and os.path.getmtime(ip) >= os.path.getmtime(hp)
        plate = np.zeros_like(head)
        mask = np.zeros_like(head)
        mask[..., 3] = 255
        if done:  # head already greyed by an earlier run: keep its plate
            plate = np.array(Image.open(ip).convert("RGBA"))
            mask = np.array(Image.open(ip.replace(".png", "-mask.png")).convert("RGBA"))
            ramps[s] = json.load(open(ip.replace(".png", ".json"), encoding="utf-8"))["eyeRamp"]
            continue
        for d in range(8):
            cell = head[:, d * CW:(d + 1) * CW]
            w = iris_weight(cell)
            if d == 0:
                ramps[s] = ramp_of(cell, w)
            rgb = cell[..., :3].astype(np.float32)
            grey = (rgb @ np.array([0.299, 0.587, 0.114], np.float32))[..., None].repeat(3, -1)
            ww = w[..., None]
            cell[..., :3] = (rgb * (1 - ww) + grey * ww).clip(0, 255).astype(np.uint8)
            pc = plate[:, d * CW:(d + 1) * CW]
            pc[..., :3] = grey.clip(0, 255).astype(np.uint8)
            pc[..., 3] = (w * (cell[..., 3] / 255.0) * 255 + 0.5).astype(np.uint8)
            mask[:, d * CW:(d + 1) * CW, 0] = (w * 255 + 0.5).astype(np.uint8)
        Image.fromarray(head).save(hp)
        Image.fromarray(plate).save(ip)
        Image.fromarray(mask).save(ip.replace(".png", "-mask.png"))
        with open(ip.replace(".png", ".json"), "w", encoding="utf-8") as fh:
            json.dump({"eyeRamp": ramps[s], "note": "drawn iris colour of head-%d dir 0 (Tools/build-male-v62-eyes.py)" % s}, fh)
    return ramps


CLASS_COPIES = ["Sprites/classes/archer/body/trickster-baked/heads/"]  # Archer-only neck-trimmed copies of the shared heads (archer_v62_neck_trim)


def grey_copies(res):
    """Class copies of the shared heads (same cells): their irises greyed in place (idempotent: grey irises are not found again); the
    shared iris plates draw over them."""
    for rel in CLASS_COPIES:
        for s in range(4):
            p = os.path.join(res, rel, "head-%d.png" % s)
            if not os.path.exists(p):
                continue
            head = np.array(Image.open(p).convert("RGBA"))
            n = 0
            for d in range(8):
                cell = head[:, d * CW:(d + 1) * CW]
                w = iris_weight(cell)
                n += int((w > 0.5).sum())
                rgb = cell[..., :3].astype(np.float32)
                grey = (rgb @ np.array([0.299, 0.587, 0.114], np.float32))[..., None].repeat(3, -1)
                cell[..., :3] = (rgb * (1 - w[..., None]) + grey * w[..., None]).clip(0, 255).astype(np.uint8)
            Image.fromarray(head).save(p)
            print("greyed", rel + "head-%d" % s, n, "px")


def install(res):
    ramps = process(res)
    grey_copies(res)
    with open(WARRIOR_REPO, encoding="utf-8") as fh:
        wr = json.load(fh)
    for cls in OWN:
        p = os.path.join(res, "Data/classes/%s/test-skins/trickster-baked/class.json" % cls)
        with open(p, encoding="utf-8") as fh:
            cj = json.load(fh)
        own = ramps.get(OWN[cls])
        faces = []
        for i, h in enumerate(cj["hair"]):
            s = int(h["sheet"].rsplit("-", 1)[-1])
            faces.append({"style": 0, "forHair": i, "name": "Default", "gender": "male", "sheet": HEADS + "iris-%d" % s,
                          "mask": HEADS + "iris-%d-mask" % s, "eyeRamp": own, "cellW": CW, "cellH": CH, "ax": h["ax"], "ay": h["ay"], "refW": 1})
        cj["face"] = faces
        cj["defaultFace"] = 0
        cj["eyeRamps"] = wr.get("eyeRamps", [])
        cj["eyeRampNames"] = wr.get("eyeRampNames", [])
        with open(p, "w", encoding="utf-8") as fh:
            json.dump(cj, fh, indent=1)
        print(cls, "eyeRamp (own) =", own, "faces", len(faces))


def check(res, out_png, ramp_ids=(None, 6, 9)):
    """Zoomed eyes: head + plate recoloured like HeroRecolor, 4 styles x dirs 0 / 1 / 6, 3 eye colours (None = each style's own)."""
    with open(WARRIOR_REPO, encoding="utf-8") as fh:
        eye = json.load(fh)["eyeRamps"]
    tiles = []
    for s in range(4):
        hp = os.path.join(res, HEADS, "head-%d.png" % s)
        if not os.path.exists(hp):
            continue
        head = np.array(Image.open(hp).convert("RGBA"))
        plate = np.array(Image.open(os.path.join(res, HEADS, "iris-%d.png" % s)).convert("RGBA"))
        mask = np.array(Image.open(os.path.join(res, HEADS, "iris-%d-mask.png" % s)).convert("RGBA"))
        own = json.load(open(os.path.join(res, HEADS, "iris-%d.json" % s), encoding="utf-8"))["eyeRamp"]
        row = []
        for rid in ramp_ids:
            tones = dye.ramp_tones(own if rid is None else eye[rid])
            for d in (0, 1, 6):
                sl = slice(d * CW, (d + 1) * CW)
                c = Image.new("RGBA", (CW, CH), (214, 196, 160, 255))
                c.alpha_composite(Image.fromarray(head[:, sl]))
                c.alpha_composite(Image.fromarray(dye.recolour(plate[:, sl], mask[:, sl], tones)))
                t = c.crop((120, 190, 290, 270)).resize((340, 160), Image.NEAREST)
                row.append(t)
        tiles.append(row)
    out = Image.new("RGB", (340 * len(tiles[0]), 160 * len(tiles)), (0, 0, 0))
    for r, row in enumerate(tiles):
        for i, t in enumerate(row):
            out.paste(t.convert("RGB"), (i * 340, r * 160))
    out.save(out_png)
    print("wrote", out_png)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    res = os.path.join(sys.argv[2], "Assets/Resources") if len(sys.argv) > 2 else None
    if cmd == "install":
        install(res)
    elif cmd == "check":
        check(res, sys.argv[3])
    else:
        print(__doc__)
