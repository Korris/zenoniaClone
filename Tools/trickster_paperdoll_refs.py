"""Asteria Paper Doll V3 (29/11/2026), reference sheets sent to ChatGPT for the Warrior Trickster modular idle.

ChatGPT plan (docs/reference/character-trickster-style/hair-face-without-cut-tool-answer-chatgpt.txt): the bald blank-face head master is
LOCKED (the body sheet the game draws); ChatGPT draws ONLY the hair (a hollow wig, grey) or ONLY the facial features, on flat #FF00FF, fitted
to the master head angles. Nothing is ever cut out of a full sprite.

Every sheet here is 1536 x 1024 with the heads in fixed slots (SLOTS, written to paperdoll/ref/slots.json so the importer can start from them):
  geometry-<kind>.png  the master heads as FLAT #00FF00 silhouettes on #FF00FF (registration placeholders: ChatGPT keeps them flat, the
                       importer keys both flat colours, and the silhouette's outer edge tells where the master head is in its drawing)
  master-<kind>.png    the same master heads shaded (so ChatGPT sees ears, jaw, the angle)
  design-hair<n>.png / design-face<n>.png  the current installed style on the master heads (design reference only)
kind = hair (5 dirs: down, down-right, right, up-right, up) or face (3 dirs: down, down-right, right).
"""
import json
import os

import numpy as np
from PIL import Image

import trickster_modular_core as core
import trickster_modular_hair as hairmod

