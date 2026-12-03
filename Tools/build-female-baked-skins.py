"""Wizard / Assassin / Cleric `trickster-baked` idle skins + the SHARED FEMALE heads (01/12/2026; docs/sprite-rules.md item 10).

Art (chat Tan Pham "Sửa ảnh nhân vật nữ"): every female class drawn WHOLE by ChatGPT (female body, design = trickster-lineup-chatgpt-2.png,
grey hair, key-blue iris), then edits of that approved drawing (Tools/female_baked_split.py):
  Assets/ArtLibrary/classes/<class>/trickster-baked/{whole,head,body,back}/  (down.png, right3.png, left4.png; back/ right3 + left4 hold
  only the 2 front-facing dirs), accessory/acc.png (the class hair accessory, 8 dirs), weapon/<item>.png.
Heads: hairstyle 0 = Wizard twin tails, 1 = Assassin high ponytail, 2 = Cleric long hair (the class that wears it in lineup 2 is its
source); Sprites/heroes/heads/female-v1/{head,iris,back}-<s>(-mask).png + heads.json, same format as male-v1 (+ back = HairBack strip).

usage: python Tools/build-female-baked-skins.py cells <class> OUT_PNG     whole cells (chin on the neck point) on sand, for review
       python Tools/build-female-baked-skins.py heads [OUT_DIR]           build the shared female heads (+ review sheets in OUT_DIR)
       python Tools/build-female-baked-skins.py fit <class> OUT_PNG       body cells + 25 px grid (read the fists)
       python Tools/build-female-baked-skins.py write <class|all>         body / collar / accessory / weapon + body.json / class.json
       python Tools/build-female-baked-skins.py check <class|all> OUT_DIR composites as the game draws: 8 dirs x 3 hairstyles x colours
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import baked_face_swap as fs  # noqa: E402
import baked_hair_dye as dye  # noqa: E402
import baked_head_swap as hs  # noqa: E402
import baked_shared_head as sh  # noqa: E402
import baked_template_head as bth  # noqa: E402
import female_baked_figures as F  # noqa: E402
import female_baked_split as S  # noqa: E402

ROOT = F.ROOT
# v6 (01/12): FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<build copy>/Assets/Resources -> heads female-v6, art trickster-v6
RES = os.environ.get("FEMALE_RES", os.path.join(ROOT, "Assets/Resources"))
HEADS = "Sprites/heroes/heads/" + ("female-v6" if F.V6 else "female-v1")
# (source class, name, head folder, back folder); 01/12 (user picked ChatGPT option 9 after rejecting buns + braids): style 3 =
# long straight half-up + top bun + navy bow / moon-star clip (kept out of the dye mask), the Wizard default;
# Twin Tails kept as an extra option for all three
STYLES = [("wizard", "Twin Tails", "head", "back"), ("assassin", "High Ponytail", "head", "back"), ("cleric", "Long Hair", "head", "back"),
          ("wizard", "Half-up Moon", "head2", "back2")]
CLASSES = ["wizard", "assassin", "cleric"]
BACK_GROUPS = {"down": [0], "right3": [1, 2], "left4": [7, 6]}


def art(cls, *p):
    return os.path.join(F.art_dir(cls, p[0]), *p[1:]) if p else os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, F.KIND)


def back_cells(cls, whole, infos, heads, bodies):
    """Back hair per dir (None for the back views), placed on the whole drawing's visible back hair."""
    if F.V6:
        return S.back_cells_v6(cls, whole, infos, BACK_GROUPS)
    out = [None] * 8
    for g, ids in BACK_GROUPS.items():
        p = art(cls, S.BACK_KIND, g + ".png")
        if not os.path.exists(p):
            continue
        figs = F.figures(p, len(ids))
        for f, d in zip(figs, ids):
            out[d], _ = S.back_layer(f, whole[d], heads[d], bodies[d] if bodies else None, dict(infos[d], dir=d), F.male_frame())
    return out


