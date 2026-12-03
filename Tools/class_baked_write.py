"""Install + check of the baked class skins (Tools/build-class-baked-skins.py `write` / `check`, 30/11/2026).

Heads: the SHARED Warrior heads. hair[] / face[] / eyeRamps / hairRamp are copied from the Warrior skin's class.json at write time, so the
class follows wherever the Warrior heads live (shared head standard, docs/sprite-rules.md item 10): re-run `write` after the heads move.
Each Dir8 head is placed at the Warrior head anchor + this body's bald-head offset (body.json head x / y, neckX / neckY).
Out: Sprites/classes/<cls>/body/trickster-baked/{idle.png, collar/idle.png}, Sprites/classes/<cls>/weapons/trickster-baked/<item>[-front].png,
Data/classes/<cls>/test-skins/trickster-baked/{body,class}.json.
"""
import json
import os

import numpy as np
from PIL import Image

import baked_hair_dye as dye
import class_baked_body as CB
import class_baked_gear as CG

ROOT = CG.ROOT
RES = os.path.join(ROOT, "Assets/Resources")
WARRIOR = "Data/classes/warrior/test-skins/trickster-baked/"


def _json(rel):
    with open(os.path.join(RES, rel + ".json"), encoding="utf-8") as fh:
        return json.load(fh)


def _png(rel):
    p = os.path.join(RES, rel + ".png")
    return np.array(Image.open(p).convert("RGBA")) if os.path.exists(p) else None


def head_cell(rel, d, cw, ch):
    """Dir d cell of a head strip (8 cells in a row, or 8 rows)."""
    a = _png(rel)
    if a is None:
        return np.zeros((ch, cw, 4), np.uint8)
    return a[:, d * cw:(d + 1) * cw] if a.shape[1] >= 8 * cw else a[d * ch:(d + 1) * ch]


def shift(a, dx, dy):
    return np.roll(np.roll(a, dy, 0), dx, 1)


