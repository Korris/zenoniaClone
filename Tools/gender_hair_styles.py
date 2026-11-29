"""Gender hair sets (29/11/2026, user: "hair by gender, not by class"): 6 male styles shared by Warrior / Archer / Mechanic (+ Fighter),
6 female styles shared by Wizard / Assassin / Cleric. Designs = ChatGPT "Asteria Hair Collection V1" (chat Tay "Thiết kế tóc nhân vật",
docs/reference/character-trickster-style/hair-gender/). Asteria Paper Doll V3: ChatGPT draws ONLY the grey hollow wig on flat #FF00FF over
the flat #00FF00 silhouette of the SHARED head master (Warrior trickster-modular bald body, every class uses this head); long styles have a
separate HairFront and HairBack sheet (HairBack drawn behind the green silhouette), asymmetric styles a sheet of the 3 left dirs. The tool only
keys / aligns / validates (trickster_paperdoll_key / _align / _import), nothing is cut out of a full sprite.

Sources  Assets/ArtLibrary/hair/{male,female}/src/<raw>.png, refs Assets/ArtLibrary/hair/ref/ (geometry-{hair,long,left}.png, master-face-*.png),
         manual alignment Assets/ArtLibrary/hair/alignment.json (mdx / mdy / ms / lock per "<gender>/<slug>[/back|/left]" and dir)
Output   Assets/Resources/Sprites/hair/<gender>/<slug>/front.png (+ back.png): 8 grey cells (HeroRecolor Ramp5), anchor = head anchor
         Assets/Resources/Data/hair/hair-styles.json: classGender + per gender the style list (index = style, H order, display name)
"""
import json
import os

import numpy as np
from PIL import Image

import trickster_modular_core as core
import trickster_modular_hair as hairmod
import trickster_paperdoll_import as imp

ART = os.path.join(core.ROOT, "Assets/ArtLibrary/hair")
RES = os.path.join(core.ROOT, "Assets/Resources")
ALIGN = os.path.join(ART, "alignment.json")
DATA = "Data/hair/hair-styles.json"
SPRITES = "Sprites/hair/%s/%s/"
CLASS_GENDER = {"warrior": "male", "archer": "male", "mechanic": "male", "fighter": "male",
                "wizard": "female", "assassin": "female", "cleric": "female"}
# layer cell per ref kind: (cellW, cellH, ax, ay); "long" cells reach the upper back (crop bottom +175 px under the anchor)
CELL = {"hair": (hairmod.HCW, hairmod.HCH, hairmod.HAX, hairmod.HAY), "long": (320, 390, 160, 170)}

# style index = position. front / back / left / leftBack = raw sheet file under src/ of that gender (a tuple = trickster_paperdoll_import.load_raw
# combo); kind = ref layout the sheet was drawn on (hair = 5 short heads on geometry-hair.png; long = head + shoulders layout: HairFront on
# geometry-long-head.png (head-only placeholder: with the shoulder silhouette ChatGPT redrew the whole figure under the wig, 29/11 M06 v1 /
# F01 v0), HairBack on geometry-long.png (head + shoulders: the placeholder hides what the body hides)); left sheets: geometry-left(-long).png.
STYLES = {
    "male": [
        dict(slug="spiky-tousled", name="Spiky Tousled", kind="hair", front=("m01-spiky-tousled-v2.png", "m01-spiky-tousled-v3.png", (512, 0, 1024, 512))),
        dict(slug="side-swept", name="Side Swept", kind="hair", front="m02-side-swept-v1.png"),
        dict(slug="curtain", name="Curtain", kind="hair", front="m03-curtain-v1.png"),
        dict(slug="soft-crop", name="Soft Crop", kind="hair", front="m04-soft-crop-v1.png"),
        dict(slug="undercut", name="Undercut", kind="hair", front="m05-undercut-v1.png"),
        dict(slug="low-ponytail", name="Low Ponytail", kind="long", front="m06-low-ponytail-front-v3reg.png", back="m06-low-ponytail-back-v1.png"),
    ],
    "female": [
        dict(slug="soft-bob", name="Soft Bob", kind="hair", front="f01-soft-bob-v1.png"),
        dict(slug="high-ponytail", name="High Ponytail", kind="long", front="f02-high-ponytail-front-v2n.png", back="f02-high-ponytail-back-v1.png"),
        dict(slug="twin-tails", name="Twin Tails", kind="long", front="f03-twin-tails-front-v2.png", back="f03-twin-tails-back-v1.png"),
        dict(slug="long-waves", name="Long Waves", kind="long", front="f04-long-waves-front-v2.png", back="f04-long-waves-back-v1.png"),
        dict(slug="pixie-cut", name="Pixie Cut", kind="hair", front="f05-pixie-cut-v1.png"),
        dict(slug="side-braid", name="Side Braid", kind="long", front="f06-side-braid-front-v1.png", back=None,  # right dirs: the braid is on the near shoulder, all HairFront
             left="f06-side-braid-front-left-v1.png", leftBack=None),  # 29/11: the left-dir HairBack braid floated apart from the front braid (the braid hangs over the FAR shoulder, in front of the body = hidden): dropped
    ],
}