def build_heads(review=None):
    frame = F.male_frame()
    cw, ch, feet = frame["cellW"], frame["cellH"], frame["feetY"]
    q = fs.modular_iris_quantiles()
    hd = os.path.join(RES, HEADS)
    os.makedirs(hd, exist_ok=True)
    styles = []
    only = os.environ.get("HEADS_ONLY")  # e.g. "1": rebuild only these styles, keep the others' heads.json entries
    old_styles = {}
    if only and os.path.exists(os.path.join(hd, "heads.json")):
        with open(os.path.join(hd, "heads.json"), encoding="utf-8") as fh:
            old_styles = {e["style"]: e for e in json.load(fh)["styles"]}
    for si, (cls, name, hk, bk) in enumerate(STYLES):
        S.HEAD_KIND, S.BACK_KIND = hk, bk
        if only and str(si) not in only.split(","):
            if si in old_styles:
                styles.append(old_styles[si])
            continue
        if not all(os.path.exists(art(cls, hk, g + ".png")) for g in F.GROUPS):
            print("head %d %s: %s head/ drawings missing, skipped" % (si, name, cls))
            continue
        whole, infos = F.class_cells(cls, "whole")
        front, ferr = S.head_cells(cls, whole, infos, frame)
        body = S.edit_cells(cls, "body", whole, infos)[0] if all(os.path.exists(art(cls, "body", g + ".png")) for g in F.GROUPS) else None
        heads, masks, plates, pmasks = [], [], [], []
        ramps = []
        for d in range(8):
            cut = frame["cut"][d]
            w = S.hair_weight(front[d], cut, feet, head_only=True)
            if F.V6:  # coloured hair accessories (Wizard navy bow / gold moon clip, 02/12) stay out of the dye mask: grey hair has low saturation
                _h, _s, _v = dye.hsv(front[d][..., :3].astype(np.float32) / 255.0)
                w = np.where(_s > 0.33, 0.0, w)
            grey = front[d].copy()
            hm = np.zeros_like(grey)
            hm[..., 3] = 255
            hm[..., 0] = (w * 255 + 0.5).astype(np.uint8)
            head = S.head_layer(grey, front[d], w, cut, d)
            hm[..., 0] = np.where(head[..., 3] > 0, hm[..., 0], 0)
            head, hm, pm = S.iris_and_brows(head, hm, 0, cut, d, q)
            heads.append(head)
            masks.append(hm)
            pmasks.append(pm)
        # hair lightness -> the grey wigs' distribution (per dir, as baked_hair_dye.dye_grey_sheet), iris -> grey (own eyeRamp)
        H = np.concatenate(heads, 0)
        M = np.concatenate(masks, 0)
        P = np.concatenate(pmasks, 0)
        H = grey_match(H, M, ch)
        ramp = bth.iris_to_grey(H, P, ch, q)
        M[..., 0] = np.where(P[..., 0] > 0, 0, M[..., 0])
        plate = H.copy()
        from scipy import ndimage
        for d in range(8):
            sl = slice(d * ch, (d + 1) * ch)
            on = ndimage.binary_dilation(P[sl][..., 0] > 0, iterations=1)
            p0 = plate[sl]
            p0[..., 3] = np.where(on, p0[..., 3], 0)
            plate[sl] = p0
        heads = [H[d * ch:(d + 1) * ch] for d in range(8)]
        backs = back_cells(cls, whole, infos, heads, body)
        B = np.zeros_like(H)
        BM = np.zeros_like(H)
        BM[..., 3] = 255
        for d in range(8):
            if backs[d] is not None:
                b = backs[d]
                B[d * ch:(d + 1) * ch] = b
                rgb = b[..., :3].astype(np.float32) / 255.0
                y = dye.luma(rgb)
                shine = np.clip((dye.SHINE_HI - y) / (dye.SHINE_HI - dye.SHINE_LO), 0.0, 1.0)
                BM[d * ch:(d + 1) * ch, :, 0] = np.where(b[..., 3] > 0, (shine * 255 + 0.5), 0).astype(np.uint8)
        B = grey_match(B, BM, ch, ref=(H, M))
        if F.V6:
            H, M, plate, P, B, BM = normalise_head_size(H, M, plate, P, B, BM, frame, si)
            if si in EYE_SCALE:
                H, M, plate, P2 = eye_shrink([H, M, plate, P], P, ch, EYE_SCALE[si])
                P = P2
        for nm, arr in (("head-%d" % si, H), ("head-%d-mask" % si, M), ("iris-%d" % si, plate), ("iris-%d-mask" % si, P),
                        ("back-%d" % si, B), ("back-%d-mask" % si, BM)):
            Image.fromarray(hs.to_strip(arr, ch), "RGBA").save(os.path.join(hd, nm + ".png"))
        styles.append({"style": si, "name": name, "source": cls, "sheet": HEADS + "/head-%d" % si, "mask": HEADS + "/head-%d-mask" % si,
                       "iris": HEADS + "/iris-%d" % si, "irisMask": HEADS + "/iris-%d-mask" % si, "back": HEADS + "/back-%d" % si,
                       "eyeRamp": ramp, "frontRegisterErr": [round(e, 1) for e in ferr]})
        print("head %d %s from %s: register err %s" % (si, name, cls, [round(e, 1) for e in ferr]))
        if review:
            os.makedirs(review, exist_ok=True)
            F.contact([np.concatenate([H[d * ch:(d + 1) * ch]], 0) for d in range(8)], os.path.join(review, "head-%d.png" % si))
    with open(os.path.join(hd, "heads.json"), "w", encoding="utf-8") as fh:
        json.dump({"note": "Shared FEMALE hero heads (docs/sprite-rules.md item 10 'Đầu dùng chung'), same format as male-v1: 8 cells of "
                           "cellW x cellH (Dir8), head + hair + neck skin (+ long front locks / the hair over the back in back views); "
                           "back-<s> = HairBack strip (drawn behind the body), R of back-<s>-mask = hair weight. neck[d] / cut[d] = the "
                           "Warrior neck point (every female figure is placed with its chin there). Built by "
                           "Tools/build-female-baked-skins.py heads from the whole female drawings.",
                   "cellW": cw, "cellH": ch, "bodyPx": frame["bodyPx"], "feetY": feet, "skullPx": frame["skullPx"], "neck": frame["neck"],
                   "cut": frame["cut"], "neckExt": sh.NECK_EXT, "styles": styles}, fh, indent=1)
    print("wrote", hd)


