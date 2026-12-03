"""TEMPORARY silhouette test, any class (01/12/2026; generalises Tools/wizard-whole-test-skin.py): the class's trickster-baked test skin draws
ONE whole ChatGPT figure per Dir8 dir as its idle body, with no head / hair / iris / weapon / collar layers.

usage: python Tools/class-whole-test-skin.py install <class> <src dir> [--height N]
           <src dir> holds down.png, right3.png (down-right, right, up-right), left4.png (down-left, left, up-left, up), magenta key;
           a missing group falls back to the down figure (silhouette test of the down view only)
       python Tools/class-whole-test-skin.py restore <class>
Scale: one scale for the whole set = the down figure (hair top -> sole) gets --height px (default: the in-game height of the class's
current down cell); every other figure keeps its size relative to the down figure of its own picture group (F.figures per image, scaled
to the down figure's height ratio), feet on feetY, centred.
Backup of the real files: %TEMP%/zenonia-whole-test-backup/<class>/ (first install only; restore removes it).
"""
import json
import os
import shutil
import sys
import tempfile

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_figures as F  # noqa: E402

RES = os.path.join(F.ROOT, "Assets/Resources")
CHIN_SOLE = None  # --chin-sole N
BY_FACE = False   # face-width sizing: off, cheek skin hidden by long hair biases it (wizard +11 %); art is drawn to the Warrior head/body ratio so chin->sole = head size (eye span within 5 %, 01/12)


def face_width(fig):
    """Widest row of the face skin blob (the chin() blob), px; None when no face (back views)."""
    from scipy import ndimage
    h = fig.shape[0]
    sk = F.skin(fig)
    lab, n = ndimage.label(sk)
    best, bs = None, 0
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        m = lab[sl] == i
        if (sl[0].start + sl[0].stop) / 2.0 < 0.6 * h and m.sum() > bs:
            best, bs = i, m.sum()
    if best is None:
        return None
    return int(ndimage.binary_fill_holes(lab == best).sum(1).max())


def warrior_faces(chin_sole):
    """{group: Warrior face width in game px} for the front figure of each picture group (Warrior scaled by chin -> sole)."""
    src = os.path.join(F.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-v6")
    out = {}
    for g, ids in F.GROUPS.items():
        p = os.path.join(src, g + ".png")
        if os.path.exists(p):
            f0 = figures(p, len(ids))[0]
            fw = face_width(f0)
            if fw:
                out[g] = fw * chin_sole / float(f0.shape[0] - chin(f0))
    return out


def chin(fig):
    """Chin row: bottom of the face = the largest skin blob whose centre is in the upper 60 % of the figure (hands on a staff are lower)."""
    from scipy import ndimage
    h = fig.shape[0]
    sk = F.skin(fig)
    lab, n = ndimage.label(sk)
    best, bs = None, 0
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        m = lab[sl] == i
        cy = (sl[0].start + sl[0].stop) / 2.0
        if cy < 0.6 * h and m.sum() > bs:
            best, bs = i, m.sum()
    if best is None:
        return int(0.45 * h)
    return int(np.nonzero((lab == best).any(1))[0].max()) + 3


def figures(path, count):
    """Figures of a ChatGPT picture on a flat key: the key colour is read from the corners. Magenta -> the usual soft magenta key
    (female_baked_figures.figures); green (#00FF00, used for purple / pink characters: the magenta key ate saturated violet hair,
    01/12) -> alpha from how much G exceeds R and B, green spill on soft edges pulled back to the larger of R, B."""
    from scipy import ndimage
    im = np.array(Image.open(path).convert("RGB")).astype(np.float32)
    corners = np.concatenate([im[:8, :8].reshape(-1, 3), im[:8, -8:].reshape(-1, 3), im[-8:, :8].reshape(-1, 3), im[-8:, -8:].reshape(-1, 3)])
    kr, kg, kb = np.median(corners, 0)
    if not (kg > 150 and kr < 120 and kb < 120):
        return F.figures(path, count)
    r, g, b = im[..., 0], im[..., 1], im[..., 2]
    keyness = g - np.maximum(r, b)
    a = np.clip((150.0 - keyness) / 90.0, 0.0, 1.0)
    rgb = im.copy()
    edge = a < 0.999
    rgb[..., 1] = np.where(edge, np.minimum(g, np.maximum(r, b) + 10), g)
    solid = a > 0.5
    lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=6))
    sizes = ndimage.sum(solid, lab, range(1, n + 1))
    keep = np.argsort(sizes)[::-1][:count] + 1
    boxes = []
    for i in keep:
        ys, xs = np.nonzero((lab == i) & solid)
        boxes.append((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1, i))
    out = []
    for x0, y0, x1, y1, i in sorted(boxes):
        f = np.dstack([rgb[y0:y1, x0:x1], a[y0:y1, x0:x1] * 255.0]).astype(np.uint8)
        f[lab[y0:y1, x0:x1] != i] = 0
        out.append(f)
    return out