def raw(gender, spec):
    if spec is None:
        return None
    src = os.path.join(ART, gender, "src")
    if isinstance(spec, (tuple, list)):
        return tuple(os.path.join(src, f) if isinstance(f, str) else f for f in spec)
    return os.path.join(src, spec)


def exists(gender, spec):
    r = raw(gender, spec)
    paths = [p for p in (r if isinstance(r, tuple) else (r,)) if isinstance(p, str)]
    return bool(paths) and all(os.path.exists(p) for p in paths)


def _sheet(kind, key, path, master, log, cell, left=False, front=True):
    """dir -> cell of one sheet; a left sheet (3 heads: down-left, left, up-left) fills dirs 7, 6, 5 unmirrored. A long HairFront hides the
    head outline: registered with the master head inside art | placeholder (import_sheet cover)."""
    cells, _ = imp.import_sheet("left-long" if left and kind == "long" else ("left" if left else kind), key, path, master, log,
                                cell=cell, align_path=ALIGN, cover=front)
    return cells


def style_cells(gender, st, master, log=None):
    """(front 8 cells grey, back 8 cells grey or None). Front and back share ONE grey mapping (same hair, same ramp)."""
    cell = CELL[st["kind"]]
    key = "%s/%s" % (gender, st["slug"])
    front = _sheet(st["kind"], key, raw(gender, st["front"]), master, log, cell)
    if st.get("left") and exists(gender, st["left"]):
        front.update(_sheet(st["kind"], key + "/left", raw(gender, st["left"]), master, log, cell, left=True))
    back = None
    if st.get("back") and exists(gender, st["back"]):
        back = _sheet(st["kind"], key + "/back", raw(gender, st["back"]), master, log, cell, front=False)
    if st.get("leftBack") and exists(gender, st["leftBack"]):  # a side braid can have a HairBack only in the left dirs (braid on the far shoulder)
        back = back or {}
        back.update(_sheet(st["kind"], key + "/back/left", raw(gender, st["leftBack"]), master, log, cell, left=True, front=False))
    back = back or None
    ds_f = sorted(front)
    ds_b = sorted(back) if back else []
    allc = [front[d] for d in ds_f] + [back[d] for d in ds_b]
    grey, _ = hairmod.to_grey(allc)
    W, H = cell[0], cell[1]
    f8 = [np.zeros((H, W, 4), np.uint8) for _ in range(8)]
    for d, g in zip(ds_f, grey[:len(ds_f)]):
        f8[d] = g
    b8 = None
    if back:
        b8 = [np.zeros((H, W, 4), np.uint8) for _ in range(8)]
        for d, g in zip(ds_b, grey[len(ds_f):]):
            b8[d] = g
    return f8, b8


def build(master=None, log=None, only=None):
    """{gender: [(style index, entry, front cells, back cells | None)]} for every style whose sheets exist; `only` = set of
    "<gender>/<slug>" (or gender) to import, for quick previews."""
    import trickster_paperdoll_refs as refs
    master = master or refs.master()
    out = {}
    for gender, styles in STYLES.items():
        out[gender] = []
        for i, st in enumerate(styles):
            if only and gender not in only and "%s/%s" % (gender, st["slug"]) not in only:
                continue
            if not exists(gender, st["front"]):
                print("missing", gender, st["slug"])
                continue
            f, b = style_cells(gender, st, master, log)
            out[gender].append((i, st, f, b))
    return out