# V6.1 (01/12/2026, user approved ChatGPT's compromise, docs/reference/character-trickster-style/chibi-reference-compare-chatgpt.txt):
# extra head factor per hairstyle about the neck point (Twin Tails x1.02, High Ponytail x1.05 whole head incl. the ponytail, Long Hair
# x1.03) and an eye shrink per hairstyle (Twin Tails 0.93: a local radial warp around each iris, head + iris plate + masks together)
# 01/12 face normalisation (user: the Warrior face still read bigger): target = visible face width (cheek to cheek under the eyes,
# Tools/v6_face_measure.py, dirs 0 / 1 / 7 + 2x crops) = 34 % of chin->sole as in the user's reference (Dark_Lord.gif); Warrior was ~36 %,
# females 29-32 %: females up (per style, x the V6.1 factors 1.02 / 1.05 / 1.03), Warrior down
STYLE_SCALE = {0: 1.11, 1: 1.20, 2: 1.11, 3: 1.00}  # face width -> the reference's 34 % of chin->sole (Warrior HEAD_GLOBAL 0.90 meets it from above)
EYE_SCALE = {0: 0.93, 3: 0.93}  # 3 = the new Wizard style: same Wizard face as Twin Tails


def eye_shrink(arrs, P, ch, s, radius=1.9):
    """Local shrink of each eye by s: per dir, around each iris blob (plate mask P) output px p samples c + (p - c) * f with
    f = 1/s at the centre fading to 1 at radius x the iris half-size (smooth, no seam). Same warp on every array (head, mask, plate...)."""
    from scipy import ndimage as nd
    out = [a.copy() for a in arrs]
    for d in range(8):
        sl = slice(d * ch, (d + 1) * ch)
        m = P[sl][..., 0] > 128
        lab, n = nd.label(nd.binary_dilation(m, iterations=1))
        for i in range(1, n + 1):
            ys, xs = np.nonzero(lab == i)
            if ys.size < 15:
                continue
            cy, cx = ys.mean(), xs.mean()
            R = radius * max(np.ptp(ys), np.ptp(xs)) / 2.0 + 4
            y0, y1 = int(max(0, cy - R - 2)), int(min(ch, cy + R + 3))
            x0, x1 = int(max(0, cx - R - 2)), int(min(arrs[0].shape[1], cx + R + 3))
            yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
            r = np.hypot(yy - cy, xx - cx) / R
            t = np.clip(1 - r, 0, 1)
            t = t * t * (3 - 2 * t)
            f = 1 + (1 / s - 1) * t
            sy, sx = cy + (yy - cy) * f, cx + (xx - cx) * f
            for a, o in zip(arrs, out):
                src = a[sl]
                for k in range(4):
                    o[sl][y0:y1, x0:x1, k] = nd.map_coordinates(src[..., k].astype(np.float32), [sy, sx], order=1, mode="nearest").clip(0, 255).astype(np.uint8)
    return out


def head_height(cell, cut):
    """Crown -> chin (bottom of the face skin, neck dropped) of a head cell, px, or None (back views)."""
    face = S._no_neck(S._face_skin(cell, cut))
    if face.sum() < 150:
        return None
    a = cell[..., 3] > 128
    return float(np.nonzero(face.any(1))[0].max() - np.nonzero(a.any(1))[0].min())


def _scale_about(cell, s, cx, cy):
    """cell scaled by s about the cell point (cx, cy), same canvas."""
    h, w = cell.shape[:2]
    big = np.array(Image.fromarray(cell).resize((max(1, round(w * s)), max(1, round(h * s))), Image.LANCZOS))
    x0, y0 = int(round(cx - cx * s)), int(round(cy - cy * s))
    return S._paste(big, (h, w), x0, y0)