def write(cls, cells, ref):
    wb, wc = _json(WARRIOR + "body"), _json(WARRIOR + "class")
    cw, ch = int(ref["cell_w"]), int(ref["cell_h"])
    assert (cw, ch) == (wb["cellW"], wb["cellH"]), "Warrior cell changed: %s" % ((wb["cellW"], wb["cellH"]),)
    sheets = "Sprites/classes/%s/body/trickster-baked/" % cls
    os.makedirs(os.path.join(RES, sheets, "collar"), exist_ok=True)
    body_s = np.zeros((ch * 8, cw, 4), np.uint8)
    col_s = np.zeros_like(body_s)
    heads = []
    with_head = os.path.exists(os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-baked/body-head/right3.png"))
    for d in range(8):
        cell, (dx, dy), _ = cells[d]
        wh = next(h for h in wb["head"] if h["anim"] == "idle" and h["dir"] == d)
        cut = int(wh.get("neckY", ref["cuts"][d])) + dy
        alpha = np.zeros((ch, cw), bool)
        hair = np.zeros((ch, cw), bool)
        for h in wc["hair"]:
            hc = shift(head_cell(h["sheet"], d, cw, ch), dx, dy)
            m = shift(head_cell(h["mask"], d, cw, ch), dx, dy) if h.get("mask") else hc
            alpha |= hc[..., 3] > 40
            hrgb = hc[..., :3].astype(np.float32)
            hsat = (hrgb.max(-1) - hrgb.min(-1)) / np.maximum(hrgb.max(-1), 1.0)
            hair |= (m[..., 0] > 128) & (hc[..., 3] > 40) & (hsat < 0.2)  # real (grey) hair, not the neck strip's dark speckles
        b, c = CB.split(cell, cut, alpha, hair, with_head, d in (0, 1, 2, 6, 7))
        body_s[d * ch:(d + 1) * ch] = b
        col_s[d * ch:(d + 1) * ch] = c
        heads.append(dict(wh, x=wh["x"] + dx, y=wh["y"] + dy,
                          **({"neckX": wh["neckX"] + dx, "neckY": wh["neckY"] + dy} if "neckX" in wh else {})))
    Image.fromarray(body_s).save(os.path.join(RES, sheets, "idle.png"))
    Image.fromarray(col_s).save(os.path.join(RES, sheets, "collar", "idle.png"))
    # weapon
    fist = CG.fists(cls, [c[0] for c in cells])
    wrel = "Sprites/classes/%s/weapons/trickster-baked/" % cls
    os.makedirs(os.path.join(RES, wrel), exist_ok=True)
    weapons = []
    it = CG.ITEMS[cls]
    for view, (a, (gx, gy)) in CG.views(cls).items():
        name = it["name"] + ("" if view == 0 else "-front")
        Image.fromarray(a).save(os.path.join(RES, wrel, name + ".png"))
        weapons.append({"part": it["part"], "sheet": wrel + name, "gx": round(gx, 1), "gy": round(gy, 1), "overHand": False, "view": view})
    data = "Data/classes/%s/test-skins/trickster-baked/" % cls
    os.makedirs(os.path.join(RES, data), exist_ok=True)
    note = ("%s test skin 'trickster-baked' (Tools/build-class-baked-skins.py): idle 8 painted dirs, class body drawn on the Warrior bald "
            "template + the SHARED Warrior heads (copied from %sclass.json) + %s layer; collar/ = the body's collar over the head's neck."
            % (cls.title(), WARRIOR, it["name"]))
    body = {"note": note, "cellW": cw, "cellH": ch, "feetY": wb["feetY"], "bodyPx": wb["bodyPx"], "sheets": sheets,
            "anims": [{"name": "idle", "frames": 1}], "head": heads}
    out = {"note": note, "body": data + "body", "fixedOutfit": True, "headgear": [], "weapons": weapons, "grips": CG.grips(cls, fist)}
    for k in ("hair", "face", "defaultFace", "eyeRamps", "eyeRampNames", "hairRamp"):
        if k in wc:
            out[k] = wc[k]
    for k, v in (("body", body), ("class", out)):
        with open(os.path.join(RES, data, k + ".json"), "w", encoding="utf-8") as fh:
            json.dump(v, fh, indent=1)
    print("%s: wrote %sidle.png (+ collar), %s, fists %s" % (cls, sheets, [w["sheet"] for w in weapons], fist))


def place(canvas, art, gx, gy, x, y, angle, flip):
    """Item art with its grip (gx, gy) on cell point (x, y), rotated `angle` degrees clockwise from upright (as HeroLayeredView)."""
    im = Image.fromarray(art[:, ::-1] if flip else art)
    if flip:
        gx = art.shape[1] - gx
    pad = int(np.hypot(*art.shape[:2])) + 4
    big = Image.new("RGBA", (pad * 2, pad * 2))
    big.alpha_composite(im, (int(round(pad - gx)), int(round(pad - gy))))
    big = big.rotate(-angle, resample=Image.BICUBIC, center=(pad, pad))
    _paste(canvas, big, int(round(x - pad)), int(round(y - pad)))


def _paste(canvas, im, x, y):
    tmp = Image.new("RGBA", canvas.size)
    tmp.paste(im, (x, y))
    canvas.alpha_composite(tmp)


def compose(cls, d, style=0, hair_ramp=None, eye_ramp=None):
    """One Dir8 cell as the game draws it (back item, body, head, face plate, collar, front item); colours as HeroRecolor."""
    b, c = _json("Data/classes/%s/test-skins/trickster-baked/body" % cls), _json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
    cw, ch = b["cellW"], b["cellH"]
    wh = next(h for h in b["head"] if h["dir"] == d)
    hd = next(h for h in c["hair"] if h["style"] == style)
    dx, dy = int(round(wh["x"] - hd["ax"])), int(round(wh["y"] - hd["ay"]))
    canvas = Image.new("RGBA", (cw, ch))
    g = next(x for x in c["grips"] if x["dir"] == d)
    w = next(x for x in c["weapons"] if x["view"] == g["view"])
    art = _png(w["sheet"])
    if g["behind"]:
        place(canvas, art, w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
    canvas.alpha_composite(Image.fromarray(_png(b["sheets"] + "idle")[d * ch:(d + 1) * ch]))
    tones = dye.ramp_tones(hair_ramp or c["hairRamp"])
    head = head_cell(hd["sheet"], d, cw, ch)
    mask = head_cell(hd["mask"], d, cw, ch)
    canvas.alpha_composite(Image.fromarray(shift(dye.recolour(head, mask, tones), dx, dy)))
    fe = next((f for f in c.get("face", []) if f.get("forHair", style) == style), None)
    if fe:
        fc, fm = head_cell(fe["sheet"], d, cw, ch), head_cell(fe["mask"], d, cw, ch)
        canvas.alpha_composite(Image.fromarray(shift(dye.recolour(fc, fm, dye.ramp_tones(eye_ramp or fe["eyeRamp"])), dx, dy)))
    canvas.alpha_composite(Image.fromarray(_png(b["sheets"] + "collar/idle")[d * ch:(d + 1) * ch]))
    if not g["behind"]:
        place(canvas, art, w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
    return np.array(canvas), wh


def check(cls, out_dir):
    """<out>/<cls>-8dir.png: rows = (hair 0 default, hair 1 default, hair 0 silver / eye red, hair 1 black / eye green), 8 dirs, on sand;
    <cls>-heads-zoom.png: the head / neck crop of the same at 3x."""
    os.makedirs(out_dir, exist_ok=True)
    pal = _json("Data/hero-layered/palettes")
    names = [n.lower() for n in pal["hairNames"]]

    def ramp(n):
        return pal["hairRamps"][names.index(n)] if n in names else None
    looks = [(0, None, None), (1, None, None), (0, ramp("silver") or pal["hairRamps"][4], ramp("crimson") or pal["hairRamps"][2]),
             (1, ramp("charcoal") or pal["hairRamps"][1], pal["hairRamps"][5])]
    order = [0, 1, 2, 3, 4, 5, 6, 7]
    rows, zrows = [], []
    for st, hr, er in looks:
        cellsr, zr = [], []
        for d in order:
            cell, wh = compose(cls, d, st, hr, er)
            bg = Image.new("RGBA", (cell.shape[1], cell.shape[0]), (214, 196, 160, 255))
            bg.alpha_composite(Image.fromarray(cell))
            cellsr.append(np.array(bg))
            y0 = int(wh["y"] - 60)
            z = Image.fromarray(np.array(bg)[max(0, y0):y0 + 230, 93:313]).resize((220 * 3, 230 * 3), Image.NEAREST)
            zr.append(np.array(z))
        rows.append(np.concatenate(cellsr, 1))
        zrows.append(np.concatenate(zr, 1))
    Image.fromarray(np.concatenate(rows, 0)).convert("RGB").save(os.path.join(out_dir, "%s-8dir.png" % cls))
    Image.fromarray(np.concatenate(zrows, 0)).convert("RGB").save(os.path.join(out_dir, "%s-heads-zoom.png" % cls))
    print("wrote", os.path.join(out_dir, "%s-8dir.png" % cls), os.path.join(out_dir, "%s-heads-zoom.png" % cls))