PD = os.path.join(core.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-modular/src/paperdoll")
REF = os.path.join(PD, "ref")
RES = os.path.join(core.ROOT, "Assets/Resources")
BODY_JSON = os.path.join(RES, "Data/classes/warrior/test-skins/trickster-modular/body.json")
BODY_PNG = os.path.join(RES, "Sprites/classes/warrior/body/trickster-modular/idle.png")
KEY = (255, 0, 255)
SIL = (0, 255, 0)
CANVAS = (1536, 1024)
# crop of a master head round its anchor (x0, y0, x1, y1 relative to the anchor, cell px) and the slot scale per kind
# gender hair (29/11, Tools/gender_hair_styles.py, refs in Assets/ArtLibrary/hair/ref/): "long" = head + shoulders (long hair, HairFront /
# HairBack), "left" / "left-long" = the 3 left dirs (down-left, left, up-left) of an asymmetric style, one row
CROP = {"hair": (-118, -132, 118, 56), "face": (-75, -80, 75, 60), "long": (-125, -135, 125, 175), "left": (-118, -132, 118, 56),
        "left-long": (-125, -135, 125, 175)}
SCALE = {"hair": 2.05, "face": 3.2, "long": 1.5, "left": 2.05, "left-long": 1.5}
DIRS = {"hair": [0, 1, 2, 3, 4], "face": [0, 1, 2], "long": [0, 1, 2, 3, 4], "left": [7, 6, 5], "left-long": [7, 6, 5]}


def master():
    """(body cells, anchors (x, y) per Dir8 dir) of the locked bald blank-face body the game draws."""
    with open(BODY_JSON, encoding="utf-8") as fh:
        b = json.load(fh)
    s = np.array(Image.open(BODY_PNG).convert("RGBA"))
    H = b["cellH"]
    cells = [s[d * H:(d + 1) * H] for d in range(8)]
    return cells, [(h["x"], h["y"]) for h in sorted(b["head"], key=lambda h: h["dir"])]


def head_crop(cell, anchor, kind):
    x0, y0, x1, y1 = CROP[kind]
    ax, ay = int(round(anchor[0])), int(round(anchor[1]))
    out = np.zeros((y1 - y0, x1 - x0, 4), np.uint8)
    H, W = cell.shape[:2]
    sx0, sy0, sx1, sy1 = max(0, ax + x0), max(0, ay + y0), min(W, ax + x1), min(H, ay + y1)
    out[sy0 - ay - y0:sy1 - ay - y0, sx0 - ax - x0:sx1 - ax - x0] = cell[sy0:sy1, sx0:sx1]
    return out


def slots(kind):
    """Slot centres (canvas px) of the crop centre per dir: hair 3 on top + 2 below; face: top row = FaceEyes (eyes + brows) of the 3 dirs,
    bottom row = FaceMouth of the same 3 dirs (two separate assets, each on its own placeholder heads); face-design: one row (reference)."""
    W, H = CANVAS
    if kind == "face":
        return [(W * (i + 0.5) / 3.0, H * 0.25) for i in range(3)] + [(W * (i + 0.5) / 3.0, H * 0.75) for i in range(3)]
    if kind in ("face-design", "left", "left-long"):
        return [(W * (i + 0.5) / 3.0, H / 2.0) for i in range(3)]
    if kind == "long":
        return [(W * (i + 0.5) / 3.0, H * 0.25) for i in range(3)] + [(W * (i + 1) / 3.0, H * 0.75) for i in range(2)]
    return [(W * (i + 0.5) / 3.0, H * 0.27) for i in range(3)] + [(W * (i + 1) / 3.0, H * 0.73) for i in range(2)]


def sheet(kind, crops, bg):
    k = SCALE["face" if kind == "face-design" else kind]  # gender hair kinds: SCALE[kind]
    im = Image.new("RGBA", CANVAS, bg + (255,))
    for c, (cx, cy) in zip(crops, slots(kind)):
        t = Image.fromarray(c, "RGBA")
        t = t.resize((round(t.width * k), round(t.height * k)), Image.NEAREST)
        im.alpha_composite(t, (int(round(cx - t.width / 2.0)), int(round(cy - t.height / 2.0))))
    return im.convert("RGB")


def flat(crop):
    o = np.zeros_like(crop)
    o[crop[..., 3] > 128] = SIL + (255,)
    return o


def on_head(cells, anchors, layer_cells, ramp=None):
    """Body cells with a layer strip (HCW x HCH cells on the head anchor) composited, hair recoloured by `ramp`."""
    import trickster_modular_check as chk
    out = []
    for d, c in enumerate(cells):
        lc = layer_cells[d]
        if lc is None:
            out.append(c)
            continue
        if ramp is not None:
            lc = chk.ramp5(lc, ramp)
        out.append(core.paste(c.copy(), lc, int(round(anchors[d][0] - hairmod.HAX)), int(round(anchors[d][1] - hairmod.HAY))))
    return out


def strip_cells(path):
    """Cells of an installed strip (8 or 5 cells; 5 = dirs 0-4, left dirs mirrored)."""
    s = np.array(Image.open(path).convert("RGBA"))
    n = s.shape[1] // hairmod.HCW
    cells = [s[:, i * hairmod.HCW:(i + 1) * hairmod.HCW] for i in range(n)]
    if n == 5:
        cells = cells + [cells[3][:, ::-1], cells[2][:, ::-1], cells[1][:, ::-1]]
    return cells


def write_refs():
    os.makedirs(REF, exist_ok=True)
    cells, anchors = master()
    meta = {"canvas": CANVAS, "crop": CROP, "scale": SCALE, "dirs": DIRS, "slots": {}}
    for kind in ("hair", "face"):
        crops = [head_crop(cells[d], anchors[d], kind) for d in DIRS[kind]]
        if kind == "face":
            crops = crops + crops  # eyes row + mouth row
        sheet(kind, [flat(c) for c in crops], KEY).save(os.path.join(REF, "geometry-%s.png" % kind))
        sheet(kind, crops, KEY).save(os.path.join(REF, "master-%s.png" % kind))
        meta["slots"][kind] = slots(kind)
    with open(os.path.join(RES, "Data/classes/warrior/test-skins/trickster-modular/class.json"), encoding="utf-8") as fh:
        cls = json.load(fh)
    ramp = cls["hairRamp"].split(",")
    for n in (0, 1):
        hc = strip_cells(os.path.join(RES, "Sprites/hair/male/%s/front.png" % ("spiky-tousled", "side-swept")[n]))  # 29/11 moved to the gender set
        dressed = on_head(cells, anchors, hc, ramp)
        sheet("hair", [head_crop(dressed[d], anchors[d], "hair") for d in DIRS["hair"]], KEY).save(os.path.join(REF, "design-hair%d.png" % n))
    for n in range(10):
        p = os.path.join(RES, "Sprites/classes/warrior/faces/trickster-modular/%d.png" % n)
        if not os.path.exists(p):
            continue
        fc = strip_cells(p)
        ent = [f for f in cls.get("face", []) if f["style"] == n]
        if ent and ent[0].get("mask"):  # show the iris in the face's own colour (design reference), not the grey the shader dyes
            import trickster_modular_check as chk
            mk = strip_cells(os.path.join(RES, ent[0]["mask"] + ".png"))
            fc = [np.where((m[..., :1] > 128), chk.ramp5(c, ent[0]["eyeRamp"].split(",")), c) for c, m in zip(fc, mk)]
        dressed = on_head(cells, anchors, fc)
        sheet("face-design", [head_crop(dressed[d], anchors[d], "face") for d in DIRS["face"]], KEY).save(os.path.join(REF, "design-face%d.png" % n))
    with open(os.path.join(REF, "slots.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=1)
    print("wrote", REF)


if __name__ == "__main__":
    write_refs()
