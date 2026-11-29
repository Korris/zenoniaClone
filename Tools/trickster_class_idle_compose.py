"""Game-order composites of the Trickster modular idle of any class (29/11/2026; Tools/build-class-trickster-modular-skin.py `check`).

Draws a Dir8 cell the way HeroLayeredView does for these sets (all strips 8 cells, no mirroring): weapon / offhand marked `behind`, body,
FaceEyes (iris recoloured from its R mask) + FaceMouth, hair (HeroRecolor Ramp5 on the grey wig), weapon / offhand in front.
Hair / face cells sit on the head anchor with the strip's (ax, ay), never scaled (w = refW). Reuses the Warrior tools' Ramp5 and rotation.
"""
import json
import os

import numpy as np
from PIL import Image

import trickster_modular_check as wchk  # ramp5 (HeroRecolor knots), read only
import trickster_modular_gear as wgear  # rotate_about, read only

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RES = os.path.join(ROOT, "Assets/Resources")


def load_strip(rel, cell_w):
    """8 cells of a horizontal strip (Resources-relative path without extension), or None."""
    p = os.path.join(RES, rel + ".png")
    if not os.path.exists(p):
        return None
    s = np.array(Image.open(p).convert("RGBA"))
    return [s[:, i * cell_w:(i + 1) * cell_w] for i in range(s.shape[1] // cell_w)]


def paste(dst, src, x, y):
    im = Image.fromarray(dst, "RGBA")
    im.alpha_composite(Image.fromarray(src, "RGBA"), (int(round(x)), int(round(y))))
    return np.array(im)


def paste_clipped(dst, src, x, y):
    """alpha_composite that accepts negative / out-of-cell offsets."""
    H, W = dst.shape[:2]
    big = np.zeros((H + 2 * 400, W + 2 * 400, 4), np.uint8)
    big[400:400 + H, 400:400 + W] = dst
    big = paste(big, src, x + 400, y + 400)
    return big[400:400 + H, 400:400 + W]


def iris_dye(face, mask, ramp):
    """Face cell with the grey iris (mask R > 0) coloured by a 5-tone ramp, like HeroLayeredView.ApplyFaceBlock."""
    if mask is None or ramp is None:
        return face
    dyed = wchk.ramp5(face, ramp)
    sel = mask[..., 0] > 127
    out = face.copy()
    out[sel, :3] = dyed[sel, :3]
    return out


def head_layers(cls_json, style_hair, style_face, hair_ramp, eye_ramp=None):
    """(hair cells, face cells, mouth cells, mask cells, entry) from a class.json dict; eye_ramp None = the face's own iris tones."""
    h = next(e for e in cls_json["hair"] if e["style"] == style_hair)
    f = next(e for e in cls_json["face"] if e["style"] == style_face)
    hair = load_strip(h["sheet"], h["cellW"])
    back = load_strip(h["backSheet"], h["cellW"]) if h.get("backSheet") else None  # gender hair HairBack (drawn behind the body)
    face = load_strip(f["sheet"], f["cellW"])
    mouth = load_strip(f["mouthSheet"], f["cellW"]) if f.get("mouthSheet") else None
    mask = load_strip(f["mask"], f["cellW"]) if f.get("mask") else None
    er = eye_ramp or (f.get("eyeRamp", "").split(",") if f.get("eyeRamp") else None)
    return dict(hair=hair, back=back, face=face, mouth=mouth, mask=mask, hax=h["ax"], hay=h["ay"], fax=f["ax"], fay=f["ay"], hair_ramp=hair_ramp, eye_ramp=er)


def place_weapon(cell, art, grip, x, y, angle, flip):
    if flip:
        art = art[:, ::-1]
        grip = (art.shape[1] - grip[0], grip[1])  # flipX about the pivot, then the same clockwise rotation (HeroLayeredView.PlaceWeapon)
    r, p = wgear.rotate_about(art, grip, angle)
    return paste_clipped(cell, r, x - p[0], y - p[1])


def compose(body, anchor, d, heads=None, weapons=()):
    """One Dir8 cell. heads: head_layers() dict or None (bald blank body). weapons: list of (art, (gx, gy), grip dict with x, y, angle, behind, flip)."""
    cell = np.zeros_like(body)
    for art, g, gp in weapons:
        if gp["behind"]:
            cell = place_weapon(cell, art, g, gp["x"], gp["y"], gp["angle"], gp.get("flip", False))
    ax, ay = anchor
    if heads is not None and heads.get("back") is not None and heads["back"][d][..., 3].any():  # HairBack: behind the body (HeroLayeredView L_HairBack)
        cell = paste_clipped(cell, wchk.ramp5(heads["back"][d], heads["hair_ramp"]), ax - heads["hax"], ay - heads["hay"])
    cell = paste(cell, body, 0, 0)
    if heads is not None:
        fc = heads["face"][d]
        if heads["mask"] is not None:
            fc = iris_dye(fc, heads["mask"][d], heads["eye_ramp"])
        cell = paste_clipped(cell, fc, ax - heads["fax"], ay - heads["fay"])
        if heads["mouth"] is not None:
            cell = paste_clipped(cell, heads["mouth"][d], ax - heads["fax"], ay - heads["fay"])
        hc = wchk.ramp5(heads["hair"][d], heads["hair_ramp"])
        cell = paste_clipped(cell, hc, ax - heads["hax"], ay - heads["hay"])
    for art, g, gp in weapons:
        if not gp["behind"]:
            cell = place_weapon(cell, art, g, gp["x"], gp["y"], gp["angle"], gp.get("flip", False))
    return cell


def sheet(rows, cell_w, cell_h, bg=(74, 96, 84, 255), scale=1):
    """rows = list of lists of RGBA cells -> PIL image (nearest upscale)."""
    out = Image.new("RGBA", (cell_w * max(len(r) for r in rows), cell_h * len(rows)), bg)
    for r, row in enumerate(rows):
        for i, c in enumerate(row):
            out.alpha_composite(Image.fromarray(c, "RGBA"), (i * cell_w, r * cell_h))
    if scale != 1:
        out = out.resize((out.width * scale, out.height * scale), Image.NEAREST)
    return out


def warrior_class_json():
    with open(os.path.join(RES, "Data/classes/warrior/test-skins/trickster-modular/class.json"), encoding="utf-8") as fh:
        return json.load(fh)
