"""Close-up check of the class DEFAULT look of the Trickster modular idle (29/11/2026, lineup-2 faces; user: "mấy cái mắt dị hợm quá").

Composes exactly the layers HeroLayeredView draws from the INSTALLED game data (Assets/Resources): HairBack, body (idle row d), FaceEyes with
the iris recoloured by the face mask (R) and the class eye ramp, FaceMouth, HairFront recoloured with the class hairRamp (HeroRecolor Ramp5),
every layer cell placed on the body.json head anchor (cell ax / ay, never scaled). Gear is left out (head close-ups).

usage: python Tools/trickster_lineup2_face_check.py OUT.png [class ...] [--face N] [--raw SHEET.png [--key ALIGN_KEY]] [--zoom Z]
  default classes = all 6; --face = that face style instead of the class default; --raw = import this ChatGPT face sheet on the fly
  (trickster_paperdoll_layers.face_cells, before `write`), shown with the class eye colour.
Rows = classes, columns = the 8 Dir8 dirs (down, down-right, right, up-right, up, up-left, left, down-left).
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import trickster_modular_check as chk  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "Assets/Resources")
CLASSES = ["warrior", "mechanic", "archer", "wizard", "assassin", "cleric"]
BG = (226, 204, 160)


def rd(rel):
    with open(os.path.join(RES, rel + ".json"), encoding="utf-8") as fh:
        return json.load(fh)


def img(rel):
    p = os.path.join(RES, rel + ".png")
    return np.array(Image.open(p).convert("RGBA")) if os.path.exists(p) else None


def cell_of(sheet, d, cw):
    if sheet is None:
        return None
    return sheet[:, d * cw:(d + 1) * cw] if sheet.shape[1] >= (d + 1) * cw else None


def paste(dst, src, x, y):
    if src is None:
        return dst
    im = Image.fromarray(dst, "RGBA")
    layer = Image.new("RGBA", im.size, (0, 0, 0, 0))
    layer.paste(Image.fromarray(src, "RGBA"), (x, y))
    return np.array(Image.alpha_composite(im, layer))


def class_look(cls, face_style=None):
    cj = rd("Data/classes/%s/test-skins/trickster-modular/class" % cls)
    bj = rd(cj["body"])
    faces = {f["style"]: f for f in cj["face"]}
    fs = face_style if face_style is not None else (cj.get("defaultFace") or 0)
    hs = rd("Data/hair/hair-styles.json".replace(".json", ""))[cj.get("hairGender", "male")]
    n = len(hs)
    hair = next(h for h in hs if h["style"] == (cj.get("defaultHair", 0) % n))
    return cj, bj, faces.get(fs), hair


def compose(cls, d, face_style=None, raw_face=None):
    cj, bj, face, hair = class_look(cls, face_style)
    H, W = bj["cellH"], bj["cellW"]
    body = img(bj["sheets"] + "idle")[d * H:(d + 1) * H]
    head = next(h for h in bj["head"] if h["dir"] == d)
    cell = np.zeros((H, W, 4), np.uint8)
    cell[...] = BG + (255,)
    hr = cj["hairRamp"].split(",")

    def place(layer, entry):
        return int(round(head["x"] - entry["ax"])), int(round(head["y"] - entry["ay"]))

    if hair.get("backSheet"):
        c = cell_of(img(hair["backSheet"]), d, hair["cellW"])
        if c is not None:
            cell = paste(cell, chk.ramp5(c, hr), *place(c, hair))
    cell = paste(cell, body, 0, 0)
    if raw_face is not None:
        eyes, masks, own, mouth = raw_face
        import trickster_class_idle_classes as ccfg  # the class eye colour (warrior: Sapphire Blue 0)
        ramp = cj["eyeRamps"][ccfg.CLASSES[cls]["eye"]] if cls in ccfg.CLASSES else cj["eyeRamps"][0]
        ramp = ramp.split(",") if isinstance(ramp, str) else ramp
        e = eyes[d]
        e = np.where(masks[d][..., :1] > 128, chk.ramp5(e, ramp), e) if masks is not None else e
        x, y = place(e, {"ax": 160, "ay": 170})
        cell = paste(cell, e, x, y)
        cell = paste(cell, mouth[d], x, y)
    elif face is not None:
        e = cell_of(img(face["sheet"]), d, face["cellW"])
        m = cell_of(img(face["mask"]), d, face["cellW"]) if face.get("mask") else None
        if e is not None and m is not None and face.get("eyeRamp"):
            e = np.where(m[..., :1] > 128, chk.ramp5(e, face["eyeRamp"].split(",")), e)
        cell = paste(cell, e, *place(e, face))
        if face.get("mouthSheet"):
            mo = cell_of(img(face["mouthSheet"]), d, face["cellW"])
            cell = paste(cell, mo, *place(mo, face))
    c = cell_of(img(hair["sheet"]), d, hair["cellW"])
    if c is not None:
        cell = paste(cell, chk.ramp5(c, hr), *place(c, hair))
    return cell, (head["x"], head["y"])


def crop(cell, anchor, w=250, top=135, bottom=95):
    ax, ay = int(round(anchor[0])), int(round(anchor[1]))
    im = Image.fromarray(cell, "RGBA").crop((ax - w // 2, ay - top, ax + w // 2, ay + bottom))
    return np.array(im)


def main(argv):
    out = argv[0]
    rest = argv[1:]
    zoom, face, raw, key = 3, None, None, "face-l2-female"
    names = []
    i = 0
    while i < len(rest):
        if rest[i] == "--zoom":
            zoom = int(rest[i + 1]); i += 2
        elif rest[i] == "--face":
            face = int(rest[i + 1]); i += 2
        elif rest[i] == "--raw":
            raw = rest[i + 1]; i += 2
        elif rest[i] == "--key":  # alignment.json key the raw sheet is imported under
            key = rest[i + 1]; i += 2
        else:
            names.append(rest[i]); i += 1
    names = names or CLASSES
    raw_face = None
    if raw:
        import trickster_paperdoll_layers as pdl
        raw_face = pdl.face_cells(key, (os.path.abspath(raw), os.path.abspath(raw)))
    rows = []
    for cls in names:
        rows.append([crop(*compose(cls, d, face, raw_face)) for d in range(8)])
    h, w = rows[0][0].shape[:2]
    sheet = Image.new("RGBA", (w * 8, h * len(rows)), BG + (255,))
    for r, row in enumerate(rows):
        for d, c in enumerate(row):
            sheet.alpha_composite(Image.fromarray(c, "RGBA"), (d * w, r * h))
    sheet = sheet.resize((sheet.width * zoom, sheet.height * zoom), Image.NEAREST)
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    sheet.save(out)
    print("wrote", out, sheet.size)


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    main(sys.argv[1:])