def files(cls):
    return ["Sprites/classes/%s/body/trickster-baked/idle.png" % cls, "Sprites/classes/%s/body/trickster-baked/collar/idle.png" % cls,
            "Data/classes/%s/test-skins/trickster-baked/class.json" % cls, "Data/classes/%s/test-skins/trickster-baked/body.json" % cls]


def bak(cls):
    return os.path.join(tempfile.gettempdir(), "zenonia-whole-test-backup", cls)


def current_height(cls, ch, cw):
    a = np.array(Image.open(os.path.join(bak(cls), files(cls)[0].replace("/", "__"))).convert("RGBA"))
    cell = a[:ch] if a.shape[0] >= 8 * ch else a[:, :cw]
    ys = np.nonzero(cell[..., 3].max(1) > 128)[0]
    return int(ys.max() - ys.min())


def install(cls, src, height=None):
    os.makedirs(bak(cls), exist_ok=True)
    for f in files(cls):
        dst = os.path.join(bak(cls), f.replace("/", "__"))
        if not os.path.exists(dst) and os.path.exists(os.path.join(RES, f)):
            shutil.copy2(os.path.join(RES, f), dst)
    with open(os.path.join(RES, files(cls)[3]), encoding="utf-8") as fh:
        body = json.load(fh)
    cw, ch, feet = body["cellW"], body["cellH"], body["feetY"]
    height = height or current_height(cls, ch, cw)
    figs = [None] * 8
    down = figures(os.path.join(src, "down.png"), 1)[0]
    figs[0] = down
    for g, ids in F.GROUPS.items():
        p = os.path.join(src, g + ".png")
        if g == "down" or not os.path.exists(p):
            continue
        for f, d in zip(figures(p, len(ids)), ids):
            figs[d] = f
    sheet = np.zeros((ch * 8, cw, 4), np.uint8)
    # scale by CHIN -> SOLE (a staff / bow rising above the head must not shrink the character): --chin-sole px (default = 55 % of
    # --height, the v6 Warrior's chin -> sole share); each picture group takes the scale of its front figure (first: down / down-right /
    # down-left all show the face)
    chin_sole = CHIN_SOLE or 0.549 * height
    gk = {}
    ref = warrior_faces(chin_sole) if (BY_FACE and cls != "warrior") else None
    for g, ids in F.GROUPS.items():
        f0 = figs[ids[0]]
        if f0 is not None:
            fw = face_width(f0)
            if ref and g in ref and fw:
                gk[g] = ref[g] / float(fw)  # HEAD size = the Warrior's (01/12, user: same head size for every class)
            else:
                gk[g] = chin_sole / float(f0.shape[0] - chin(f0))
    k_down = gk["down"]
    for g, ids in F.GROUPS.items():
        for d in ids:
            f = figs[d] if figs[d] is not None else down
            k = gk.get(g, k_down) if figs[d] is not None else k_down
            r = F.resize(f, k)
            y0 = feet - r.shape[0] + 1
            x0 = (cw - r.shape[1]) // 2
            cell = np.zeros((ch, cw, 4), np.uint8)
            ys0, xs0 = max(0, y0), max(0, x0)
            part = r[ys0 - y0:, xs0 - x0:][:ch - ys0, :cw - xs0]
            cell[ys0:ys0 + part.shape[0], xs0:xs0 + part.shape[1]] = part
            sheet[d * ch:(d + 1) * ch] = cell
    Image.fromarray(sheet).save(os.path.join(RES, files(cls)[0]))
    os.makedirs(os.path.dirname(os.path.join(RES, files(cls)[1])), exist_ok=True)
    Image.fromarray(np.zeros_like(sheet)).save(os.path.join(RES, files(cls)[1]))
    cpath = os.path.join(RES, files(cls)[2])
    with open(cpath, encoding="utf-8") as fh:
        c = json.load(fh)
    c.update(hair=[], face=[], weapons=[], grips=[], headgear=[])
    c.pop("hairGender", None)
    c["note"] = "TEMP silhouette test (Tools/class-whole-test-skin.py): whole drawings only, no layers. Restore with 'restore %s'." % cls
    with open(cpath, "w", encoding="utf-8") as fh:
        json.dump(c, fh, indent=1)
    print("%s: installed %s, down height %d px" % (cls, src, height))
    return sheet, ch


def restore(cls):
    for f in files(cls):
        b = os.path.join(bak(cls), f.replace("/", "__"))
        if os.path.exists(b):
            shutil.copy2(b, os.path.join(RES, f))
    shutil.rmtree(bak(cls))
    print("%s: restored" % cls)


if __name__ == "__main__":
    if sys.argv[1] == "install":
        h = int(sys.argv[sys.argv.index("--height") + 1]) if "--height" in sys.argv else None
        if "--chin-sole" in sys.argv:
            CHIN_SOLE = float(sys.argv[sys.argv.index("--chin-sole") + 1])
        install(sys.argv[2], sys.argv[3], h)
    else:
        restore(sys.argv[2])