def write(built):
    data = {"note": "Gender hair sets (Tools/build-gender-hair.py, Tools/gender_hair_styles.py). classGender: class -> hair gender; per gender the "
                    "style list (style = index = H order, name = display name). Cells: 8 grey cells (HeroRecolor Ramp5) on the head anchor, never scaled "
                    "(w = refW); backSheet = HairBack drawn behind the body.",
            "classGender": CLASS_GENDER}
    for gender, rows in built.items():
        lst = []
        for i, st, f, b in rows:
            cw, ch, ax, ay = CELL[st["kind"]]
            base = SPRITES % (gender, st["slug"])
            p = os.path.join(RES, base + "front.png")
            os.makedirs(os.path.dirname(p), exist_ok=True)
            Image.fromarray(np.concatenate(f, axis=1), "RGBA").save(p)
            e = {"style": i, "slug": st["slug"], "name": st["name"], "sheet": base + "front", "cellW": cw, "cellH": ch, "ax": ax, "ay": ay,
                 "refW": hairmod.REF_W}
            if b is not None:
                Image.fromarray(np.concatenate(b, axis=1), "RGBA").save(os.path.join(RES, base + "back.png"))
                e["backSheet"] = base + "back"
            lst.append(e)
        data[gender] = lst
    p = os.path.join(RES, DATA)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1)
    print("wrote", p, {g: [e["slug"] for e in data[g]] for g in built})


REF = os.path.join(ART, "ref")


def faced_master(face_style=0):
    """(body cells with the shared face `face_style` (eyes in their own iris colour + mouth), anchors): the master heads ChatGPT sees."""
    import trickster_modular_check as chk
    import trickster_paperdoll_refs as refs
    cells, anchors = refs.master()
    fd = os.path.join(RES, "Sprites/classes/warrior/faces/trickster-modular/")
    face = refs.strip_cells(fd + "%d.png" % face_style)
    mouth = refs.strip_cells(fd + "%d-mouth.png" % face_style)
    with open(os.path.join(RES, "Data/classes/warrior/test-skins/trickster-modular/class.json"), encoding="utf-8") as fh:
        ent = [f for f in json.load(fh)["face"] if f["style"] == face_style][0]
    if ent.get("mask"):
        mk = refs.strip_cells(os.path.join(RES, ent["mask"] + ".png"))
        face = [np.where(m[..., :1] > 128, chk.ramp5(c, ent["eyeRamp"].split(",")), c) for c, m in zip(face, mk)]
    return refs.on_head(refs.on_head(cells, anchors, face), anchors, mouth), anchors


