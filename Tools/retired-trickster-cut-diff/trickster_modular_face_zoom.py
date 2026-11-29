"""Zoom sheet of the Warrior Trickster modular face layers (Tools/build-warrior-trickster-modular-skin.py face-zoom OUT.png).

29/11/2026 (black brows + dyeable iris + 5 new faces): one row per face style (0..8), columns = the 5 Dir8 rows that show a face (down,
down-right, right, left, down-left), each the face layer composited on the blank bald body's head the way HeroLayeredView stacks it, iris
dyed with the face's own colour (HeroRecolor Ramp5 on the mask, like the game). Last rows: face EYE_DEMO down + down-right in its own colour and
the 8 class.json eye colours, and the same face alone on dark (whites / lashes must not change). 4x nearest.
"""
import numpy as np
from PIL import Image, ImageDraw

import trickster_modular_hair as hairmod
from trickster_modular_check import ramp5

DIRS = (0, 1, 2, 6, 7)
DIR_NAMES = {0: "down", 1: "down-right", 2: "right", 6: "left", 7: "down-left"}
HW, UP_, DN, Z = 64, 60, 84, 4  # crop: half width, rows above / below the head anchor (game px), zoom
HH = (UP_ + DN) // 2
DARK = (28, 30, 36, 255)
EYE_DEMO = 4
LAB = 230


def crop_face(cell):
    return cell[hairmod.HAY - UP_:hairmod.HAY + DN, hairmod.HAX - HW:hairmod.HAX + HW]


def crop_body(body, anchor):
    ax, ay = int(round(anchor[0])), int(round(anchor[1]))
    pad = np.pad(body, ((UP_, DN), (HW, HW), (0, 0)))
    return pad[ay:ay + UP_ + DN, ax:ax + 2 * HW]


def tile(rgba, bg):
    im = Image.new("RGBA", (2 * HW, 2 * HH), bg)
    im.alpha_composite(Image.fromarray(rgba, "RGBA"))
    return im.resize((2 * HW * Z, 2 * HH * Z), Image.NEAREST)


def dyed(cell, mask, ramp):
    """Face cell with its iris (mask R) coloured by a 5-tone ramp (deep, shadow, base, light, line), as HeroRecolor does."""
    if mask is None or ramp is None:
        return cell
    w = (mask[..., 0].astype(float) / 255.0)[..., None]
    c = ramp5(cell, ramp)
    out = cell.copy()
    out[..., :3] = np.clip(cell[..., :3] * (1 - w) + c[..., :3] * w, 0, 255).astype(np.uint8)
    return out


def on_head(m, d, cell):
    on = Image.fromarray(crop_body(m["bodies"][d], m["anchors"][d]), "RGBA")
    on.alpha_composite(Image.fromarray(crop_face(cell), "RGBA"))
    return np.array(on)


def run(m, out_path):
    faces = m["faces"]
    ramps = m.get("eye_ramps", [])
    tw, th, top = 2 * HW * Z, 2 * HH * Z, 34
    n_rows = len(faces) + 2
    cols = max(len(DIRS), 1 + len(ramps))
    sheet = Image.new("RGBA", (LAB + cols * tw, top + n_rows * th), (60, 64, 72, 255))
    dr = ImageDraw.Draw(sheet)
    for i, d in enumerate(DIRS):
        dr.text((LAB + i * tw + 8, 8), DIR_NAMES[d], fill=(240, 240, 240, 255))
    r = 0
    for style, (cells, masks, own) in sorted(faces.items()):
        own_r = own.split(",") if own else None
        dr.text((8, top + r * th + th // 2), "face %d%s" % (style, " (own eye)" if own else ""), fill=(240, 240, 240, 255))
        for i, d in enumerate(DIRS):
            c = dyed(cells[d], masks[d] if masks else None, own_r)
            sheet.alpha_composite(tile(on_head(m, d, c), (74, 96, 84, 255)), (LAB + i * tw, top + r * th))
        r += 1
    if EYE_DEMO in faces:
        cells, masks, own = faces[EYE_DEMO]
        options = [("own", own.split(",") if own else None)] + [("eye %d" % k, rp.split(",")) for k, rp in enumerate(ramps)]
        dr.text((8, top + r * th + th // 2), "face %d eye colours\n(on head, down)" % EYE_DEMO, fill=(240, 240, 240, 255))
        dr.text((8, top + (r + 1) * th + th // 2), "face %d eye colours\n(alone, down-right)" % EYE_DEMO, fill=(240, 240, 240, 255))
        for k, (name, rp) in enumerate(options):
            x = LAB + k * tw
            sheet.alpha_composite(tile(on_head(m, 0, dyed(cells[0], masks[0], rp)), (74, 96, 84, 255)), (x, top + r * th))
            sheet.alpha_composite(tile(crop_face(dyed(cells[1], masks[1], rp)), DARK), (x, top + (r + 1) * th))
            dr.text((x + 8, top + r * th + 6), name, fill=(255, 255, 255, 255))
    sheet.convert("RGB").save(out_path)
    print("wrote", out_path, sheet.size)