def normalise_head_size(H, M, plate, P, B, BM, frame, si):
    """v6 (01/12, user: "idle down the female heads look BIGGER than the other dirs"): ChatGPT drew each picture's heads at its own size
    (down +5..+16 %, the right3 picture -12 % vs left4). Every front dir is scaled about its neck point to ONE crown -> chin height per
    hairstyle = the mean of the down-left / down-right pair; back dirs take the factor of the front dirs of their picture (up-right: right3,
    up / up-left: left4). Head, iris plate, masks and back hair move together."""
    ch = frame["cellH"]
    cells = [H[d * ch:(d + 1) * ch] for d in range(8)]
    hh = {d: head_height(cells[d], frame["cut"][d]) for d in range(8)}
    target = np.mean([hh[d] for d in (1, 7) if hh[d]]) * STYLE_SCALE.get(si, 1.0)
    k = {d: target / hh[d] for d in range(8) if hh[d]}
    k[3] = float(np.mean([k[d] for d in (1, 2) if d in k]))
    for d in (4, 5):
        k[d] = float(np.mean([k[x] for x in (6, 7) if x in k]))
    print("head %d crown->chin before %s target %.0f, scale %s" % (si, {d: hh[d] for d in range(8)}, target,
                                                                 {d: round(k[d], 3) for d in range(8)}))
    out = []
    for arr in (H, M, plate, P, B, BM):
        a = arr.copy()
        for d in range(8):
            sl = slice(d * ch, (d + 1) * ch)
            nx, ny = frame["neck"][d]
            c = _scale_about(arr[sl], k[d], nx, ny)
            if arr is M or arr is BM:
                c[..., 3] = 255  # masks are opaque (R = weight)
            a[sl] = c
        out.append(a)
    return out


def grey_match(sheet, mask, ch, ref=None):
    """Hair px (mask R == 255) lightness -> the modular grey wig distribution per dir; ref = (sheet, mask) whose hair distribution the
    source quantiles are taken from (the back hair uses its head's mapping so both match)."""
    out = sheet.copy()
    wq = dye.wig_quantiles()
    y = dye.luma(sheet[..., :3].astype(np.float32) / 255.0)
    yr = dye.luma(ref[0][..., :3].astype(np.float32) / 255.0) if ref else y
    for d in range(8):
        sl = slice(d * ch, (d + 1) * ch)
        f = (mask[sl][..., 0] >= 250) & (sheet[sl][..., 3] > 0)
        fr = ((ref[1][sl][..., 0] >= 250) & (ref[0][sl][..., 3] > 0)) if ref else f
        if f.sum() < 30 or fr.sum() < 30:
            continue
        src = np.sort(yr[sl][fr])
        qs = np.searchsorted(src, y[sl][f], side="left") / max(1, len(src) - 1) * 100.0
        g = (np.interp(np.clip(qs, 0, 100), np.linspace(0, 100, 101), wq) * 255 + 0.5).astype(np.uint8)
        for k in range(3):
            o = out[sl][..., k]
            o[f] = g
            out[sl][..., k] = o
    return out


def main():
    cmd = sys.argv[1] if len(sys.argv) > 1 else "heads"
    if cmd == "cells":
        cells, infos = F.class_cells(sys.argv[2], sys.argv[4] if len(sys.argv) > 4 else "whole")
        fr = F.male_frame()
        F.contact(cells, sys.argv[3], guides=lambda d: [(fr["cut"][d], (255, 0, 0)), (fr["feetY"], (0, 0, 255))])
    elif cmd == "heads":
        build_heads(sys.argv[2] if len(sys.argv) > 2 else None)
    elif cmd in ("acc-ref", "acc"):
        # class hair accessory (Tools/female_baked_accessory.py): acc-ref <class> writes the 2 sheets sent to ChatGPT, acc <class> cuts
        # accessory/acc.png (ChatGPT's painted sheet) into Sprites/classes/<class>/body/trickster-baked/acc.png (8 cells in a row)
        import female_baked_accessory as A
        cls = sys.argv[2]
        style = [c for c, _n, _h, _b in STYLES].index(cls)
        d = art(cls, "accessory")
        os.makedirs(d, exist_ok=True)
        if cmd == "acc-ref":
            A.make_ref(style, os.path.join(d, "ref-silhouettes.png"))
            A.make_ref_heads(style, os.path.join(d, "ref-heads.png"))
            print("wrote", d)
        else:
            cells = A.cut(style, os.path.join(d, "acc.png"))
            out = os.path.join(RES, "Sprites/classes/%s/body/trickster-baked/acc.png" % cls)
            Image.fromarray(np.concatenate(cells, 1)).save(out)
            print("wrote", out)
    else:
        import female_baked_write as FW
        which = sys.argv[2] if len(sys.argv) > 2 else "all"
        for cls in (CLASSES if which == "all" else [which]):
            if cmd == "fit":
                FW.fit(cls, sys.argv[3])
            elif cmd == "write":
                FW.write(cls)
            elif cmd == "check":
                FW.check(cls, sys.argv[3])


if __name__ == "__main__":
    main()