def write_refs():
    """Sheets sent to ChatGPT (Assets/ArtLibrary/hair/ref/): geometry-<kind>.png (flat #00FF00 master silhouettes on #FF00FF, the
    registration placeholders) + master-face-<kind>.png (the same heads shaded, with face 0) for kind hair / long / left / left-long."""
    import trickster_paperdoll_refs as refs
    os.makedirs(REF, exist_ok=True)
    cells, anchors = refs.master()
    faced, _ = faced_master()
    meta = {"canvas": refs.CANVAS, "kinds": {}}
    for kind in ("hair", "long", "left", "left-long"):
        ds = refs.DIRS[kind]
        refs.sheet(kind, [refs.flat(refs.head_crop(cells[d], anchors[d], kind)) for d in ds], refs.KEY).save(os.path.join(REF, "geometry-%s.png" % kind))
        refs.sheet(kind, [refs.head_crop(faced[d], anchors[d], kind) for d in ds], refs.KEY).save(os.path.join(REF, "master-face-%s.png" % kind))
        if kind in ("long", "left-long"):  # head-only placeholder on the head + shoulders layout (HairFront: ChatGPT keeps a head, redrew shoulders)
            chin = 56 - refs.CROP[kind][1]
            heads = []
            for d in ds:
                c = refs.flat(refs.head_crop(cells[d], anchors[d], kind))
                c[chin:] = 0
                heads.append(c)
            refs.sheet(kind, heads, refs.KEY).save(os.path.join(REF, "geometry-%s-head.png" % kind))
        meta["kinds"][kind] = {"crop": refs.CROP[kind], "scale": refs.SCALE[kind], "dirs": ds, "slots": refs.slots(kind)}
    with open(os.path.join(REF, "slots.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=1)
    print("wrote", REF)


# preview dyes: Data/hero-layered/palettes.json hairRamps indexes (silver, black, red, blond, pink)
DYES = [("silver", 3), ("black", 1), ("red", 4), ("blond", 8), ("pink", 6)]
BG = (74, 96, 84)
SAND = (226, 204, 160)
OWN = "#B7524F,#DF6B55,#FCCB7D,#FEEABC,#260112".split(",")  # the Warrior skin's own blond (class.json hairRamp)


def compose(cells, anchors, d, front, back, ramp, faced=None, bg=None, crop=(300, 170, 230)):
    """Head + shoulders crop of dir d in game order: HairBack (behind the body), body (+ face), HairFront; hair dyed by `ramp`."""
    import trickster_modular_check as chk
    body = (faced or cells)[d]
    H, W = body.shape[:2]
    cell = np.zeros((H, W, 4), np.uint8)
    if bg is not None:
        cell[...] = bg + (255,)
    ax, ay = anchors[d]
    if back is not None and back[d][..., 3].any():
        cell = core.paste(cell, chk.ramp5(back[d], ramp), int(round(ax - hairmod.HAX)), int(round(ay - hairmod.HAY)))
    cell = core.paste(cell, body, 0, 0)
    cell = core.paste(cell, chk.ramp5(front[d], ramp), int(round(ax - hairmod.HAX)), int(round(ay - hairmod.HAY)))
    w, top, bottom = crop
    out = np.zeros((top + bottom, w, 4), np.uint8)
    x0, y0 = int(round(ax - w // 2)), int(round(ay - top))
    sx0, sy0, sx1, sy1 = max(0, x0), max(0, y0), min(W, x0 + w), min(H, y0 + top + bottom)
    out[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = cell[sy0:sy1, sx0:sx1]
    return out


def _grid(rows, bg, zoom, labels=None):
    from PIL import ImageDraw
    h = max(c.shape[0] for r in rows for c in r)
    w = max(c.shape[1] for r in rows for c in r)
    n = max(len(r) for r in rows)
    lw = 0 if labels is None else 110
    im = Image.new("RGBA", (lw + w * n, h * len(rows)), bg + (255,))
    for i, r in enumerate(rows):
        for j, c in enumerate(r):
            im.alpha_composite(Image.fromarray(c, "RGBA"), (lw + j * w, i * h))
    if labels:
        dr = ImageDraw.Draw(im)
        for i, t in enumerate(labels):
            dr.text((4, i * h + h // 2), t, fill=(255, 255, 255, 255))
    return im.resize((im.width * zoom, im.height * zoom), Image.NEAREST)


def preview(built, out_dir, zoom=3):
    """<gender>-hair-composite.png: every style x 8 dirs on the bald body with face 0, the skin's own blond, `zoom`x;
    <gender>-hair-dyes.png: every style x 5 dyes x 8 dirs on sand (ears / skin must never recolour);
    <gender>-hair-keyed.png: the keyed HairFront (+ HairBack row) cells alone on dark."""
    import trickster_paperdoll_refs as refs
    os.makedirs(out_dir, exist_ok=True)
    cells, anchors = refs.master()
    faced, _ = faced_master()
    with open(os.path.join(RES, "Data/hero-layered/palettes.json"), encoding="utf-8") as fh:
        pal = json.load(fh)
    for gender, rows in built.items():
        if not rows:
            continue
        comp = [[compose(cells, anchors, d, f, b, OWN, faced) for d in range(8)] for i, st, f, b in rows]
        _grid(comp, BG, zoom, ["%d %s" % (i, st["name"]) for i, st, f, b in rows]).save(os.path.join(out_dir, "%s-hair-composite.png" % gender))
        dyes, dl = [], []
        for i, st, f, b in rows:
            for name, idx in DYES:
                dyes.append([compose(cells, anchors, d, f, b, pal["hairRamps"][idx].split(","), faced, SAND) for d in range(8)])
                dl.append("%d %s" % (i, name))
        _grid(dyes, SAND, 1, dl).save(os.path.join(out_dir, "%s-hair-dyes.png" % gender))
        keyed = []
        for i, st, f, b in rows:
            keyed.append(list(f))
            if b is not None:
                keyed.append(list(b))
        _grid(keyed, (34, 36, 46), 1).save(os.path.join(out_dir, "%s-hair-keyed.png" % gender))
    print("wrote", out_dir)
